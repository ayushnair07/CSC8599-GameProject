using System;

[Serializable]
public class BadgeDefinition
{
    public string id;
    public string displayName;
    public string description;
    public string requirementText;
    public BadgeUnlockRule rule;
    public int ruleValue;
}

public enum BadgeUnlockRule
{
    CompleteQuestCount,
    TakeFirstPhoto
}
