using System;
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
using MCM.Common;

using CoreExtensions = TaleWorlds.Core.Extensions;

namespace Peasants
{
    internal class PeasantsBehavior : CampaignBehaviorBase
    {
        public static Hero selectedHero;
        private static GauntletLayer layer;
        private static GauntletMovieIdentifier gauntletMovie;
        private static CharacterSelectorVM characterSelectorVM;

        public static List<Hero> CurrentCandidates = new List<Hero>();
        public static int CurrentBaseCost = 0;

        /// <summary>
        /// Единая точка правды: является ли игрок владельцем текущего поселения.
        /// Если да — все ограничения по отношениям снимаются, цена найма 0.
        /// </summary>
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

                // Владелец поселения — все его знаменитости обязаны служить.
                if (IsPlayerOwnerOfCurrentSettlement()) return all;

                PeasantsSettings settings = PeasantsSettings.Instance;
                if (settings == null || !settings.ConsiderNotableRelations) return all;

                int threshold = settings.NotableRelationThreshold;
                return all.Where(n => GetRelationWithPlayer(n) >= threshold).ToList();
            }
            catch (Exception ex)
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    "[Peasants] GetQualifiedNotables error: " + ex.Message, Colors.Red));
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
                PeasantsSettings settings = PeasantsSettings.Instance;
                if (settings == null) return 0;

                // Владелец не платит ни себе, ни своим нотаблям, ни своему лорду.
                if (IsPlayerOwnerOfCurrentSettlement()) return 0;

                int baseCost = Math.Max(1, settings.BaseHireCost);
                int total = 0;

                if (settings.ConsiderNotableRelations)
                {
                    List<Hero> qualified = GetQualifiedNotables();
                    foreach (Hero n in qualified)
                    {
                        int rel = GetRelationWithPlayer(n);
                        total += baseCost * GetRansomMultiplier(rel);
                    }
                }

                if (settings.ConsiderLordRelations)
                {
                    Hero lord = GetVillageLord();
                    // Защитная проверка: если вдруг лорд — сам игрок (например, владеет
                    // кланом, но не этим поселением — теоретически невозможно, но всё же),
                    // не начисляем 8× базовой цены за «отношения с собой = 0».
                    if (lord != null && lord != Hero.MainHero)
                    {
                        int rel = GetRelationWithPlayer(lord);
                        if (rel >= settings.LordRelationThreshold)
                        {
                            total += baseCost * GetRansomMultiplier(rel);
                        }
                    }
                }

                return total;
            }
            catch (Exception ex)
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    "[Peasants] ComputeBaseCost error: " + ex.Message, Colors.Red));
                return 0;
            }
        }

        public static int ComputeSkillsCost(Hero hero)
        {
            try
            {
                PeasantsSettings settings = PeasantsSettings.Instance;
                if (settings == null || hero == null) return 0;

                // Владелец не покупает навыки, он призывает своих.
                if (IsPlayerOwnerOfCurrentSettlement()) return 0;

                if (!settings.PriceForSkills) return 0;

                int count = settings.BestSkillsToSum;
                int multiplier = settings.SkillMultiplier;

                List<int> values = new List<int>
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

                values.Sort((a, b) => b.CompareTo(a));

                int sum = 0;
                for (int i = 0; i < count && i < values.Count; i++)
                {
                    sum += values[i];
                }

                return sum * multiplier;
            }
            catch (Exception ex)
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    "[Peasants] ComputeSkillsCost error: " + ex.Message, Colors.Red));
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
                    reason = "Not in a settlement.";
                    return false;
                }

                PeasantsSettings settings = PeasantsSettings.Instance;
                if (settings == null)
                {
                    reason = "Settings not loaded.";
                    return false;
                }

                // Владелец поселения — ограничений по отношениям нет.
                if (IsPlayerOwnerOfCurrentSettlement()) return true;

                if (settings.ConsiderNotableRelations)
                {
                    List<Hero> qualified = GetQualifiedNotables();
                    if (qualified.Count == 0)
                    {
                        reason = "No notables meet the relation threshold.";
                        return false;
                    }
                }

                if (settings.ConsiderLordRelations)
                {
                    Hero lord = GetVillageLord();
                    // lord == null больше не блокирует наём — просто не учитываем
                    // его в цене. Блокировка только если лорд есть и отношение плохое.
                    if (lord != null && lord != Hero.MainHero)
                    {
                        int rel = GetRelationWithPlayer(lord);
                        if (rel < settings.LordRelationThreshold)
                        {
                            reason = "Village lord relation too low.";
                            return false;
                        }
                    }
                }

                return true;
            }
            catch (Exception ex)
            {
                reason = "Hire check error: " + ex.Message;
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
                bool useVolunteer = MBRandom.RandomInt(0, 100) < GetVolunteerChance();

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
                        return CreateRecruit(troop, asCompanion: true, age: age);
                    }
                }

                return CreatePeasant(isFemale, asCompanion: true, age: age);
            }
            catch (Exception ex)
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    "[Peasants] CreateHireCandidate error: " + ex.Message, Colors.Red));
                return null;
            }
        }

        private void HirePeasant()
        {
            try

            {
                // Явный сброс: наём — не брак. Даже если предыдущее окно
                // было закрыто некорректно, здесь мы гарантированно чисты.
                selectedHero = null;

                if (IsCompanionLimitReached())
                {
                    InformationManager.DisplayMessage(new InformationMessage(
                        "[Peasants] Companion limit reached — cannot hire more.",
                        Colors.Red));
                    return;
                }

                if (!IsHireAllowed(out string reason))
                {
                    InformationManager.DisplayMessage(new InformationMessage(
                        "[Peasants] " + reason, Colors.Red));
                    return;
                }

                PeasantsSettings settings = PeasantsSettings.Instance;
                if (settings == null) return;

                List<Hero> qualified = GetQualifiedNotables();
                if (qualified.Count == 0)
                {
                    InformationManager.DisplayMessage(new InformationMessage(
                        "[Peasants] No qualified notables — cannot create candidates.", Colors.Red));
                    return;
                }

                int totalCandidates = qualified.Count * 3;

                // GenderFilter: Dropdown<string>
                // 0 = Both, 1 = Men Only, 2 = Women Only
                int genderFilterIndex = settings.GenderFilter.SelectedIndex;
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
                            InformationManager.DisplayMessage(new InformationMessage(
                                "[Peasants] Candidate creation error: " + ex.Message, Colors.Red));
                        }
                    }
                }

                if (candidates.Count == 0)
                {
                    InformationManager.DisplayMessage(new InformationMessage(
                        "[Peasants] No candidates could be created.", Colors.Red));
                    return;
                }

                CurrentBaseCost = ComputeBaseCost();
                CurrentCandidates = candidates;
                CreateVMLayer(candidates);
            }
            catch (Exception ex)
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    "[Peasants] HirePeasant error: " + ex.Message, Colors.Red));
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
                InformationManager.DisplayMessage(new InformationMessage(
                    "[Peasants] ForceSetAge error: " + ex.Message, Colors.Red));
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
                    InformationManager.DisplayMessage(new InformationMessage(
                        "[Peasants] Random hair/beard error: " + ex.Message, Colors.Red));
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
                InformationManager.DisplayMessage(new InformationMessage(
                    "[Peasants] ApplyRandomAppearance error: " + ex.Message, Colors.Red));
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
                    CoreExtensions.GetRandomElement<Equipment>(equipments), true);
            }

            if (asCompanion)
            {
                newHero.SetNewOccupation(Occupation.Wanderer);
            }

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
                    CoreExtensions.GetRandomElement<Equipment>(equipments), true);
            }

            if (asCompanion)
            {
                newHero.SetNewOccupation(Occupation.Wanderer);
            }

            return newHero;
        }

        public static void CreateVMLayer(List<Hero> heroes)
        {
            try
            {
                if (layer != null) return;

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
            }
            catch (Exception ex)
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    "[Peasants] CreateVMLayer error: " + ex.Message, Colors.Red));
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
                }

                layer = null;
                gauntletMovie = null;
                characterSelectorVM = null;

                // Сбрасываем контекст брака: следующее открытие окна
                // не должно унаследовать выбранного родственника
                // от предыдущей отменённой/завершённой сессии.
                selectedHero = null;
            }
            catch (Exception ex)
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    "[Peasants] DeleteVMLayer error: " + ex.Message, Colors.Red));
            }
        }

        public static void CleanupUnusedCandidates(Hero chosen)
        {
            try
            {
                if (CurrentCandidates == null) return;

                foreach (Hero c in CurrentCandidates)
                {
                    if (c == null || c == chosen) continue;
                    if (!c.IsAlive) continue;

                    try
                    {
                        KillCharacterAction.ApplyByRemove(c, false);
                    }
                    catch (Exception ex)
                    {
                        InformationManager.DisplayMessage(new InformationMessage(
                            "[Peasants] Cleanup failed for " +
                            (c.Name?.ToString() ?? "?") + ": " + ex.Message,
                            Colors.Red));
                    }
                }

                CurrentCandidates.Clear();
            }
            catch (Exception ex)
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    "[Peasants] CleanupUnusedCandidates error: " + ex.Message, Colors.Red));
            }
        }

        public override void RegisterEvents()
        {
            CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, AddMenuItems);
        }

        public override void SyncData(IDataStore dataStore)
        {
        }

        /// <summary>
        /// Возвращает список членов клана игрока, подходящих для брака.
        /// Используется и для предиката видимости меню, и для ShowFamilyList.
        /// </summary>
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
                    catch { /* пропускаем кривого героя */ }
                }
            }
            catch (Exception ex)
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    "[Peasants] GetSuitableFamilyMembers error: " + ex.Message, Colors.Red));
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
                    "Arrange a marriage",
                    args =>
                    {
                        args.optionLeaveType = GameMenuOption.LeaveType.Submenu;

                        bool hasCandidates = GetSuitableFamilyMembers().Count > 0;
                        bool allowed = IsHireAllowed(out string reason);

                        args.IsEnabled = hasCandidates && allowed;

                        if (!hasCandidates)
                            args.Tooltip = new TextObject("You have no single clan members.", null);
                        else if (!allowed && !string.IsNullOrEmpty(reason))
                            args.Tooltip = new TextObject(reason, null);
                        else
                            args.Tooltip = new TextObject("Marry a family member to a local peasant", null);

                        return true;
                    },
                    args => { ShowFamilyList(); },
                    false, 1, false, null);

                campaignGameStarter.AddGameMenuOption(
                    "village",
                    "recruit_peasant",
                    "Recruit a companion",
                    args =>
                    {
                        args.optionLeaveType = GameMenuOption.LeaveType.Submenu;

                        bool limitReached = IsCompanionLimitReached();
                        bool allowed = IsHireAllowed(out string reason);

                        args.IsEnabled = !limitReached && allowed;

                        if (limitReached)
                            args.Tooltip = new TextObject("Companion limit reached.", null);
                        else if (!allowed && !string.IsNullOrEmpty(reason))
                            args.Tooltip = new TextObject(reason, null);
                        else
                            args.Tooltip = new TextObject("Hire a peasant Companion", null);

                        return true;
                    },
                    args => { HirePeasant(); },
                    false, 1, false, null);
            }
            catch (Exception ex)
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    "[Peasants] AddMenuItems error: " + ex.Message, Colors.Red));
            }
        }
        private void ShowFamilyList()
        {
            try
            {
                List<Hero> familyMembers = GetSuitableFamilyMembers();

                if (familyMembers.Count < 1)
                {
                    // Должно быть недостижимо (меню скрыто предикатом), но на всякий случай.
                    InformationManager.ShowInquiry(
                        new InquiryData(
                            "Arrange Marriage Not Possible",
                            "You have no single clan members",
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
                        InformationManager.DisplayMessage(new InformationMessage(
                            "[Peasants] Skipped hero in family list: " + ex.Message, Colors.Red));
                    }
                }

                if (inquiryElements.Count < 1)
                {
                    InformationManager.ShowInquiry(
                        new InquiryData(
                            "Arrange Marriage Not Possible",
                            "You have no single clan members",
                            true, false,
                            "OK", "",
                            null, null),
                        true, false);
                    return;
                }

                MBInformationManager.ShowMultiSelectionInquiry(
                    new MultiSelectionInquiryData(
                        "Members Suitable For Marriage",
                        "",
                        inquiryElements,
                        true,
                        1,
                        1,
                        "Continue",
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
                                    if (picked != null) Part2(picked);
                                });
                            }
                            catch (Exception ex)
                            {
                                InformationManager.DisplayMessage(new InformationMessage(
                                    "[Peasants] Inquiry affirmative error: " + ex.Message, Colors.Red));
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
                InformationManager.DisplayMessage(new InformationMessage(
                    "[Peasants] ShowFamilyList error: " + ex.Message, Colors.Red));
            }
        }

        private void Part2(Hero hero)
        {
            try
            {
                if (Settlement.CurrentSettlement == null)
                {
                    InformationManager.DisplayMessage(new InformationMessage(
                        "[Peasants] Not in a settlement — cannot arrange marriage.",
                        Colors.Red));
                    return;
                }

                if (hero == null)
                {
                    InformationManager.DisplayMessage(new InformationMessage(
                        "[Peasants] No family member selected.",
                        Colors.Red));
                    return;
                }

                selectedHero = hero;

                // Та же модель, что и для компаньонов: 3 кандидата от каждого
                // квалифицированного нотабля. При владении деревней квалифицированы все.
                List<Hero> qualified = GetQualifiedNotables();
                if (qualified.Count == 0)
                {
                    InformationManager.DisplayMessage(new InformationMessage(
                        "[Peasants] No qualified notables — cannot create candidates.", Colors.Red));
                    return;
                }

                List<Hero> candidates = new List<Hero>();

                foreach (Hero notable in qualified)
                {
                    // Волонтёры для брака — только из пула ЭТОГО нотабля,
                    // отфильтрованные по противоположному полу к выбранному родственнику.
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
                        InformationManager.DisplayMessage(new InformationMessage(
                            "[Peasants] Gathering troops error: " + ex.Message, Colors.Red));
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
                                CharacterObject troop = CoreExtensions.GetRandomElement<CharacterObject>(troops);
                                candidates.Add(CreateRecruit(troop, asCompanion: false, age: age));
                            }
                            else
                            {
                                candidates.Add(CreatePeasant(!hero.IsFemale, asCompanion: false, age: age));
                            }
                        }
                        catch (Exception ex)
                        {
                            InformationManager.DisplayMessage(new InformationMessage(
                                "[Peasants] Candidate creation error: " + ex.Message, Colors.Red));
                        }
                    }
                }

                if (candidates.Count == 0)
                {
                    InformationManager.DisplayMessage(new InformationMessage(
                        "[Peasants] No candidates could be created.", Colors.Red));
                    return;
                }

                CurrentCandidates = candidates;
                CreateVMLayer(candidates);
            }
            catch (Exception ex)
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    "[Peasants] Part2 error: " + ex.Message, Colors.Red));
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
                InformationManager.DisplayMessage(new InformationMessage(
                    "[Peasants] IsCompanionLimitReached error: " + ex.Message, Colors.Red));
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
                    catch
                    {
                        // Пропускаем кривого героя, не валим весь подсчёт.
                    }
                }
                return count;
            }
            catch (Exception ex)
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    "[Peasants] CountPlayerCompanions error: " + ex.Message, Colors.Red));
                return 0;
            }
        }
    }
}