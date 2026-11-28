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

// Псевдоним, чтобы убрать неоднозначность между TaleWorlds.Core.Extensions
// и TaleWorlds.Engine.GauntletUI.Extensions
using CoreExtensions = TaleWorlds.Core.Extensions;

namespace Peasants
{
    internal class PeasantsBehavior : CampaignBehaviorBase
    {
        public static Hero selectedHero;
        private static GauntletLayer layer;
        private static GauntletMovieIdentifier gauntletMovie;
        private static CharacterSelectorVM characterSelectorVM;

        // Список кандидатов, показанных в текущем окне выбора.
        public static List<Hero> CurrentCandidates = new List<Hero>();

        // Базовая стоимость найма (нотабли + лорд, без навыков).
        // Вычисляется в HirePeasant() и читается CharacterCard в конструкторе.
        public static int CurrentBaseCost = 0;

        // ---------------------------------------------------------------------
        // Отношения
        // ---------------------------------------------------------------------
        private static int GetRelationWithPlayer(Hero hero)
        {
            try
            {
                if (hero == null || Hero.MainHero == null) return 0;
                return CharacterRelationManager.GetHeroRelation(Hero.MainHero, hero);
            }
            catch { return 0; }
        }

        // ---------------------------------------------------------------------
        // Квалифицированные нотабли
        // ---------------------------------------------------------------------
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

                PeasantsSettings settings = PeasantsSettings.Instance;

                // Чекбокс выключен — возвращаем всех живых нотаблей, порог игнорируется.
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

        // ---------------------------------------------------------------------
        // Лорд деревни (глава клана-владельца)
        // ---------------------------------------------------------------------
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

        // ---------------------------------------------------------------------
        // Множитель выкупа по отношению
        // ---------------------------------------------------------------------
        public static int GetRansomMultiplier(int relation)
        {
            if (relation <= 25) return 8;
            if (relation <= 50) return 4;
            if (relation <= 75) return 2;
            return 1;
        }

        // ---------------------------------------------------------------------
        // Базовая стоимость: нотабли + лорд (без навыков)
        // ---------------------------------------------------------------------
        public static int ComputeBaseCost()
        {
            try
            {
                PeasantsSettings settings = PeasantsSettings.Instance;
                if (settings == null) return 0;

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
                    if (lord != null)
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

        // ---------------------------------------------------------------------
        // Стоимость навыков для конкретного кандидата
        // ---------------------------------------------------------------------
        public static int ComputeSkillsCost(Hero hero)
        {
            try
            {
                PeasantsSettings settings = PeasantsSettings.Instance;
                if (settings == null || !settings.PriceForSkills || hero == null) return 0;

                int count = Math.Max(1, Math.Min(18, settings.BestSkillsToSum));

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
                return sum;
            }
            catch (Exception ex)
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    "[Peasants] ComputeSkillsCost error: " + ex.Message, Colors.Red));
                return 0;
            }
        }

        // ---------------------------------------------------------------------
        // Проверка, разрешён ли найм (гейты нотаблей и лорда)
        // ---------------------------------------------------------------------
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
                    if (lord == null)
                    {
                        reason = "Village lord not found.";
                        return false;
                    }

                    int rel = GetRelationWithPlayer(lord);
                    if (rel < settings.LordRelationThreshold)
                    {
                        reason = "Village lord relation too low.";
                        return false;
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

        // ---------------------------------------------------------------------
        // Шанс волонтёра (0..100)
        // ---------------------------------------------------------------------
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

        // ---------------------------------------------------------------------
        // Создание одного кандидата в компаньоны
        // ---------------------------------------------------------------------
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

        // ---------------------------------------------------------------------
        // Найм компаньона
        // ---------------------------------------------------------------------
        private void HirePeasant()
        {
            try
            {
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

                // Распределение пола
                PeasantGenderFilter genderFilter = settings.GenderFilter;
                List<bool> genders = new List<bool>();

                if (genderFilter == PeasantGenderFilter.Both)
                {
                    int men = totalCandidates / 2;
                    int women = totalCandidates / 2;
                    int extra = totalCandidates % 2;

                    for (int i = 0; i < men; i++) genders.Add(false);
                    for (int i = 0; i < women; i++) genders.Add(true);
                    for (int i = 0; i < extra; i++) genders.Add(MBRandom.RandomInt(0, 2) == 0);
                }
                else if (genderFilter == PeasantGenderFilter.MenOnly)
                {
                    for (int i = 0; i < totalCandidates; i++) genders.Add(false);
                }
                else
                {
                    for (int i = 0; i < totalCandidates; i++) genders.Add(true);
                }

                // Перемешиваем, чтобы пол не был привязан к порядку нотаблей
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

        // ---------------------------------------------------------------------
        // Возраст кандидата
        // ---------------------------------------------------------------------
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

            // Верхняя граница эксклюзивна, поэтому +1
            return MBRandom.RandomInt(min, max + 1);
        }

        // ---------------------------------------------------------------------
        // Принудительная установка возраста
        // ---------------------------------------------------------------------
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

        // ---------------------------------------------------------------------
        // Уникальная внешность
        // ---------------------------------------------------------------------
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

        // ---------------------------------------------------------------------
        // Создание крестьянина
        // ---------------------------------------------------------------------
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

        // ---------------------------------------------------------------------
        // Создание героя по шаблону (волонтёр)
        // ---------------------------------------------------------------------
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

        // ---------------------------------------------------------------------
        // UI: создание и удаление Gauntlet-слоя
        // ---------------------------------------------------------------------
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
            }
            catch (Exception ex)
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    "[Peasants] DeleteVMLayer error: " + ex.Message, Colors.Red));
            }
        }

        // ---------------------------------------------------------------------
        // Удаление неиспользованных кандидатов
        // ---------------------------------------------------------------------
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

        // ---------------------------------------------------------------------
        // CampaignBehaviorBase
        // ---------------------------------------------------------------------
        public override void RegisterEvents()
        {
            CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, AddMenuItems);
        }

        public override void SyncData(IDataStore dataStore)
        {
        }

        // ---------------------------------------------------------------------
        // Пункты меню в деревне
        // ---------------------------------------------------------------------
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
                        args.IsEnabled = true;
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
                        args.IsEnabled = true;
                        args.Tooltip = new TextObject("Hire a peasant Companion", null);

                        // Видимость через IsHireAllowed — учитывает и нотаблей, и лорда.
                        return IsHireAllowed(out _);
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

        // ---------------------------------------------------------------------
        // Шаг 1: выбор члена клана для брака
        // ---------------------------------------------------------------------
        private void ShowFamilyList()
        {
            try
            {
                List<InquiryElement> inquiryElements = new List<InquiryElement>();

                foreach (Hero hero in Campaign.Current.AliveHeroes)
                {
                    try
                    {
                        bool suitable =
                            hero.Clan == Hero.MainHero.Clan &&
                            hero.Age >= 18f &&
                            hero.Spouse == null &&
                            hero.Occupation == Occupation.Lord;

                        if (!suitable) continue;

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

        // ---------------------------------------------------------------------
        // Шаг 2: генерация кандидатов для брака
        // Gender Filter, Notable/Lord гейты и цена здесь НЕ применяются.
        // Volunteer Proportion применяется.
        // ---------------------------------------------------------------------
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

                selectedHero = hero;

                List<Hero> candidates = new List<Hero>();
                List<CharacterObject> troops = new List<CharacterObject>();

                try
                {
                    foreach (Hero notable in Settlement.CurrentSettlement.Notables)
                    {
                        if (notable == null) continue;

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

                for (int i = 0; i < 10; i++)
                {
                    try
                    {
                        int age = PickCandidateAge(asCompanion: false);

                        bool tryRecruit = MBRandom.RandomInt(0, 100) < GetVolunteerChance() && troops.Count > 0;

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
    }
}