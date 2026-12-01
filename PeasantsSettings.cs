using MCM.Abstractions.Attributes;
using MCM.Abstractions.Attributes.v2;
using MCM.Abstractions.Base.Global;
using MCM.Common;
using TaleWorlds.Localization;

namespace Peasants
{
    public class PeasantsSettings : AttributeGlobalSettings<PeasantsSettings>
    {
        public override string Id => "PeasantsSettings";
        public override string DisplayName => "Peasants Reworked";
        public override string FormatType => "json";


        // ===================== Brides (Group 0) =====================
        private int _brideMinAge = 18;

        [SettingPropertyGroup("{=PS_GroupBrides}Brides", GroupOrder = 0)]
        [SettingPropertyInteger("{=PS_BrideMinAge}Minimum Bride Age", 18, 100, Order = 0,
            RequireRestart = false,
            HintText = "{=PS_BrideMinAge_Hint}Minimum age for marriage candidates. Default 18.")]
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
                        int old = _brideMinAge;
                        _brideMinAge = v;
                        OnPropertyChanged(nameof(BrideMinAge));
                        PeasantsLogger.LogSettingChange(nameof(BrideMinAge), old, v);
                    }
                }
                catch { }
            }
        }

        private int _brideMaxAge = 22;

        [SettingPropertyGroup("{=PS_GroupBrides}Brides", GroupOrder = 0)]
        [SettingPropertyInteger("{=PS_BrideMaxAge}Maximum Bride Age", 18, 100, Order = 1,
            RequireRestart = false,
            HintText = "{=PS_BrideMaxAge_Hint}Maximum age for marriage candidates. Default 22.")]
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
                        int old = _brideMaxAge;
                        _brideMaxAge = v;
                        OnPropertyChanged(nameof(BrideMaxAge));
                        PeasantsLogger.LogSettingChange(nameof(BrideMaxAge), old, v);
                    }
                }
                catch { }
            }
        }

        // ===================== Gender Filter (Group 1) =====================
        private static string[] GetGenderOptions()
        {
            return new[]
            {
                new TextObject("{=PS_GenderBoth}Both", null).ToString(),
                new TextObject("{=PS_GenderMen}Men Only", null).ToString(),
                new TextObject("{=PS_GenderWomen}Women Only", null).ToString()
            };
        }

        private Dropdown<string> _genderFilter = new Dropdown<string>(GetGenderOptions(), 0);

        [SettingPropertyGroup("{=PS_GroupGender}Gender Filter", GroupOrder = 1)]
        [SettingPropertyDropdown("{=PS_GenderFilter}Gender Filter", Order = 0,
            RequireRestart = false,
            HintText = "{=PS_GenderFilter_Hint}Gender of hireable companions. Does not affect marriage.")]
        public Dropdown<string> GenderFilter
        {
            get
            {
                try { return _genderFilter; }
                catch { return new Dropdown<string>(GetGenderOptions(), 0); }
            }
            set
            {
                try
                {
                    if (_genderFilter != value)
                    {
                        string oldVal = _genderFilter?.SelectedValue;
                        _genderFilter = value;
                        OnPropertyChanged(nameof(GenderFilter));
                        PeasantsLogger.LogSettingChange(nameof(GenderFilter), oldVal, value?.SelectedValue);
                    }
                }
                catch { }
            }
        }

        // ===================== Companions (Group 2) =====================
        private int _companionMinAge = 22;

        [SettingPropertyGroup("{=PS_GroupCompanions}Companions", GroupOrder = 2)]
        [SettingPropertyInteger("{=PS_CompanionMinAge}Minimum Companion Age", 18, 100, Order = 0,
            RequireRestart = false,
            HintText = "{=PS_CompanionMinAge_Hint}Minimum age for hireable peasant companions. Default 22.")]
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
                        int old = _companionMinAge;
                        _companionMinAge = v;
                        OnPropertyChanged(nameof(CompanionMinAge));
                        PeasantsLogger.LogSettingChange(nameof(CompanionMinAge), old, v);
                    }
                }
                catch { }
            }
        }

        private int _companionMaxAge = 60;

        [SettingPropertyGroup("{=PS_GroupCompanions}Companions", GroupOrder = 2)]
        [SettingPropertyInteger("{=PS_CompanionMaxAge}Maximum Companion Age", 18, 100, Order = 1,
            RequireRestart = false,
            HintText = "{=PS_CompanionMaxAge_Hint}Maximum age for hireable peasant companions. Default 60.")]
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
                        int old = _companionMaxAge;
                        _companionMaxAge = v;
                        OnPropertyChanged(nameof(CompanionMaxAge));
                        PeasantsLogger.LogSettingChange(nameof(CompanionMaxAge), old, v);
                    }
                }
                catch { }
            }
        }

        // ===================== Companion Generation (Group 3) =====================
        private bool _useVolunteerProportion = true;

        [SettingPropertyGroup("{=PS_GroupGeneration}Companion Generation", GroupOrder = 3)]
        [SettingPropertyBool("{=PS_UseVolunteerProp}Use Volunteer Proportion", Order = 0,
            RequireRestart = false,
            HintText = "{=PS_UseVolunteerProp_Hint}If enabled, the slider below controls the chance that a candidate is a volunteer instead of a peasant.")]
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
                        bool old = _useVolunteerProportion;
                        _useVolunteerProportion = value;
                        OnPropertyChanged(nameof(UseVolunteerProportion));
                        PeasantsLogger.LogSettingChange(nameof(UseVolunteerProportion), old, value);
                    }
                }
                catch { }
            }
        }

        private int _volunteerProportion = 10;

        [SettingPropertyGroup("{=PS_GroupGeneration}Companion Generation", GroupOrder = 3)]
        [SettingPropertyInteger("{=PS_VolunteerProp}Volunteer Proportion", 0, 100, Order = 1,
            RequireRestart = false,
            HintText = "{=PS_VolunteerProp_Hint}0 = all peasants, 50 = 50/50, 100 = all volunteers. Default 10. Affects both hiring and marriage.")]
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
                catch { return 10; }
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
                        int old = _volunteerProportion;
                        _volunteerProportion = v;
                        OnPropertyChanged(nameof(VolunteerProportion));
                        PeasantsLogger.LogSettingChange(nameof(VolunteerProportion), old, v);
                    }
                }
                catch { }
            }
        }

        // ===================== Notables (Group 4) =====================
        private bool _considerNotableRelations = true;
        [SettingPropertyGroup("{=PS_GroupNotables}Notables", GroupOrder = 4)]
        [SettingPropertyBool("{=PS_ConsiderNotables}Consider Notable Relations", Order = 0,
        RequireRestart = false,
        HintText = "{=PS_ConsiderNotables_Hint}If enabled, only notables whose relation with the player meets the threshold can provide candidates and contribute to the price.")]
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
                        bool old = _considerNotableRelations;
                        _considerNotableRelations = value;
                        OnPropertyChanged(nameof(ConsiderNotableRelations));
                        PeasantsLogger.LogSettingChange(nameof(ConsiderNotableRelations), old, value);
                    }
                }
                catch { }
            }
        }
        private int _notableRelationThreshold = 25;
        [SettingPropertyGroup("{=PS_GroupNotables}Notables", GroupOrder = 4)]
        [SettingPropertyInteger("{=PS_NotableThreshold}Notable Relation Threshold", 0, 100, Order = 1,
        RequireRestart = false,
        HintText = "{=PS_NotableThreshold_Hint}Minimum relation with a notable required to hire. Default 25.")]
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
                        int old = _notableRelationThreshold;
                        _notableRelationThreshold = v;
                        OnPropertyChanged(nameof(NotableRelationThreshold));
                        PeasantsLogger.LogSettingChange(nameof(NotableRelationThreshold), old, v);
                    }
                }
                catch { }
            }
        }
        // ===================== Lords (Group 5) =====================
        private bool _considerLordRelations = true;
        [SettingPropertyGroup("{=PS_GroupLords}Lords", GroupOrder = 5)]
        [SettingPropertyBool("{=PS_ConsiderLords}Consider Lord Relations", Order = 0,
        RequireRestart = false,
        HintText = "{=PS_ConsiderLords_Hint}If enabled, the village owner's relation with the player must meet the threshold, and the lord contributes to the price.")]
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
                        bool old = _considerLordRelations;
                        _considerLordRelations = value;
                        OnPropertyChanged(nameof(ConsiderLordRelations));
                        PeasantsLogger.LogSettingChange(nameof(ConsiderLordRelations), old, value);
                    }
                }
                catch { }
            }
        }
        private int _lordRelationThreshold = 25;
        [SettingPropertyGroup("{=PS_GroupLords}Lords", GroupOrder = 5)]
        [SettingPropertyInteger("{=PS_LordThreshold}Lord Relation Threshold", 0, 100, Order = 1,
        RequireRestart = false,
        HintText = "{=PS_LordThreshold_Hint}Minimum relation with the village lord required to hire. Default 25.")]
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
                        int old = _lordRelationThreshold;
                        _lordRelationThreshold = v;
                        OnPropertyChanged(nameof(LordRelationThreshold));
                        PeasantsLogger.LogSettingChange(nameof(LordRelationThreshold), old, v);
                    }
                }
                catch { }
            }
        }
        // ===================== Hire Cost (Group 6) =====================
        private int _baseHireCost = 1000;
        [SettingPropertyGroup("{=PS_GroupHireCost}Hire Cost", GroupOrder = 6)]
        [SettingPropertyInteger("{=PS_BaseHireCost}Base Hire Cost", 10, 10000, Order = 0,
        RequireRestart = false,
        HintText = "{=PS_BaseHireCost_Hint}Base cost of hiring a companion. Actual cost depends on relations and skills. Default 1000.")]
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
                        int old = _baseHireCost;
                        _baseHireCost = v;
                        OnPropertyChanged(nameof(BaseHireCost));
                        PeasantsLogger.LogSettingChange(nameof(BaseHireCost), old, v);
                    }
                }
                catch { }
            }
        }
        private bool _priceForSkills = true;
        [SettingPropertyGroup("{=PS_GroupHireCost}Hire Cost", GroupOrder = 6)]
        [SettingPropertyBool("{=PS_PriceForSkills}Price for Skills", Order = 1,
        RequireRestart = false,
        HintText = "{=PS_PriceForSkills_Hint}If enabled, the sum of the candidate's best skills is added to the hire price and given to the candidate as personal funds.")]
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
                        bool old = _priceForSkills;
                        _priceForSkills = value;
                        OnPropertyChanged(nameof(PriceForSkills));
                        PeasantsLogger.LogSettingChange(nameof(PriceForSkills), old, value);
                    }
                }
                catch { }
            }
        }
        private int _skillMultiplier = 2;
        [SettingPropertyGroup("{=PS_GroupHireCost}Hire Cost", GroupOrder = 6)]
        [SettingPropertyInteger("{=PS_SkillMultiplier}Skill Price Multiplier", 1, 100, Order = 2,
        RequireRestart = false,
        HintText = "{=PS_SkillMultiplier_Hint}Multiplier for skill-based price calculation. Default 2.")]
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
                        int old = _skillMultiplier;
                        _skillMultiplier = v;
                        OnPropertyChanged(nameof(SkillMultiplier));
                        PeasantsLogger.LogSettingChange(nameof(SkillMultiplier), old, v);
                    }
                }
                catch { }
            }
        }
        private int _bestSkillsToSum = 8;
        [SettingPropertyGroup("{=PS_GroupHireCost}Hire Cost", GroupOrder = 6)]
        [SettingPropertyInteger("{=PS_BestSkillsToSum}Best Skills To Sum", 1, 18, Order = 3,
        RequireRestart = false,
        HintText = "{=PS_BestSkillsToSum_Hint}How many of the candidate's best skills are summed for the skill price. Default 8.")]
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
                        int old = _bestSkillsToSum;
                        _bestSkillsToSum = v;
                        OnPropertyChanged(nameof(BestSkillsToSum));
                        PeasantsLogger.LogSettingChange(nameof(BestSkillsToSum), old, v);
                    }
                }
                catch { }
            }
        }
        // ===================== Marriage Penalties (Group 7) =====================
        private bool _enableInfluencePenalty = true;

        [SettingPropertyGroup("{=PS_GroupPenalties}Marriage Penalties", GroupOrder = 7)]
        [SettingPropertyBool("{=PS_EnableInfPenalty}Enable Influence Penalty", Order = 0,
            RequireRestart = false,
            HintText = "{=PS_EnableInfPenalty_Hint}If enabled, marrying a peasant deducts clan influence (can go negative). Applies even if you own the settlement. Default On.")]
        public bool EnableInfluencePenalty
        {
            get
            {
                try { return _enableInfluencePenalty; }
                catch { return true; }
            }
            set
            {
                try
                {
                    if (_enableInfluencePenalty != value)
                    {
                        bool old = _enableInfluencePenalty;
                        _enableInfluencePenalty = value;
                        OnPropertyChanged(nameof(EnableInfluencePenalty));
                        PeasantsLogger.LogSettingChange(nameof(EnableInfluencePenalty), old, value);
                    }
                }
                catch { }
            }
        }

        private int _influencePenalty = 100;

        [SettingPropertyGroup("{=PS_GroupPenalties}Marriage Penalties", GroupOrder = 7)]
        [SettingPropertyInteger("{=PS_InfPenalty}Influence Penalty (Tier 0 Base)", 1, 10000, Order = 1,
            RequireRestart = false,
            HintText = "{=PS_InfPenalty_Hint}Base clan influence deducted at Tier 0 when arranging a marriage with a peasant. Default 100.")]
        public int InfluencePenalty
        {
            get
            {
                try
                {
                    if (_influencePenalty < 1) return 1;
                    if (_influencePenalty > 10000) return 10000;
                    return _influencePenalty;
                }
                catch { return 100; }
            }
            set
            {
                try
                {
                    int v = value;
                    if (v < 1) v = 1;
                    if (v > 10000) v = 10000;
                    if (_influencePenalty != v)
                    {
                        int old = _influencePenalty;
                        _influencePenalty = v;
                        OnPropertyChanged(nameof(InfluencePenalty));
                        PeasantsLogger.LogSettingChange(nameof(InfluencePenalty), old, v);
                    }
                }
                catch { }
            }
        }

        private bool _enableRenownPenalty = false;

        [SettingPropertyGroup("{=PS_GroupPenalties}Marriage Penalties", GroupOrder = 7)]
        [SettingPropertyBool("{=PS_EnableRenownPenalty}Enable Renown Penalty", Order = 2,
            RequireRestart = false,
            HintText = "{=PS_EnableRenownPenalty_Hint}If enabled, marrying a peasant deducts clan renown (will not drop below 1 and does not lower your clan tier). Applies even if you own the settlement. Default Off.")]
        public bool EnableRenownPenalty
        {
            get
            {
                try { return _enableRenownPenalty; }
                catch { return false; }
            }
            set
            {
                try
                {
                    if (_enableRenownPenalty != value)
                    {
                        bool old = _enableRenownPenalty;
                        _enableRenownPenalty = value;
                        OnPropertyChanged(nameof(EnableRenownPenalty));
                        PeasantsLogger.LogSettingChange(nameof(EnableRenownPenalty), old, value);
                    }
                }
                catch { }
            }
        }

        private int _renownPenalty = 100;

        [SettingPropertyGroup("{=PS_GroupPenalties}Marriage Penalties", GroupOrder = 7)]
        [SettingPropertyInteger("{=PS_RenownPenalty}Renown Penalty (Tier 0 Base)", 1, 10000, Order = 3,
            RequireRestart = false,
            HintText = "{=PS_RenownPenalty_Hint}Base clan renown deducted at Tier 0 when arranging a marriage with a peasant (minimum remaining renown is 1; does not lower clan tier). Default 100.")]
        public int RenownPenalty
        {
            get
            {
                try
                {
                    if (_renownPenalty < 1) return 1;
                    if (_renownPenalty > 10000) return 10000;
                    return _renownPenalty;
                }
                catch { return 100; }
            }
            set
            {
                try
                {
                    int v = value;
                    if (v < 1) v = 1;
                    if (v > 10000) v = 10000;
                    if (_renownPenalty != v)
                    {
                        int old = _renownPenalty;
                        _renownPenalty = v;
                        OnPropertyChanged(nameof(RenownPenalty));
                        PeasantsLogger.LogSettingChange(nameof(RenownPenalty), old, v);
                    }
                }
                catch { }
            }
        }

        private bool _scalePenaltyByClanTier = true;

        [SettingPropertyGroup("{=PS_GroupPenalties}Marriage Penalties", GroupOrder = 7)]
        [SettingPropertyBool("{=PS_ScalePenaltyByTier}Scale Penalty by Clan Tier", Order = 4,
            RequireRestart = false,
            HintText = "{=PS_ScalePenaltyByTier_Hint}If enabled, penalties above are base values for Clan Tier 0 and double with each tier (Tier 1 = x2, Tier 2 = x4, Tier 3 = x8, Tier 4 = x16, Tier 5 = x32, Tier 6 = x64). Default On.")]
        public bool ScalePenaltyByClanTier
        {
            get
            {
                try { return _scalePenaltyByClanTier; }
                catch { return true; }
            }
            set
            {
                try
                {
                    if (_scalePenaltyByClanTier != value)
                    {
                        bool old = _scalePenaltyByClanTier;
                        _scalePenaltyByClanTier = value;
                        OnPropertyChanged(nameof(ScalePenaltyByClanTier));
                        PeasantsLogger.LogSettingChange(nameof(ScalePenaltyByClanTier), old, value);
                    }
                }
                catch { }
            }
        }

        // ===================== Logging & Chat (Group 8) =====================
        private bool _enableLogging = false;
        [SettingPropertyGroup("{=PS_GroupLogging}Logging & Chat", GroupOrder = 8)]
        [SettingPropertyBool("{=PS_EnableLogging}Enable File Logging", Order = 0,
        RequireRestart = false,
        HintText = "{=PS_EnableLogging_Hint}Writes detailed mod logs to Documents->Mount and Blade II Bannerlord->Configs->Peasants->Logs. Logs older than 5 days are deleted automatically. Default Off.")]
        public bool EnableLogging
        {
            get
            {
                try { return _enableLogging; }
                catch { return false; }
            }
            set
            {
                try
                {
                    if (_enableLogging != value)
                    {
                        if (!value)
                        {
                            PeasantsLogger.Info("File logging disabled by user.");
                        }
                        _enableLogging = value;
                        OnPropertyChanged(nameof(EnableLogging));
                        if (value)
                        {
                            PeasantsLogger.Info("File logging enabled by user.");
                        }
                    }
                }
                catch { }
            }
        }
        private bool _showChatMessages = false;
        [SettingPropertyGroup("{=PS_GroupLogging}Logging & Chat", GroupOrder = 8)]
        [SettingPropertyBool("{=PS_ShowChatMessages}Show Chat Messages", Order = 1,
        RequireRestart = false,
        HintText = "{=PS_ShowChatMessages_Hint}Displays mod notifications and error messages in the in-game chat. Default Off.")]
        public bool ShowChatMessages
        {
            get
            {
                try { return _showChatMessages; }
                catch { return false; }
            }
            set
            {
                try
                {
                    if (_showChatMessages != value)
                    {
                        bool old = _showChatMessages;
                        _showChatMessages = value;
                        OnPropertyChanged(nameof(ShowChatMessages));
                        PeasantsLogger.LogSettingChange(nameof(ShowChatMessages), old, value);
                    }
                }
                catch { }
            }
        }
    }
}