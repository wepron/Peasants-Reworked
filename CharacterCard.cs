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
        private bool _isAffordable;

        public string Name
        {
            get
            {
                try
                {
                    if (_hero == null) return "?";

                    TextObject text = new TextObject("{NAME}\n(Age : {AGE})", null);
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
                    // Владелец поселения ничего не платит — показываем это явно,
                    // чтобы "Price: 0 denars" не читалось как баг.
                    if (PeasantsBehavior.IsPlayerOwnerOfCurrentSettlement())
                    {
                        return "Free (owner)";
                    }
                }
                catch
                {
                    // не критично, падаем в обычный текст ниже
                }
                return "Price: " + _price + " denars";
            }
        }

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
                InformationManager.DisplayMessage(new InformationMessage(
                    "[Peasants] Card FillFrom error: " + ex.Message, Colors.Red));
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
                    InformationManager.DisplayMessage(new InformationMessage(
                        "[Peasants] Card skills error: " + ex.Message, Colors.Red));
                }
            }

            // Цена считается один раз при создании карточки.
            // CurrentBaseCost уже установлен в PeasantsBehavior.HirePeasant()/Part2().
            // При владении поселением оба слагаемых = 0, Price = 0.
            try
            {
                int baseCost = PeasantsBehavior.CurrentBaseCost;
                int skillsCost = PeasantsBehavior.ComputeSkillsCost(_hero);
                Price = baseCost + skillsCost;
                IsAffordable = Hero.MainHero != null && Hero.MainHero.Gold >= Price;
            }
            catch (System.Exception ex)
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    "[Peasants] Card price error: " + ex.Message, Colors.Red));
                Price = 0;
                IsAffordable = true;
            }
        }

        private static string Cn(Hero h) => h?.Clan?.Name?.ToString() ?? "NULL";

        public void Click()
        {
            try
            {
                // Захватываем контекст в локальную переменную один раз.
                // Это защита от гонок, если PeasantsBehavior.selectedHero
                // поменяется где-то между чтениями в этом методе.
                Hero marriageTarget = PeasantsBehavior.selectedHero;

                // ===================== БРАК =====================
                if (marriageTarget != null)
                {
                    if (!IsAffordable)
                    {
                        InformationManager.DisplayMessage(new InformationMessage(
                            "[Peasants] Not enough gold: need " + Price +
                            ", have " + (Hero.MainHero?.Gold ?? 0) + ".",
                            Colors.Red));
                        return;
                    }

                    if (Price > 0)
                    {
                        GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, null, Price, true);
                    }

                    // Сохраняем исходное состояние для отката.
                    // Снимаем ДО мутаций, чтобы при провале брака
                    // не оставить героя в чужом клане / лордом.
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

                    MarriageAction.Apply(marriageTarget, _hero, true);

                    if (_hero.Spouse != null)
                    {
                        _hero.SetHasMet();
                        AddHeroToPartyAction.Apply(_hero, MobileParty.MainParty, true);
                    }
                    else
                    {
                        // Откат: брак не состоялся — не оставляем героя
                        // в клане игрока и не оставляем его лордом.
                        try
                        {
                            if (_hero.Clan != originalClan)
                            {
                                _hero.Clan = originalClan;
                            }
                            _hero.SetNewOccupation(originalOccupation);
                        }
                        catch (Exception rbEx)
                        {
                            InformationManager.DisplayMessage(new InformationMessage(
                                "[Peasants] Marriage rollback error: " + rbEx.Message,
                                Colors.Red));
                        }

                        InformationManager.DisplayMessage(new InformationMessage(
                            "[Peasants] MarriageAction.Apply() did nothing. " +
                            "One of the participants has CanMarry() == false. " +
                            "Hero clan/occupation rolled back.",
                            Colors.Red));
                    }

                    // Явный сброс контекста брака — не ждём DeleteVMLayer,
                    // чтобы даже при исключении ниже selectedHero не утёк.
                    PeasantsBehavior.selectedHero = null;
                }
                else
                {
                    // =================== НАЁМ КОМПАНЬОНА ===================
                    if (PeasantsBehavior.IsCompanionLimitReached())
                    {
                        InformationManager.DisplayMessage(new InformationMessage(
                            "[Peasants] Companion limit reached — hire cancelled. " +
                            "(Защитная проверка в Click().)",
                            Colors.Red));

                        PeasantsBehavior.CleanupUnusedCandidates(null);
                        PeasantsBehavior.DeleteVMLayer();
                        return;
                    }

                    // Цена уже посчитана в конструкторе. Если денег не хватает —
                    // не нанимаем, окно не закрываем, кандидатов не трогаем.
                    if (!IsAffordable)
                    {
                        InformationManager.DisplayMessage(new InformationMessage(
                            "[Peasants] Not enough gold: need " + Price +
                            ", have " + (Hero.MainHero?.Gold ?? 0) + ".",
                            Colors.Red));
                        return;
                    }

                    _hero.ChangeState(CharacterStates.Active);
                    _hero.SetNewOccupation(Occupation.Wanderer);

                    // Списываем стоимость найма (деньги уходят «в никуда»).
                    // При владении поселением Price == 0, транзакция пропускается.
                    if (Price > 0)
                    {
                        GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, null, Price, true);
                    }

                    AddCompanionAction.Apply(Clan.PlayerClan, _hero);
                    _hero.SetHasMet();
                    AddHeroToPartyAction.Apply(_hero, MobileParty.MainParty, true);

                    InformationManager.DisplayMessage(new InformationMessage(
                        "[Peasants] Hired for " + Price + " denars.",
                        Colors.Yellow));
                }

                PeasantsBehavior.CleanupUnusedCandidates(_hero);
                PeasantsBehavior.DeleteVMLayer();
            }
            catch (System.Exception ex)
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    "[Peasants] Click EXCEPTION: " + ex.Message + "\n" + ex.StackTrace,
                    Colors.Red));

                try { PeasantsBehavior.DeleteVMLayer(); } catch { }
            }
        }
        public override void RefreshValues()
        {
            base.RefreshValues();
        }
    }
}