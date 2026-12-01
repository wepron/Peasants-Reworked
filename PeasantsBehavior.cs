using MCM.Common;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Core.ImageIdentifiers;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.GauntletUI.Data;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.ScreenSystem;
using static TaleWorlds.CampaignSystem.Hero;
using CoreExtensions = TaleWorlds.Core.Extensions;

namespace Peasants
{
    internal class PeasantsBehavior : CampaignBehaviorBase
    {
        public class PayoutShare
        {
            public Hero Recipient;
            public int Amount;
            public string Role;
        }

        public static Hero selectedHero;
        private static GauntletLayer layer;
        private static GauntletMovieIdentifier gauntletMovie;
        private static CharacterSelectorVM characterSelectorVM;

        public static List<Hero> CurrentCandidates = new List<Hero>();
        public static List<PayoutShare> CurrentPayouts = new List<PayoutShare>();
        public static int CurrentBaseCost = 0;

        public static bool IsPlayerOwnerOfCurrentSettlement()
        {
            try
            {
                Settlement settlement = Settlement.CurrentSettlement;
                if (settlement == null) return false;
                if (Clan.PlayerClan == null) return false;
                return settlement.OwnerClan == Clan.PlayerClan;
            }
            catch
            {
                return false;
            }
        }

        private static int GetRelationWithPlayer(Hero hero)
        {
            try
            {
                if (hero == null || Hero.MainHero == null) return 0;
                return CharacterRelationManager.GetHeroRelation(Hero.MainHero, hero);
            }
            catch { return 0; }
        }

        public static List<Hero> GetQualifiedNotables()
        {
            try
            {
                Settlement settlement = Settlement.CurrentSettlement;
                if (settlement == null) return new List<Hero>();

                List<Hero> all = new List<Hero>();
                if (settlement.Notables != null)
                {
                    foreach (Hero n in settlement.Notables)
                    {
                        if (n != null && n.IsAlive) all.Add(n);
                    }
                }

                if (IsPlayerOwnerOfCurrentSettlement())
                {
                    PeasantsLogger.Info($"GetQualifiedNotables ({settlement.Name}): Player owns settlement -> all {all.Count} notable(s) qualified.");
                    return all;
                }

                PeasantsSettings settings = PeasantsSettings.Instance;
                if (settings == null || !settings.ConsiderNotableRelations)
                {
                    PeasantsLogger.Info($"GetQualifiedNotables ({settlement.Name}): Notable relation check disabled -> all {all.Count} notable(s) qualified.");
                    return all;
                }

                int threshold = settings.NotableRelationThreshold;
                List<Hero> qualified = all.Where(n => GetRelationWithPlayer(n) >= threshold).ToList();
                PeasantsLogger.Info($"GetQualifiedNotables ({settlement.Name}): {qualified.Count}/{all.Count} notable(s) met relation threshold >= {threshold}.");
                return qualified;
            }
            catch (Exception ex)
            {
                PeasantsLogger.Error("PeasantsBehavior.GetQualifiedNotables", ex);
                PeasantsLogger.Chat("[Peasants] GetQualifiedNotables error: " + ex.Message, Colors.Red);
                return new List<Hero>();
            }
        }

        public static Hero GetVillageLord()
        {
            try
            {
                Settlement settlement = Settlement.CurrentSettlement;
                if (settlement == null) return null;

                Clan owner = settlement.OwnerClan;
                if (owner == null) return null;

                Hero leader = owner.Leader;
                if (leader == null || !leader.IsAlive) return null;

                return leader;
            }
            catch { return null; }
        }

        public static int GetRansomMultiplier(int relation)
        {
            if (relation <= 25) return 8;
            if (relation <= 50) return 4;
            if (relation <= 75) return 2;
            return 1;
        }

        public static int ComputeBaseCost()
        {
            try
            {
                CurrentPayouts.Clear();

                PeasantsSettings settings = PeasantsSettings.Instance;
                if (settings == null) return 0;

                if (IsPlayerOwnerOfCurrentSettlement())
                {
                    PeasantsLogger.Info("ComputeBaseCost: Player owns settlement -> BaseCost = 0, Payouts = 0.");
                    return 0;
                }

                int baseCost = Math.Max(1, settings.BaseHireCost);
                int total = 0;

                if (settings.ConsiderNotableRelations)
                {
                    List<Hero> qualified = GetQualifiedNotables();
                    foreach (Hero n in qualified)
                    {
                        int rel = GetRelationWithPlayer(n);
                        int mult = GetRansomMultiplier(rel);
                        int add = baseCost * mult;
                        total += add;

                        CurrentPayouts.Add(new PayoutShare
                        {
                            Recipient = n,
                            Amount = add,
                            Role = "Notable"
                        });

                        PeasantsLogger.Info($"ComputeBaseCost: Notable '{n.Name}' rel={rel}, mult={mult}x -> +{add} (subtotal={total})");
                    }
                }

                if (settings.ConsiderLordRelations)
                {
                    Hero lord = GetVillageLord();
                    if (lord != null && lord != Hero.MainHero)
                    {
                        int rel = GetRelationWithPlayer(lord);
                        if (rel >= settings.LordRelationThreshold)
                        {
                            int mult = GetRansomMultiplier(rel);
                            int add = baseCost * mult;
                            total += add;

                            CurrentPayouts.Add(new PayoutShare
                            {
                                Recipient = lord,
                                Amount = add,
                                Role = "Village Lord"
                            });

                            PeasantsLogger.Info($"ComputeBaseCost: Lord '{lord.Name}' rel={rel}, mult={mult}x -> +{add} (total={total})");
                        }
                    }
                }

                PeasantsLogger.Info($"ComputeBaseCost finished: TotalBaseCost = {total}, PayoutRecipients = {CurrentPayouts.Count}");
                return total;
            }
            catch (Exception ex)
            {
                PeasantsLogger.Error("PeasantsBehavior.ComputeBaseCost", ex);
                PeasantsLogger.Chat("[Peasants] ComputeBaseCost error: " + ex.Message, Colors.Red);
                return 0;
            }
        }

        public static void DistributePayment(Hero hiredHero, int skillsCost)
        {
            try
            {
                if (IsPlayerOwnerOfCurrentSettlement())
                {
                    PeasantsLogger.Info("DistributePayment: Player owns settlement -> skipped.");
                    return;
                }

                int totalTransferred = 0;

                if (CurrentPayouts != null)
                {
                    foreach (PayoutShare share in CurrentPayouts)
                    {
                        if (share == null || share.Amount <= 0) continue;

                        if (share.Recipient != null && share.Recipient.IsAlive)
                        {
                            int beforeGold = share.Recipient.Gold;
                            GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, share.Recipient, share.Amount, true);
                            totalTransferred += share.Amount;
                            PeasantsLogger.Info($"DistributePayment: Paid {share.Amount} denars to {share.Role} '{share.Recipient.Name}' (Gold: {beforeGold} -> {share.Recipient.Gold}).");
                        }
                        else
                        {
                            GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, null, share.Amount, true);
                            totalTransferred += share.Amount;
                            PeasantsLogger.Warn($"DistributePayment: {share.Role} recipient invalid/dead, deducted {share.Amount} denars to void.");
                        }
                    }
                }

                if (skillsCost > 0)
                {
                    if (hiredHero != null && hiredHero.IsAlive)
                    {
                        int beforeGold = hiredHero.Gold;
                        GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, hiredHero, skillsCost, true);
                        totalTransferred += skillsCost;
                        PeasantsLogger.Info($"DistributePayment: Gave {skillsCost} denars (skills cost) to candidate '{hiredHero.Name}' for personal needs (Gold: {beforeGold} -> {hiredHero.Gold}).");
                    }
                    else
                    {
                        GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, null, skillsCost, true);
                        totalTransferred += skillsCost;
                        PeasantsLogger.Warn($"DistributePayment: HiredHero is null/dead, deducted {skillsCost} denars (skills cost) to void.");
                    }
                }
                PeasantsLogger.Info($"DistributePayment completed: Total transferred = {totalTransferred} denars. MainHero remaining gold = {Hero.MainHero?.Gold ?? 0}.");
            }
            catch (Exception ex)
            {
                PeasantsLogger.Error("PeasantsBehavior.DistributePayment", ex);
                PeasantsLogger.Chat("[Peasants] DistributePayment error: " + ex.Message, Colors.Red);
            }
        }
        /// 
        /// Возвращает множитель штрафа в зависимости от тира клана:
        /// Тир 0 = 1x, Тир 1 = 2x, Тир 2 = 4x, Тир 3 = 8x, Тир 4 = 16x, Тир 5 = 32x, Тир 6 = 64x.
        /// 
        public static int GetClanTierPenaltyMultiplier(int tier)
        {
            if (tier <= 0) return 1;
            if (tier > 10) tier = 10;
            return 1 << tier;
        }
        /// 
        /// Применяет штрафы Влияния (может уходить в минус) и Известности (минимум 1) при браке с крестьянином.
        /// Если включено масштабирование по уровню клана — умножает базовый штраф на 2^Tier.
        /// 
        public static void ApplyMarriagePenalties()
        {
            try
            {
                PeasantsSettings settings = PeasantsSettings.Instance;
                Clan playerClan = Clan.PlayerClan;
                if (settings == null || playerClan == null)
                {
                    PeasantsLogger.Warn("ApplyMarriagePenalties skipped: settings or PlayerClan is null.");
                    return;
                }
                int tier = playerClan.Tier;
                int multiplier = settings.ScalePenaltyByClanTier ? GetClanTierPenaltyMultiplier(tier) : 1;
                PeasantsLogger.Info($"ApplyMarriagePenalties: Clan='{playerClan.Name}', Tier={tier}, ScaleByTier={settings.ScalePenaltyByClanTier}, Multiplier={multiplier}x.");
                if (settings.EnableInfluencePenalty)
                {
                    float basePenalty = settings.InfluencePenalty;
                    float totalPenalty = basePenalty * multiplier;
                    float beforeInf = playerClan.Influence;
                    playerClan.Influence = beforeInf - totalPenalty;
                    PeasantsLogger.Info($"ApplyMarriagePenalties: Influence penalty applied (-{totalPenalty:F1} = {basePenalty} * {multiplier}x). Influence: {beforeInf:F1} -> {playerClan.Influence:F1}.");
                }
                else
                {
                    PeasantsLogger.Info("ApplyMarriagePenalties: Influence penalty disabled in settings.");
                }
                if (settings.EnableRenownPenalty)
                {
                    float currentRenown = playerClan.Renown;
                    int oldTier = playerClan.Tier;
                    float basePenalty = settings.RenownPenalty;
                    float requestedPenalty = basePenalty * multiplier;
                    float newRenown = Math.Max(0f, currentRenown - requestedPenalty);

                    playerClan.ResetClanRenown();
                    if (newRenown > 0f)
                    {
                        playerClan.AddRenown(newRenown, false);
                    }

                    PeasantsLogger.Info($"ApplyMarriagePenalties: Renown penalty applied (-{requestedPenalty:F1} = {basePenalty} * {multiplier}x). Renown: {currentRenown:F1} -> {playerClan.Renown:F1}, Tier: {oldTier} -> {playerClan.Tier}.");
                }
                else
                {
                    PeasantsLogger.Info("ApplyMarriagePenalties: Renown penalty disabled in settings.");
                }
            }
            catch (Exception ex)
            {
                PeasantsLogger.Error("PeasantsBehavior.ApplyMarriagePenalties", ex);
                PeasantsLogger.Chat("[Peasants] ApplyMarriagePenalties error: " + ex.Message, Colors.Red);
            }
        }


        public static int ComputeSkillsCost(Hero hero)
        {
            try
            {
                PeasantsSettings settings = PeasantsSettings.Instance;
                if (settings == null || hero == null) return 0;
                if (IsPlayerOwnerOfCurrentSettlement()) return 0;
                if (!settings.PriceForSkills) return 0;
                int count = settings.BestSkillsToSum;
                int multiplier = settings.SkillMultiplier;
                int[] values = new int[]
                {
                    hero.GetSkillValue(DefaultSkills.OneHanded),
                    hero.GetSkillValue(DefaultSkills.TwoHanded),
                    hero.GetSkillValue(DefaultSkills.Polearm),
                    hero.GetSkillValue(DefaultSkills.Bow),
                    hero.GetSkillValue(DefaultSkills.Crossbow),
                    hero.GetSkillValue(DefaultSkills.Throwing),
                    hero.GetSkillValue(DefaultSkills.Athletics),
                    hero.GetSkillValue(DefaultSkills.Riding),
                    hero.GetSkillValue(DefaultSkills.Crafting),
                    hero.GetSkillValue(DefaultSkills.Scouting),
                    hero.GetSkillValue(DefaultSkills.Tactics),
                    hero.GetSkillValue(DefaultSkills.Roguery),
                    hero.GetSkillValue(DefaultSkills.Charm),
                    hero.GetSkillValue(DefaultSkills.Leadership),
                    hero.GetSkillValue(DefaultSkills.Trade),
                    hero.GetSkillValue(DefaultSkills.Steward),
                    hero.GetSkillValue(DefaultSkills.Medicine),
                    hero.GetSkillValue(DefaultSkills.Engineering)
                };
                Array.Sort(values, (a, b) => b.CompareTo(a));
                int sum = 0;
                for (int i = 0; i < count && i < values.Length; i++)
                {
                    sum += values[i];
                }
                int result = sum * multiplier;
                PeasantsLogger.Info($"ComputeSkillsCost ({hero.Name}): top {count} skills sum={sum} * mult={multiplier} = {result}");
                return result;
            }
            catch (Exception ex)
            {
                PeasantsLogger.Error($"PeasantsBehavior.ComputeSkillsCost ({hero?.Name})", ex);
                PeasantsLogger.Chat("[Peasants] ComputeSkillsCost error: " + ex.Message, Colors.Red);
                return 0;
            }
        }
        public static bool IsHireAllowed(out string reason)
        {
            reason = null;
            try
            {
                if (Settlement.CurrentSettlement == null)
                {
                    reason = new TextObject("{=PS_ReasonNotInSettlement}Not in a settlement.", null).ToString();
                    return false;
                }
                PeasantsSettings settings = PeasantsSettings.Instance;
                if (settings == null)
                {
                    reason = new TextObject("{=PS_ReasonSettingsNotLoaded}Settings not loaded.", null).ToString();
                    return false;
                }
                if (IsPlayerOwnerOfCurrentSettlement()) return true;
                if (settings.ConsiderNotableRelations)
                {
                    List<Hero> qualified = GetQualifiedNotables();
                    if (qualified.Count == 0)
                    {
                        reason = new TextObject("{=PS_ReasonNoNotables}No notables meet the relation threshold.", null).ToString();
                        return false;
                    }
                }
                if (settings.ConsiderLordRelations)
                {
                    Hero lord = GetVillageLord();
                    if (lord != null && lord != Hero.MainHero)
                    {
                        int rel = GetRelationWithPlayer(lord);
                        if (rel < settings.LordRelationThreshold)
                        {
                            reason = new TextObject("{=PS_ReasonLordRelation}Village lord relation too low.", null).ToString();
                            return false;
                        }
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                reason = "Hire check error: " + ex.Message;
                PeasantsLogger.Error("PeasantsBehavior.IsHireAllowed", ex);
                return false;
            }
        }
        private static int GetVolunteerChance()
        {
            try
            {
                PeasantsSettings settings = PeasantsSettings.Instance;
                if (settings == null || !settings.UseVolunteerProportion) return 0;
                return Math.Max(0, Math.Min(100, settings.VolunteerProportion));
            }
            catch { return 0; }
        }
        private Hero CreateHireCandidate(Hero notable, bool isFemale, int age)
        {
            try
            {
                int chance = GetVolunteerChance();
                bool useVolunteer = MBRandom.RandomInt(0, 100) < chance;
                if (useVolunteer && notable != null)
                {
                    List<CharacterObject> troops = new List<CharacterObject>();
                    if (notable.VolunteerTypes != null)
                    {
                        foreach (CharacterObject t in notable.VolunteerTypes)
                        {
                            if (t != null && t.IsFemale == isFemale) troops.Add(t);
                        }
                    }
                    if (troops.Count > 0)
                    {
                        CharacterObject troop = troops[MBRandom.RandomInt(troops.Count)];
                        PeasantsLogger.Info($"Creating volunteer companion candidate from notable '{notable.Name}': Template='{troop.Name}', Female={isFemale}, Age={age}.");
                        return CreateRecruit(troop, asCompanion: true, age: age);
                    }
                }
                PeasantsLogger.Info($"Creating peasant companion candidate from notable '{notable?.Name}': Female={isFemale}, Age={age}.");
                return CreatePeasant(isFemale, asCompanion: true, age: age);
            }
            catch (Exception ex)
            {
                PeasantsLogger.Error("PeasantsBehavior.CreateHireCandidate", ex);
                PeasantsLogger.Chat("[Peasants] CreateHireCandidate error: " + ex.Message, Colors.Red);
                return null;
            }
        }
        private void HirePeasant()
        {
            PeasantsLogger.Info($"HirePeasant triggered at settlement '{Settlement.CurrentSettlement?.Name?.ToString() ?? "NULL"}'.");
            try
            {
                selectedHero = null;
                if (IsCompanionLimitReached())
                {
                    PeasantsLogger.Warn("HirePeasant blocked: Companion limit reached.");
                    PeasantsLogger.Chat(
                    "[Peasants] Companion limit reached — cannot hire more.",
                    Colors.Red);
                    return;
                }
                if (!IsHireAllowed(out string reason))
                {
                    PeasantsLogger.Warn($"HirePeasant blocked: {reason}");
                    PeasantsLogger.Chat(
                    "[Peasants] " + reason, Colors.Red);
                    return;
                }
                PeasantsSettings settings = PeasantsSettings.Instance;
                if (settings == null) return;
                List<Hero> qualified = GetQualifiedNotables();
                if (qualified.Count == 0)
                {
                    PeasantsLogger.Warn("HirePeasant blocked: No qualified notables.");
                    PeasantsLogger.Chat(
                    "[Peasants] No qualified notables — cannot create candidates.", Colors.Red);
                    return;
                }
                int totalCandidates = qualified.Count * 3;
                int genderFilterIndex = settings.GenderFilter.SelectedIndex;
                PeasantsLogger.Info($"Generating {totalCandidates} companion candidate(s). GenderFilterIndex={genderFilterIndex} ({settings.GenderFilter.SelectedValue}).");
                List<bool> genders = new List<bool>();
                if (genderFilterIndex == 0) // Both
                {
                    int men = totalCandidates / 2;
                    int women = totalCandidates / 2;
                    int extra = totalCandidates % 2;
                    for (int i = 0; i < men; i++) genders.Add(false);
                    for (int i = 0; i < women; i++) genders.Add(true);
                    for (int i = 0; i < extra; i++) genders.Add(MBRandom.RandomInt(0, 2) == 0);
                }
                else if (genderFilterIndex == 1) // Men Only
                {
                    for (int i = 0; i < totalCandidates; i++) genders.Add(false);
                }
                else // Women Only
                {
                    for (int i = 0; i < totalCandidates; i++) genders.Add(true);
                }
                genders = genders.OrderBy(x => MBRandom.RandomInt()).ToList();
                List<Hero> candidates = new List<Hero>();
                int index = 0;
                foreach (Hero notable in qualified)
                {
                    for (int k = 0; k < 3; k++)
                    {
                        try
                        {
                            bool isFemale = genders[index++];
                            int age = PickCandidateAge(asCompanion: true);
                            Hero candidate = CreateHireCandidate(notable, isFemale, age);
                            if (candidate != null) candidates.Add(candidate);
                        }
                        catch (Exception ex)
                        {
                            PeasantsLogger.Error("PeasantsBehavior.HirePeasant -> CandidateLoop", ex);
                            PeasantsLogger.Chat(
                            "[Peasants] Candidate creation error: " + ex.Message, Colors.Red);
                        }
                    }
                }
                if (candidates.Count == 0)
                {
                    PeasantsLogger.Warn("HirePeasant: 0 candidates created.");
                    PeasantsLogger.Chat(
                    "[Peasants] No candidates could be created.", Colors.Red);
                    return;
                }
                CurrentBaseCost = ComputeBaseCost();
                CurrentCandidates = candidates;
                PeasantsLogger.Info($"Opening CharacterSelector UI with {candidates.Count} companion candidate(s), BaseCost={CurrentBaseCost}.");
                CreateVMLayer(candidates);
            }
            catch (Exception ex)
            {
                PeasantsLogger.Error("PeasantsBehavior.HirePeasant", ex);
                PeasantsLogger.Chat(
                "[Peasants] HirePeasant error: " + ex.Message, Colors.Red);
            }
        }
        private static int PickCandidateAge(bool asCompanion)
        {
            int min, max;
            try
            {
                PeasantsSettings s = PeasantsSettings.Instance;
                if (asCompanion)
                {
                    min = s != null ? s.CompanionMinAge : 22;
                    max = s != null ? s.CompanionMaxAge : 60;
                }
                else
                {
                    min = s != null ? s.BrideMinAge : 18;
                    max = s != null ? s.BrideMaxAge : 22;
                }
            }
            catch
            {
                if (asCompanion) { min = 22; max = 60; }
                else { min = 18; max = 22; }
            }
            if (min < 18) min = 18;
            if (max > 100) max = 100;
            if (max < min) max = min;
            return MBRandom.RandomInt(min, max + 1);
        }
        private static void ForceSetAge(Hero hero, int years)
        {
            if (hero == null) return;
            try
            {
                if (hero.HeroState != CharacterStates.Active)
                {
                    hero.ChangeState(CharacterStates.Active);
                }
                hero.SetBirthDay(CampaignTime.YearsFromNow(-years));
            }
            catch (Exception ex)
            {
                PeasantsLogger.Error($"PeasantsBehavior.ForceSetAge ({hero?.Name})", ex);
                PeasantsLogger.Chat(
                "[Peasants] ForceSetAge error: " + ex.Message, Colors.Red);
            }
        }
        private static void ApplyRandomAppearance(Hero hero, CharacterObject template, bool isFemale)
        {
            if (hero == null || template == null) return;
            try
            {
                BodyProperties min = template.GetBodyPropertiesMin(returnBaseValue: true);
                BodyProperties max = template.GetBodyPropertiesMax(returnBaseValue: true);
                var range = template.BodyPropertyRange;
                string hairTags = range?.HairTags ?? "";
                string beardTags = isFemale ? "" : (range?.BeardTags ?? "");
                string tattooTags = range?.TattooTags ?? "";
                BodyProperties random = FaceGen.GetRandomBodyProperties(
                template.Race,
                isFemale,
                min,
                max,
                0,
                MBRandom.RandomInt(),
                hairTags,
                beardTags,
                tattooTags,
                0.5f);
                int hair = -1;
                int beard = -1;
                try
                {
                    var bpModel = Campaign.Current?.Models?.BodyPropertiesModel;
                    if (bpModel != null)
                    {
                        CultureObject culture = template.Culture;
                        int gender = isFemale ? 1 : 0;
                        int[] hairArr = bpModel.GetHairIndicesForCulture(
                        template.Race, gender, template.Age, culture);
                        if (hairArr != null && hairArr.Length > 0)
                        {
                            hair = hairArr[MBRandom.RandomInt(hairArr.Length)];
                        }
                        if (!isFemale)
                        {
                            int[] beardArr = bpModel.GetBeardIndicesForCulture(
                            template.Race, gender, template.Age, culture);
                            if (beardArr != null && beardArr.Length > 0)
                            {
                                beard = beardArr[MBRandom.RandomInt(beardArr.Length)];
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    PeasantsLogger.Error("PeasantsBehavior.ApplyRandomAppearance -> HairBeard", ex);
                    PeasantsLogger.Chat(
                    "[Peasants] Random hair/beard error: " + ex.Message, Colors.Red);
                }
                if (hair > -1 || beard > -1)
                {
                    FaceGen.SetHair(ref random, hair, beard, -1);
                }
                hero.StaticBodyProperties = random.StaticProperties;
                float minWeight = MathF.Min(min.Weight, max.Weight);
                float maxWeight = MathF.Max(min.Weight, max.Weight);
                float minBuild = MathF.Min(min.Build, max.Build);
                float maxBuild = MathF.Max(min.Build, max.Build);
                hero.Weight = MBRandom.RandomFloatRanged(minWeight, maxWeight);
                hero.Build = MBRandom.RandomFloatRanged(minBuild, maxBuild);
            }
            catch (Exception ex)
            {
                PeasantsLogger.Error($"PeasantsBehavior.ApplyRandomAppearance ({hero?.Name})", ex);
                PeasantsLogger.Chat(
                "[Peasants] ApplyRandomAppearance error: " + ex.Message, Colors.Red);
            }
        }
        private Hero CreatePeasant(bool isFemale, bool asCompanion, int age)
        {
            CharacterObject template = isFemale
            ? Settlement.CurrentSettlement.Culture.Townswoman
            : Settlement.CurrentSettlement.Culture.Townsman;
            Hero newHero = HeroCreator.CreateSpecialHero(
            template,
            Settlement.CurrentSettlement,
            null,
            null,
            age);
            ForceSetAge(newHero, age);
            ApplyRandomAppearance(newHero, template, isFemale);
            List<Equipment> equipments = template.BattleEquipments?.ToList() ?? new List<Equipment>();
            if (equipments.Count > 0)
            {
                newHero.CharacterObject.Equipment.FillFrom(
                CoreExtensions.GetRandomElement(equipments), true);
            }
            if (asCompanion)
            {
                newHero.SetNewOccupation(Occupation.Wanderer);
            }
            PeasantsLogger.Info($"Created Peasant Hero: '{newHero?.Name}', Age={age}, Female={isFemale}, AsCompanion={asCompanion}.");
            return newHero;
        }
        private Hero CreateRecruit(CharacterObject template, bool asCompanion, int age)
        {
            Hero newHero = HeroCreator.CreateSpecialHero(
            template,
            Settlement.CurrentSettlement,
            null,
            null,
            age);
            ForceSetAge(newHero, age);
            ApplyRandomAppearance(newHero, template, template.IsFemale);
            List<Equipment> equipments = template.BattleEquipments?.ToList() ?? new List<Equipment>();
            if (equipments.Count > 0)
            {
                newHero.CharacterObject.Equipment.FillFrom(
                CoreExtensions.GetRandomElement(equipments), true);
            }
            if (asCompanion)
            {
                newHero.SetNewOccupation(Occupation.Wanderer);
            }
            PeasantsLogger.Info($"Created Recruit Hero: '{newHero?.Name}' (Template: {template?.Name}), Age={age}, Female={template?.IsFemale}, AsCompanion={asCompanion}.");
            return newHero;
        }
        public static void CreateVMLayer(List<Hero> heroes)
        {
            try
            {
                if (layer != null)
                {
                    PeasantsLogger.Warn("CreateVMLayer skipped: layer already exists.");
                    return;
                }
                layer = new GauntletLayer("GauntletLayer", 1000, false);
                if (characterSelectorVM == null)
                {
                    characterSelectorVM = new CharacterSelectorVM(heroes);
                }
                characterSelectorVM.RefreshValues();
                gauntletMovie = layer.LoadMovie("CharacterSelector", characterSelectorVM);
                layer.InputRestrictions.SetInputRestrictions(true, InputUsageMask.All);
                ScreenManager.TopScreen.AddLayer(layer);
                layer.IsFocusLayer = true;
                ScreenManager.TrySetFocus(layer);
                PeasantsLogger.Info("GauntletLayer 'CharacterSelector' created and focused.");
            }
            catch (Exception ex)
            {
                PeasantsLogger.Error("PeasantsBehavior.CreateVMLayer", ex);
                PeasantsLogger.Chat(
                "[Peasants] CreateVMLayer error: " + ex.Message, Colors.Red);
                try { DeleteVMLayer(); } catch { }
            }
        }
        public static void DeleteVMLayer()
        {
            try
            {
                ScreenBase topScreen = ScreenManager.TopScreen;
                if (layer != null)
                {
                    layer.InputRestrictions.ResetInputRestrictions();
                    layer.IsFocusLayer = false;
                    if (gauntletMovie != null)
                    {
                        layer.ReleaseMovie(gauntletMovie);
                    }
                    if (topScreen != null)
                    {
                        topScreen.RemoveLayer(layer);
                    }
                    PeasantsLogger.Info("GauntletLayer 'CharacterSelector' removed.");
                }
                layer = null;
                gauntletMovie = null;
                characterSelectorVM = null;
                selectedHero = null;
            }
            catch (Exception ex)
            {
                PeasantsLogger.Error("PeasantsBehavior.DeleteVMLayer", ex);
                PeasantsLogger.Chat(
                "[Peasants] DeleteVMLayer error: " + ex.Message, Colors.Red);
            }
        }
        public static void CleanupUnusedCandidates(Hero chosen)
        {
            try
            {
                if (CurrentCandidates == null) return;
                int removedCount = 0;
                foreach (Hero c in CurrentCandidates)
                {
                    if (c == null || c == chosen) continue;
                    if (!c.IsAlive) continue;
                    try
                    {
                        KillCharacterAction.ApplyByRemove(c, false);
                        removedCount++;
                    }
                    catch (Exception ex)
                    {
                        PeasantsLogger.Error($"PeasantsBehavior.CleanupUnusedCandidates -> Remove ({c.Name})", ex);
                        PeasantsLogger.Chat(
                        "[Peasants] Cleanup failed for " +
                        (c.Name?.ToString() ?? "?") + ": " + ex.Message,
                        Colors.Red);
                    }
                }
                PeasantsLogger.Info($"CleanupUnusedCandidates finished: removed {removedCount} unused hero(es). Chosen: '{chosen?.Name?.ToString() ?? "NONE"}'.");
                CurrentCandidates.Clear();
            }
            catch (Exception ex)
            {
                PeasantsLogger.Error("PeasantsBehavior.CleanupUnusedCandidates", ex);
                PeasantsLogger.Chat(
                "[Peasants] CleanupUnusedCandidates error: " + ex.Message, Colors.Red);
            }
        }
        public override void RegisterEvents()
        {
            CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, AddMenuItems);
            PeasantsLogger.Info("PeasantsBehavior.RegisterEvents: OnSessionLaunchedEvent listener registered.");
        }
        public override void SyncData(IDataStore dataStore)
        {
        }
        private static List<Hero> GetSuitableFamilyMembers()
        {
            List<Hero> result = new List<Hero>();
            try
            {
                if (Hero.MainHero == null) return result;
                if (Campaign.Current?.AliveHeroes == null) return result;
                foreach (Hero hero in Campaign.Current.AliveHeroes)
                {
                    try
                    {
                        bool suitable =
                        hero.Clan == Hero.MainHero.Clan &&
                        hero.Age >= 18f &&
                        hero.Spouse == null &&
                        hero.Occupation == Occupation.Lord;
                        if (suitable) result.Add(hero);
                    }
                    catch { }
                }
            }
            catch (Exception ex)
            {
                PeasantsLogger.Error("PeasantsBehavior.GetSuitableFamilyMembers", ex);
                PeasantsLogger.Chat(
                "[Peasants] GetSuitableFamilyMembers error: " + ex.Message, Colors.Red);
            }
            return result;
        }
        private void AddMenuItems(CampaignGameStarter campaignGameStarter)
        {
            try
            {
                campaignGameStarter.AddGameMenuOption(
                "village",
                "marry_peasant",
                "{=PS_MenuMarry}Arrange a marriage",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Submenu;
                    bool hasCandidates = GetSuitableFamilyMembers().Count > 0;
                    bool allowed = IsHireAllowed(out string reason);
                    args.IsEnabled = hasCandidates && allowed;
                    if (!hasCandidates)
                        args.Tooltip = new TextObject("{=PS_MenuNoSingle}You have no single clan members.", null);
                    else if (!allowed && !string.IsNullOrEmpty(reason))
                        args.Tooltip = new TextObject(reason, null);
                    else
                        args.Tooltip = new TextObject("{=PS_MenuMarryTooltip}Marry a family member to a local peasant", null);
                    return true;
                },
                args => { ShowFamilyList(); },
                false, 1, false, null);
                campaignGameStarter.AddGameMenuOption(
                "village",
                "recruit_peasant",
                "{=PS_MenuRecruit}Recruit a companion",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Submenu;
                    bool limitReached = IsCompanionLimitReached();
                    bool allowed = IsHireAllowed(out string reason);
                    args.IsEnabled = !limitReached && allowed;
                    if (limitReached)
                        args.Tooltip = new TextObject("{=PS_MenuCompLimit}Companion limit reached.", null);
                    else if (!allowed && !string.IsNullOrEmpty(reason))
                        args.Tooltip = new TextObject(reason, null);
                    else
                        args.Tooltip = new TextObject("{=PS_MenuRecruitTooltip}Hire a peasant Companion", null);
                    return true;
                },
                args => { HirePeasant(); },
                false, 1, false, null);
                PeasantsLogger.Info("Village game menu options ('marry_peasant', 'recruit_peasant') added successfully.");
            }
            catch (Exception ex)
            {
                PeasantsLogger.Error("PeasantsBehavior.AddMenuItems", ex);
                PeasantsLogger.Chat(
                "[Peasants] AddMenuItems error: " + ex.Message, Colors.Red);
            }
        }
        private void ShowFamilyList()
        {
            PeasantsLogger.Info($"ShowFamilyList triggered at settlement '{Settlement.CurrentSettlement?.Name?.ToString() ?? "NULL"}'.");
            try
            {
                List<Hero> familyMembers = GetSuitableFamilyMembers();
                PeasantsLogger.Info($"Found {familyMembers.Count} suitable unmarried family member(s).");
                if (familyMembers.Count < 1)
                {
                    InformationManager.ShowInquiry(
                    new InquiryData(
                    new TextObject("{=PS_InquiryMarryTitle}Arrange Marriage Not Possible", null).ToString(),
                    new TextObject("{=PS_InquiryMarryBody}You have no single clan members", null).ToString(),
                    true, false,
                    "OK", "",
                    null, null),
                    true, false);
                    return;
                }
                List<InquiryElement> inquiryElements = new List<InquiryElement>();
                foreach (Hero hero in familyMembers)
                {
                    try
                    {
                        inquiryElements.Add(new InquiryElement(
                        hero.CharacterObject.HeroObject,
                        hero.Name + " - " + hero.Age.ToString("0"),
                        new CharacterImageIdentifier(CharacterCode.CreateFrom(hero.CharacterObject))));
                    }
                    catch (Exception ex)
                    {
                        PeasantsLogger.Error($"PeasantsBehavior.ShowFamilyList -> AddElement ({hero?.Name})", ex);
                        PeasantsLogger.Chat(
                        "[Peasants] Skipped hero in family list: " + ex.Message, Colors.Red);
                    }
                }
                if (inquiryElements.Count < 1)
                {
                    InformationManager.ShowInquiry(
                    new InquiryData(
                    new TextObject("{=PS_InquiryMarryTitle}Arrange Marriage Not Possible", null).ToString(),
                    new TextObject("{=PS_InquiryMarryBody}You have no single clan members", null).ToString(),
                    true, false,
                    "OK", "",
                    null, null),
                    true, false);
                    return;
                }
                MBInformationManager.ShowMultiSelectionInquiry(
                new MultiSelectionInquiryData(
                new TextObject("{=PS_InquirySelectTitle}Members Suitable For Marriage", null).ToString(),
                "",
                inquiryElements,
                true,
                1,
                1,
                new TextObject("{=PS_InquiryContinue}Continue", null).ToString(),
                null,
                args =>
                {
                    try
                    {
                        if (args == null || !args.Any()) return;
                        InformationManager.HideInquiry();
                        SubModule.ExecuteActionOnNextTick(() =>
                        {
                            Hero picked = args.Select(e => e.Identifier as Hero).FirstOrDefault();
                            PeasantsLogger.Info($"Family member picked for marriage: '{picked?.Name?.ToString() ?? "NULL"}'.");
                            if (picked != null) Part2(picked);
                        });
                    }
                    catch (Exception ex)
                    {
                        PeasantsLogger.Error("PeasantsBehavior.ShowFamilyList -> AffirmativeCallback", ex);
                        PeasantsLogger.Chat(
        "[Peasants] Inquiry affirmative error: " + ex.Message, Colors.Red);
                    }
                },
                null,
                "",
                false
                ),
                false,
                false);
            }
            catch (Exception ex)
            {
                PeasantsLogger.Error("PeasantsBehavior.ShowFamilyList", ex);
                PeasantsLogger.Chat(
                "[Peasants] ShowFamilyList error: " + ex.Message, Colors.Red);
            }
        }
        private void Part2(Hero hero)
        {
            PeasantsLogger.Info($"Part2 (marriage candidate generation) started for '{hero?.Name?.ToString() ?? "NULL"}' at '{Settlement.CurrentSettlement?.Name?.ToString() ?? "NULL"}'.");
            try
            {
                if (Settlement.CurrentSettlement == null)
                {
                    PeasantsLogger.Warn("Part2 aborted: CurrentSettlement is null.");
                    PeasantsLogger.Chat(
                    "[Peasants] Not in a settlement — cannot arrange marriage.",
                    Colors.Red);
                    return;
                }
                if (hero == null)
                {
                    PeasantsLogger.Warn("Part2 aborted: selected family member is null.");
                    PeasantsLogger.Chat(
                    "[Peasants] No family member selected.",
                    Colors.Red);
                    return;
                }
                selectedHero = hero;
                List<Hero> qualified = GetQualifiedNotables();
                if (qualified.Count == 0)
                {
                    PeasantsLogger.Warn("Part2 aborted: No qualified notables.");
                    PeasantsLogger.Chat(
                    "[Peasants] No qualified notables — cannot create candidates.", Colors.Red);
                    return;
                }
                List<Hero> candidates = new List<Hero>();
                foreach (Hero notable in qualified)
                {
                    List<CharacterObject> troops = new List<CharacterObject>();
                    try
                    {
                        if (notable.VolunteerTypes != null)
                        {
                            foreach (CharacterObject troop in notable.VolunteerTypes)
                            {
                                if (troop != null && hero.IsFemale != troop.IsFemale)
                                {
                                    troops.Add(troop);
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        PeasantsLogger.Error($"PeasantsBehavior.Part2 -> GatheringTroops ({notable?.Name})", ex);
                        PeasantsLogger.Chat(
                        "[Peasants] Gathering troops error: " + ex.Message, Colors.Red);
                    }
                    for (int k = 0; k < 3; k++)
                    {
                        try
                        {
                            int age = PickCandidateAge(asCompanion: false);
                            bool tryRecruit = MBRandom.RandomInt(0, 100) < GetVolunteerChance()
                            && troops.Count > 0;
                            if (tryRecruit)
                            {
                                CharacterObject troop = CoreExtensions.GetRandomElement(troops);
                                candidates.Add(CreateRecruit(troop, asCompanion: false, age: age));
                            }
                            else
                            {
                                candidates.Add(CreatePeasant(!hero.IsFemale, asCompanion: false, age: age));
                            }
                        }
                        catch (Exception ex)
                        {
                            PeasantsLogger.Error("PeasantsBehavior.Part2 -> CandidateLoop", ex);
                            PeasantsLogger.Chat(
                            "[Peasants] Candidate creation error: " + ex.Message, Colors.Red);
                        }
                    }
                }
                if (candidates.Count == 0)
                {
                    PeasantsLogger.Warn("Part2: 0 marriage candidates created.");
                    PeasantsLogger.Chat(
                    "[Peasants] No candidates could be created.", Colors.Red);
                    return;
                }
                CurrentBaseCost = ComputeBaseCost();
                CurrentCandidates = candidates;
                PeasantsLogger.Info($"Opening CharacterSelector UI for marriage with {candidates.Count} candidate(s), BaseCost={CurrentBaseCost}.");
                CreateVMLayer(candidates);
            }
            catch (Exception ex)
            {
                PeasantsLogger.Error("PeasantsBehavior.Part2", ex);
                PeasantsLogger.Chat(
                "[Peasants] Part2 error: " + ex.Message, Colors.Red);
            }
        }
        public static bool IsCompanionLimitReached()
        {
            try
            {
                if (Clan.PlayerClan == null) return false;
                int limit = Clan.PlayerClan.CompanionLimit;
                int current = CountPlayerCompanions();
                return current >= limit;
            }
            catch (Exception ex)
            {
                PeasantsLogger.Error("PeasantsBehavior.IsCompanionLimitReached", ex);
                PeasantsLogger.Chat(
                "[Peasants] IsCompanionLimitReached error: " + ex.Message, Colors.Red);
                return false;
            }
        }
        public static int CountPlayerCompanions()
        {
            try
            {
                if (Clan.PlayerClan == null) return 0;
                int count = 0;
                foreach (Hero h in Clan.PlayerClan.Companions)
                {
                    try
                    {
                        if (h == null) continue;
                        if (!h.IsAlive) continue;
                        if (h.CompanionOf == Clan.PlayerClan) count++;
                    }
                    catch { }
                }
                return count;
            }
            catch (Exception ex)
            {
                PeasantsLogger.Error("PeasantsBehavior.CountPlayerCompanions", ex);
                PeasantsLogger.Chat(
                "[Peasants] CountPlayerCompanions error: " + ex.Message, Colors.Red);
                return 0;
            }
        }
    }
}