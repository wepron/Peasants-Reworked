using MCM.Abstractions.Attributes;
using MCM.Abstractions.Attributes.v2;
using MCM.Abstractions.Base.Global;

namespace Peasants
{
    // Пол кандидатов при найме компаньонов.
    // На брак НЕ влияет — там пол всегда противоположен полу члена клана.
    public enum PeasantGenderFilter
    {
        Both = 0,
        MenOnly = 1,
        WomenOnly = 2
    }

    public class PeasantsSettings : AttributeGlobalSettings<PeasantsSettings>
    {
        public override string Id => "PeasantsSettings";
        public override string DisplayName => "Peasants for 1.4.7";
        public override string FormatType => "json";

        // ===================== Companions =====================
        private int _companionMinAge = 22;

        [SettingPropertyGroup("Companions", GroupOrder = 0)]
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

        [SettingPropertyGroup("Companions", GroupOrder = 0)]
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

        // ===================== Brides =====================
        private int _brideMinAge = 18;

        [SettingPropertyGroup("Brides", GroupOrder = 1)]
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

        [SettingPropertyGroup("Brides", GroupOrder = 1)]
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

        // ===================== Companion Generation =====================
        private PeasantGenderFilter _genderFilter = PeasantGenderFilter.Both;

        [SettingPropertyGroup("Companion Generation", GroupOrder = 2)]
        [SettingPropertyDropdown("Gender Filter", Order = 0,
            RequireRestart = false,
            HintText = "Gender of hireable companions. Does not affect marriage.")]
        public PeasantGenderFilter GenderFilter
        {
            get
            {
                try { return _genderFilter; }
                catch { return PeasantGenderFilter.Both; }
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

        private bool _useVolunteerProportion = true;

        [SettingPropertyGroup("Companion Generation", GroupOrder = 2)]
        [SettingPropertyBool("Use Volunteer Proportion", Order = 1,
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

        [SettingPropertyGroup("Companion Generation", GroupOrder = 2)]
        [SettingPropertyInteger("Volunteer Proportion", 0, 100, Order = 2,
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

        // ===================== Notables =====================
        private bool _considerNotableRelations = true;

        [SettingPropertyGroup("Notables", GroupOrder = 3)]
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

        [SettingPropertyGroup("Notables", GroupOrder = 3)]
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

        // ===================== Lords =====================
        private bool _considerLordRelations = true;

        [SettingPropertyGroup("Lords", GroupOrder = 4)]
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

        [SettingPropertyGroup("Lords", GroupOrder = 4)]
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

        // ===================== Hire Cost =====================
        private int _baseHireCost = 1000;

        [SettingPropertyGroup("Hire Cost", GroupOrder = 5)]
        [SettingPropertyInteger("Base Hire Cost", 100, 10000, Order = 0,
            RequireRestart = false,
            HintText = "Base cost of hiring a companion. Actual cost depends on relations and skills. Default 1000.")]
        public int BaseHireCost
        {
            get
            {
                try
                {
                    if (_baseHireCost < 1) return 1;
                    if (_baseHireCost > 10000) return 10000;
                    return _baseHireCost;
                }
                catch { return 1000; }
            }
            set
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

        [SettingPropertyGroup("Hire Cost", GroupOrder = 5)]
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

        private int _bestSkillsToSum = 6;

        [SettingPropertyGroup("Hire Cost", GroupOrder = 5)]
        [SettingPropertyInteger("Best Skills To Sum", 1, 18, Order = 2,
            RequireRestart = false,
            HintText = "How many of the candidate's best skills are summed for the skill price. Default 6.")]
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
                catch { return 6; }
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