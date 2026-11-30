using MCM.Abstractions.Attributes;
using MCM.Abstractions.Attributes.v2;
using MCM.Abstractions.Base.Global;
using MCM.Common;

namespace Peasants
{
    public class PeasantsSettings : AttributeGlobalSettings<PeasantsSettings>
    {
        public override string Id => "PeasantsSettings";
        public override string DisplayName => "Peasants for 1.4.7";
        public override string FormatType => "json";

        // ===================== Brides (Group 0) =====================
        private int _brideMinAge = 18;

        [SettingPropertyGroup("Brides", GroupOrder = 0)]
        [SettingPropertyInteger("Minimum Bride Age", 18, 100, Order = 0,
            RequireRestart = false,
            HintText = "Minimum age for marriage candidates. Default 18.")]
        public int BrideMinAge
        {
            get
            {
                try
                {
                    if (_brideMinAge < 18) return 18;
                    if (_brideMinAge > 100) return 100;
                    return _brideMinAge;
                }
                catch { return 18; }
            }
            set
            {
                try
                {
                    int v = value;
                    if (v < 18) v = 18;
                    if (v > 100) v = 100;
                    if (_brideMinAge != v)
                    {
                        _brideMinAge = v;
                        OnPropertyChanged(nameof(BrideMinAge));
                    }
                }
                catch { }
            }
        }

        private int _brideMaxAge = 22;

        [SettingPropertyGroup("Brides", GroupOrder = 0)]
        [SettingPropertyInteger("Maximum Bride Age", 18, 100, Order = 1,
            RequireRestart = false,
            HintText = "Maximum age for marriage candidates. Default 22.")]
        public int BrideMaxAge
        {
            get
            {
                try
                {
                    if (_brideMaxAge < 18) return 18;
                    if (_brideMaxAge > 100) return 100;
                    return _brideMaxAge;
                }
                catch { return 22; }
            }
            set
            {
                try
                {
                    int v = value;
                    if (v < 18) v = 18;
                    if (v > 100) v = 100;
                    if (_brideMaxAge != v)
                    {
                        _brideMaxAge = v;
                        OnPropertyChanged(nameof(BrideMaxAge));
                    }
                }
                catch { }
            }
        }

        // ===================== Gender Filter (Group 1) =====================
        private Dropdown<string> _genderFilter = new Dropdown<string>(new[] { "Both", "Men Only", "Women Only" }, 0);

        [SettingPropertyGroup("Gender Filter", GroupOrder = 1)]
        [SettingPropertyDropdown("Gender Filter", Order = 0,
            RequireRestart = false,
            HintText = "Gender of hireable companions. Does not affect marriage.")]
        public Dropdown<string> GenderFilter
        {
            get
            {
                try { return _genderFilter; }
                catch { return new Dropdown<string>(new[] { "Both", "Men Only", "Women Only" }, 0); }
            }
            set
            {
                try
                {
                    if (_genderFilter != value)
                    {
                        _genderFilter = value;
                        OnPropertyChanged(nameof(GenderFilter));
                    }
                }
                catch { }
            }
        }

        // ===================== Companions (Group 2) =====================
        private int _companionMinAge = 22;

        [SettingPropertyGroup("Companions", GroupOrder = 2)]
        [SettingPropertyInteger("Minimum Companion Age", 18, 100, Order = 0,
            RequireRestart = false,
            HintText = "Minimum age for hireable peasant companions. Default 22.")]
        public int CompanionMinAge
        {
            get
            {
                try
                {
                    if (_companionMinAge < 18) return 18;
                    if (_companionMinAge > 100) return 100;
                    return _companionMinAge;
                }
                catch { return 22; }
            }
            set
            {
                try
                {
                    int v = value;
                    if (v < 18) v = 18;
                    if (v > 100) v = 100;
                    if (_companionMinAge != v)
                    {
                        _companionMinAge = v;
                        OnPropertyChanged(nameof(CompanionMinAge));
                    }
                }
                catch { }
            }
        }

        private int _companionMaxAge = 60;

        [SettingPropertyGroup("Companions", GroupOrder = 2)]
        [SettingPropertyInteger("Maximum Companion Age", 18, 100, Order = 1,
            RequireRestart = false,
            HintText = "Maximum age for hireable peasant companions. Default 60.")]
        public int CompanionMaxAge
        {
            get
            {
                try
                {
                    if (_companionMaxAge < 18) return 18;
                    if (_companionMaxAge > 100) return 100;
                    return _companionMaxAge;
                }
                catch { return 60; }
            }
            set
            {
                try
                {
                    int v = value;
                    if (v < 18) v = 18;
                    if (v > 100) v = 100;
                    if (_companionMaxAge != v)
                    {
                        _companionMaxAge = v;
                        OnPropertyChanged(nameof(CompanionMaxAge));
                    }
                }
                catch { }
            }
        }

        // ===================== Companion Generation (Group 3) =====================
        private bool _useVolunteerProportion = true;

        [SettingPropertyGroup("Companion Generation", GroupOrder = 3)]
        [SettingPropertyBool("Use Volunteer Proportion", Order = 0,
            RequireRestart = false,
            HintText = "If enabled, the slider below controls the chance that a candidate is a volunteer instead of a peasant.")]
        public bool UseVolunteerProportion
        {
            get
            {
                try { return _useVolunteerProportion; }
                catch { return true; }
            }
            set
            {
                try
                {
                    if (_useVolunteerProportion != value)
                    {
                        _useVolunteerProportion = value;
                        OnPropertyChanged(nameof(UseVolunteerProportion));
                    }
                }
                catch { }
            }
        }

        private int _volunteerProportion = 75;

        [SettingPropertyGroup("Companion Generation", GroupOrder = 3)]
        [SettingPropertyInteger("Volunteer Proportion", 0, 100, Order = 1,
            RequireRestart = false,
            HintText = "0 = all peasants, 50 = 50/50, 100 = all volunteers. Default 75. Affects both hiring and marriage.")]
        public int VolunteerProportion
        {
            get
            {
                try
                {
                    if (_volunteerProportion < 0) return 0;
                    if (_volunteerProportion > 100) return 100;
                    return _volunteerProportion;
                }
                catch { return 75; }
            }
            set
            {
                try
                {
                    int v = value;
                    if (v < 0) v = 0;
                    if (v > 100) v = 100;
                    if (_volunteerProportion != v)
                    {
                        _volunteerProportion = v;
                        OnPropertyChanged(nameof(VolunteerProportion));
                    }
                }
                catch { }
            }
        }

        // ===================== Notables (Group 4) =====================
        private bool _considerNotableRelations = true;

        [SettingPropertyGroup("Notables", GroupOrder = 4)]
        [SettingPropertyBool("Consider Notable Relations", Order = 0,
            RequireRestart = false,
            HintText = "If enabled, only notables whose relation with the player meets the threshold can provide candidates and contribute to the price.")]
        public bool ConsiderNotableRelations
        {
            get
            {
                try { return _considerNotableRelations; }
                catch { return true; }
            }
            set
            {
                try
                {
                    if (_considerNotableRelations != value)
                    {
                        _considerNotableRelations = value;
                        OnPropertyChanged(nameof(ConsiderNotableRelations));
                    }
                }
                catch { }
            }
        }

        private int _notableRelationThreshold = 25;

        [SettingPropertyGroup("Notables", GroupOrder = 4)]
        [SettingPropertyInteger("Notable Relation Threshold", 0, 100, Order = 1,
            RequireRestart = false,
            HintText = "Minimum relation with a notable required to hire. Default 25.")]
        public int NotableRelationThreshold
        {
            get
            {
                try
                {
                    if (_notableRelationThreshold < 0) return 0;
                    if (_notableRelationThreshold > 100) return 100;
                    return _notableRelationThreshold;
                }
                catch { return 25; }
            }
            set
            {
                try
                {
                    int v = value;
                    if (v < 0) v = 0;
                    if (v > 100) v = 100;
                    if (_notableRelationThreshold != v)
                    {
                        _notableRelationThreshold = v;
                        OnPropertyChanged(nameof(NotableRelationThreshold));
                    }
                }
                catch { }
            }
        }

        // ===================== Lords (Group 5) =====================
        private bool _considerLordRelations = true;

        [SettingPropertyGroup("Lords", GroupOrder = 5)]
        [SettingPropertyBool("Consider Lord Relations", Order = 0,
            RequireRestart = false,
            HintText = "If enabled, the village owner's relation with the player must meet the threshold, and the lord contributes to the price.")]
        public bool ConsiderLordRelations
        {
            get
            {
                try { return _considerLordRelations; }
                catch { return true; }
            }
            set
            {
                try
                {
                    if (_considerLordRelations != value)
                    {
                        _considerLordRelations = value;
                        OnPropertyChanged(nameof(ConsiderLordRelations));
                    }
                }
                catch { }
            }
        }

        private int _lordRelationThreshold = 25;

        [SettingPropertyGroup("Lords", GroupOrder = 5)]
        [SettingPropertyInteger("Lord Relation Threshold", 0, 100, Order = 1,
            RequireRestart = false,
            HintText = "Minimum relation with the village lord required to hire. Default 25.")]
        public int LordRelationThreshold
        {
            get
            {
                try
                {
                    if (_lordRelationThreshold < 0) return 0;
                    if (_lordRelationThreshold > 100) return 100;
                    return _lordRelationThreshold;
                }
                catch { return 25; }
            }
            set
            {
                try
                {
                    int v = value;
                    if (v < 0) v = 0;
                    if (v > 100) v = 100;
                    if (_lordRelationThreshold != v)
                    {
                        _lordRelationThreshold = v;
                        OnPropertyChanged(nameof(LordRelationThreshold));
                    }
                }
                catch { }
            }
        }

        //=////=// //=////=////=////=////=// (Group 6) Hire Cost Стоимость найма
        // Базовая цена
        private int _baseHireCost = 10; 
        // 6 группа
        [SettingPropertyGroup("Hire Cost", GroupOrder = 6)]
        // Базовая цена, от 10 до 10000. группа 6.0
        [SettingPropertyInteger("Base Hire Cost", 10, 10000, Order = 0,
            // не требует перезапуска
            RequireRestart = false,
            // Подсказка 
            HintText = "Base cost of hiring a companion. Actual cost depends on relations and skills. Default 10.")]
        
        public int BaseHireCost
        {
            get // Получить. Выполняется при чтении значения свойства
            {
                try
                {
                    if (_baseHireCost < 1) return 1;
                    if (_baseHireCost > 10000) return 10000;
                    return _baseHireCost;
                }
                catch { return 10; }
            }
            set // Принимает новое значение (value) и сохраняет его в поле _baseHireCost.
            {
                try
                {
                    int v = value;
                    if (v < 1) v = 1;
                    if (v > 10000) v = 10000;
                    if (_baseHireCost != v)
                    {
                        _baseHireCost = v;
                        OnPropertyChanged(nameof(BaseHireCost));
                    }
                }
                catch { }
            }
        }

        private bool _priceForSkills = false;

        [SettingPropertyGroup("Hire Cost", GroupOrder = 6)]
        [SettingPropertyBool("Price for Skills", Order = 1,
            RequireRestart = false,
            HintText = "If enabled, the sum of the candidate's best skills is added to the hire price.")]
        public bool PriceForSkills
        {
            get
            {
                try { return _priceForSkills; }
                catch { return false; }
            }
            set
            {
                try
                {
                    if (_priceForSkills != value)
                    {
                        _priceForSkills = value;
                        OnPropertyChanged(nameof(PriceForSkills));
                    }
                }
                catch { }
            }
        }

        private int _skillMultiplier = 2;

        [SettingPropertyGroup("Hire Cost", GroupOrder = 6)]
        [SettingPropertyInteger("Skill Price Multiplier", 1, 100, Order = 2,
            RequireRestart = false,
            HintText = "Multiplier for skill-based price calculation. Default 2.")]
        public int SkillMultiplier
        {
            get
            {
                try
                {
                    if (_skillMultiplier < 1) return 1;
                    if (_skillMultiplier > 100) return 100;
                    return _skillMultiplier;
                }
                catch { return 10; }
            }
            set
            {
                try
                {
                    int v = value;
                    if (v < 1) v = 1;
                    if (v > 100) v = 100;
                    if (_skillMultiplier != v)
                    {
                        _skillMultiplier = v;
                        OnPropertyChanged(nameof(SkillMultiplier));
                    }
                }
                catch { }
            }
        }

        private int _bestSkillsToSum = 8;

        [SettingPropertyGroup("Hire Cost", GroupOrder = 6)]
        [SettingPropertyInteger("Best Skills To Sum", 1, 18, Order = 3,
            RequireRestart = false,
            HintText = "How many of the candidate's best skills are summed for the skill price. Default 8.")]
        public int BestSkillsToSum
        {
            get
            {
                try
                {
                    if (_bestSkillsToSum < 1) return 1;
                    if (_bestSkillsToSum > 18) return 18;
                    return _bestSkillsToSum;
                }
                catch { return 8; }
            }
            set
            {
                try
                {
                    int v = value;
                    if (v < 1) v = 1;
                    if (v > 18) v = 18;
                    if (_bestSkillsToSum != v)
                    {
                        _bestSkillsToSum = v;
                        OnPropertyChanged(nameof(BestSkillsToSum));
                    }
                }
                catch { }
            }
        }
    }
}
