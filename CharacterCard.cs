using System;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.Items;
using TaleWorlds.Core;
using TaleWorlds.Core.ViewModelCollection;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using static TaleWorlds.CampaignSystem.Hero;
using static TaleWorlds.Core.ViewModelCollection.CharacterViewModel;

namespace Peasants
{
    public class CharacterCard : ViewModel
    {
        private CharacterViewModel _unitCharacter;
        private Hero _hero;
        private MBBindingList<EncyclopediaSkillVM> _skills;

        private int _price;
        private int _skillsCost;
        private bool _isAffordable;

        public string Name
        {
            get
            {
                try
                {
                    if (_hero == null) return "?";

                    TextObject text = new TextObject("{=PS_CardNameAge}{NAME}\n(Age : {AGE})", null);
                    text.SetTextVariable("NAME", _hero.Name);
                    text.SetTextVariable("AGE", (int)_hero.Age);
                    return text.ToString();
                }
                catch
                {
                    return "?";
                }
            }
        }

        [DataSourceProperty]
        public CharacterViewModel UnitCharacter
        {
            get => _unitCharacter;
            set
            {
                if (value != _unitCharacter)
                {
                    _unitCharacter = value;
                    OnPropertyChangedWithValue(value, "UnitCharacter");
                }
            }
        }

        [DataSourceProperty]
        public MBBindingList<EncyclopediaSkillVM> Skills
        {
            get => _skills;
            set
            {
                if (value != _skills)
                {
                    _skills = value;
                    OnPropertyChangedWithValue(value, "Skills");
                }
            }
        }

        [DataSourceProperty]
        public int Price
        {
            get => _price;
            set
            {
                if (value != _price)
                {
                    _price = value;
                    OnPropertyChangedWithValue(value, "Price");
                    OnPropertyChangedWithValue(PriceText, "PriceText");
                }
            }
        }

        [DataSourceProperty]
        public string PriceText
        {
            get
            {
                try
                {
                    if (PeasantsBehavior.IsPlayerOwnerOfCurrentSettlement())
                    {
                        return new TextObject("{=PS_CardFreeOwner}Free (owner)", null).ToString();
                    }
                }
                catch { }

                TextObject priceObj = new TextObject("{=PS_CardPrice}-{PRICE} denars", null);
                priceObj.SetTextVariable("PRICE", _price);
                return priceObj.ToString();
            }
        }

        [DataSourceProperty]
        public string InfluencePenaltyText
        {
            get
            {
                try
                {
                    if (PeasantsBehavior.selectedHero == null) return string.Empty;

                    PeasantsSettings settings = PeasantsSettings.Instance;
                    Clan playerClan = Clan.PlayerClan;
                    if (settings == null || playerClan == null || !settings.EnableInfluencePenalty)
                        return string.Empty;

                    int multiplier = settings.ScalePenaltyByClanTier
                        ? PeasantsBehavior.GetClanTierPenaltyMultiplier(playerClan.Tier)
                        : 1;

                    int infLoss = settings.InfluencePenalty * multiplier;
                    TextObject infObj = new TextObject("{=PS_CardPenaltyInf}-{INF} Influence", null);
                    infObj.SetTextVariable("INF", infLoss);
                    return infObj.ToString();
                }
                catch { return string.Empty; }
            }
        }

        [DataSourceProperty]
        public string RenownPenaltyText
        {
            get
            {
                try
                {
                    if (PeasantsBehavior.selectedHero == null) return string.Empty;

                    PeasantsSettings settings = PeasantsSettings.Instance;
                    Clan playerClan = Clan.PlayerClan;
                    if (settings == null || playerClan == null || !settings.EnableRenownPenalty)
                        return string.Empty;

                    int multiplier = settings.ScalePenaltyByClanTier
                        ? PeasantsBehavior.GetClanTierPenaltyMultiplier(playerClan.Tier)
                        : 1;

                    int renownLoss = settings.RenownPenalty * multiplier;
                    TextObject renownObj = new TextObject("{=PS_CardPenaltyRenown}-{RENOWN} Renown", null);
                    renownObj.SetTextVariable("RENOWN", renownLoss);
                    return renownObj.ToString();
                }
                catch { return string.Empty; }
            }
        }

        [DataSourceProperty]
        public bool HasInfluencePenalty => !string.IsNullOrEmpty(InfluencePenaltyText);

        [DataSourceProperty]
        public bool HasRenownPenalty => !string.IsNullOrEmpty(RenownPenaltyText);

        [DataSourceProperty]
        public bool IsAffordable
        {
            get => _isAffordable;
            set
            {
                if (value != _isAffordable)
                {
                    _isAffordable = value;
                    OnPropertyChangedWithValue(value, "IsAffordable");
                    OnPropertyChangedWithValue(PriceColor, "PriceColor");
                }
            }
        }

        [DataSourceProperty]
        public string PriceColor => _isAffordable ? "#FFFFFFFF" : "#FFFF4040";

        [DataSourceProperty]
        public string PenaltyColor => "#FF3030FF";

        public CharacterCard(Hero hero)
        {
            _hero = hero;
            UnitCharacter = new CharacterViewModel(StanceTypes.None);

            try
            {
                if (_hero?.CharacterObject != null)
                {
                    UnitCharacter.FillFrom(_hero.CharacterObject, -1);
                }
            }
            catch (System.Exception ex)
            {
                PeasantsLogger.Error($"CharacterCard.FillFrom ({_hero?.Name})", ex);
                PeasantsLogger.Chat("[Peasants] Card FillFrom error: " + ex.Message, Colors.Red);
            }

            Skills = new MBBindingList<EncyclopediaSkillVM>();

            if (_hero != null)
            {
                try
                {
                    Skills.Add(new EncyclopediaSkillVM(DefaultSkills.OneHanded, _hero.GetSkillValue(DefaultSkills.OneHanded)));
                    Skills.Add(new EncyclopediaSkillVM(DefaultSkills.TwoHanded, _hero.GetSkillValue(DefaultSkills.TwoHanded)));
                    Skills.Add(new EncyclopediaSkillVM(DefaultSkills.Polearm, _hero.GetSkillValue(DefaultSkills.Polearm)));
                    Skills.Add(new EncyclopediaSkillVM(DefaultSkills.Bow, _hero.GetSkillValue(DefaultSkills.Bow)));
                    Skills.Add(new EncyclopediaSkillVM(DefaultSkills.Crossbow, _hero.GetSkillValue(DefaultSkills.Crossbow)));
                    Skills.Add(new EncyclopediaSkillVM(DefaultSkills.Throwing, _hero.GetSkillValue(DefaultSkills.Throwing)));
                    Skills.Add(new EncyclopediaSkillVM(DefaultSkills.Athletics, _hero.GetSkillValue(DefaultSkills.Athletics)));
                    Skills.Add(new EncyclopediaSkillVM(DefaultSkills.Riding, _hero.GetSkillValue(DefaultSkills.Riding)));
                }
                catch (System.Exception ex)
                {
                    PeasantsLogger.Error($"CharacterCard.Skills ({_hero?.Name})", ex);
                    PeasantsLogger.Chat("[Peasants] Card skills error: " + ex.Message, Colors.Red);
                }
            }

            try
            {
                int baseCost = PeasantsBehavior.CurrentBaseCost;
                _skillsCost = PeasantsBehavior.ComputeSkillsCost(_hero);
                Price = baseCost + _skillsCost;
                int playerGold = Hero.MainHero?.Gold ?? 0;
                IsAffordable = Hero.MainHero != null && playerGold >= Price;

                PeasantsLogger.Info($"Card created: Name='{_hero?.Name?.ToString() ?? "NULL"}', Age={(int)(_hero?.Age ?? 0)}, Female={_hero?.IsFemale}, BaseCost={baseCost}, SkillsCost={_skillsCost}, TotalPrice={Price}, PlayerGold={playerGold}, Affordable={IsAffordable}");
            }
            catch (System.Exception ex)
            {
                PeasantsLogger.Error($"CharacterCard.PriceCalc ({_hero?.Name})", ex);
                PeasantsLogger.Chat("[Peasants] Card price error: " + ex.Message, Colors.Red);
                _skillsCost = 0;
                Price = 0;
                IsAffordable = true;
            }
        }

        private static string Cn(Hero h) => h?.Clan?.Name?.ToString() ?? "NULL";

        public void Click()
        {
            PeasantsLogger.Info($"CharacterCard.Click invoked for candidate '{_hero?.Name?.ToString() ?? "NULL"}' (Price: {Price}, SkillsCost: {_skillsCost}, Affordable: {IsAffordable}).");

            try
            {
                Hero marriageTarget = PeasantsBehavior.selectedHero;

                // ===================== БРАК =====================
                if (marriageTarget != null)
                {
                    PeasantsLogger.Info($"Marriage flow started: Target='{marriageTarget.Name}' (Clan: {Cn(marriageTarget)}), Candidate='{_hero?.Name}' (Clan: {Cn(_hero)}), Price={Price}, SkillsCost={_skillsCost}.");

                    if (!IsAffordable)
                    {
                        PeasantsLogger.Warn($"Marriage aborted: not enough gold. Need {Price}, have {Hero.MainHero?.Gold ?? 0}.");
                        PeasantsLogger.Chat(
                            "[Peasants] Not enough gold: need " + Price +
                            ", have " + (Hero.MainHero?.Gold ?? 0) + ".",
                            Colors.Red);
                        return;
                    }
                    Clan originalClan = _hero.Clan;
                    Occupation originalOccupation = _hero.Occupation;
                    _hero.ChangeState(CharacterStates.Active);
                    _hero.SetNewOccupation(Occupation.Lord);
                    if (marriageTarget.Clan == null)
                    {
                        marriageTarget.Clan = Hero.MainHero.Clan;
                    }
                    Clan targetClan = marriageTarget.Clan ?? Hero.MainHero.Clan;
                    if (_hero.Clan != targetClan)
                    {
                        _hero.Clan = targetClan;
                    }
                    PeasantsLogger.Info($"Applying MarriageAction between '{marriageTarget.Name}' and '{_hero.Name}' (TargetClan: {targetClan?.Name}).");
                    MarriageAction.Apply(marriageTarget, _hero, true);
                    if (_hero.Spouse != null)
                    {
                        if (Price > 0)
                        {
                            PeasantsBehavior.DistributePayment(_hero, _skillsCost);
                        }
                        PeasantsBehavior.ApplyMarriagePenalties();
                        _hero.SetHasMet();
                        AddHeroToPartyAction.Apply(_hero, MobileParty.MainParty, true);
                        PeasantsLogger.Info($"Marriage succeeded! '{_hero.Name}' married to '{_hero.Spouse.Name}' and added to MainParty.");
                    }
                    else
                    {
                        PeasantsLogger.Warn($"MarriageAction.Apply did nothing (_hero.Spouse is null). Rolling back clan and occupation for '{_hero.Name}'.");
                        try
                        {
                            if (_hero.Clan != originalClan)
                            {
                                _hero.Clan = originalClan;
                            }
                            _hero.SetNewOccupation(originalOccupation);
                            PeasantsLogger.Info($"Rollback completed for '{_hero.Name}'.");
                        }
                        catch (Exception rbEx)
                        {
                            PeasantsLogger.Error("CharacterCard.Click -> MarriageRollback", rbEx);
                            PeasantsLogger.Chat(
                            "[Peasants] Marriage rollback error: " + rbEx.Message,
                            Colors.Red);
                        }
                        PeasantsLogger.Chat(
                        "[Peasants] MarriageAction.Apply() did nothing. " +
                        "One of the participants has CanMarry() == false. " +
                        "Hero clan/occupation rolled back.",
                        Colors.Red);
                    }
                    PeasantsBehavior.selectedHero = null;
                }
                else
                {
                    // =================== НАЁМ КОМПАНЬОНА ===================
                    PeasantsLogger.Info($"Companion hire flow started for '{_hero?.Name}', Price={Price}, SkillsCost={_skillsCost}.");
                    if (PeasantsBehavior.IsCompanionLimitReached())
                    {
                        PeasantsLogger.Warn("Companion hire aborted in Click(): companion limit reached.");
                        PeasantsLogger.Chat(
                        "[Peasants] Companion limit reached — hire cancelled. " +
                        "(Защитная проверка в Click().)",
                        Colors.Red);
                        PeasantsBehavior.CleanupUnusedCandidates(null);
                        PeasantsBehavior.DeleteVMLayer();
                        return;
                    }
                    if (!IsAffordable)
                    {
                        PeasantsLogger.Warn($"Companion hire aborted: not enough gold. Need {Price}, have {Hero.MainHero?.Gold ?? 0}.");
                        PeasantsLogger.Chat(
                        "[Peasants] Not enough gold: need " + Price +
                        ", have " + (Hero.MainHero?.Gold ?? 0) + ".",
                        Colors.Red);
                        return;
                    }
                    _hero.ChangeState(CharacterStates.Active);
                    _hero.SetNewOccupation(Occupation.Wanderer);
                    if (Price > 0)
                    {
                        PeasantsBehavior.DistributePayment(_hero, _skillsCost);
                    }
                    AddCompanionAction.Apply(Clan.PlayerClan, _hero);
                    _hero.SetHasMet();
                    AddHeroToPartyAction.Apply(_hero, MobileParty.MainParty, true);
                    PeasantsLogger.Info($"Companion '{_hero.Name}' successfully hired for {Price} denars and added to MainParty.");
                    PeasantsLogger.Chat(
                    "[Peasants] Hired for " + Price + " denars.",
                    Colors.Yellow);
                }
                PeasantsBehavior.CleanupUnusedCandidates(_hero);
                PeasantsBehavior.DeleteVMLayer();
            }
            catch (System.Exception ex)
            {
                PeasantsLogger.Error("CharacterCard.Click", ex);
                PeasantsLogger.Chat(
                "[Peasants] Click EXCEPTION: " + ex.Message + "\n" + ex.StackTrace,
                Colors.Red);
                try { PeasantsBehavior.DeleteVMLayer(); } catch { }
            }
        }
        public override void RefreshValues()
        {
            base.RefreshValues();
        }
    }
}
