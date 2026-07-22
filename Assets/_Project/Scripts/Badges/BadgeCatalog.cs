using System.Collections.Generic;

public static class BadgeCatalog
{
    public static IReadOnlyList<BadgeDefinition> All { get; } = new List<BadgeDefinition>
    {
        B("first_steps", "First Steps", "Complete your first location", "Complete 1 quest", BadgeUnlockRule.CompleteQuestCount, 1),
        B("campus_explorer", "Campus Explorer", "Discover university locations", "Complete 5 locations", BadgeUnlockRule.CompleteQuestCount, 5),
        B("city_explorer", "City Explorer", "Explore Newcastle city", "Complete 10 quests", BadgeUnlockRule.CompleteQuestCount, 10),
        B("adventure_seeker", "Adventure Seeker", "Continue exploring Newcastle", "Complete 15 quests", BadgeUnlockRule.CompleteQuestCount, 15),
        B("discovery_master", "Discovery Master", "Become a Newcastle explorer", "Complete 20 quests", BadgeUnlockRule.CompleteQuestCount, 20),
        B("newcastle_explorer", "Newcastle Explorer", "Discover all locations", "Complete all quests", BadgeUnlockRule.CompleteQuestCount, -1),
        B("photo_collector", "Photo Collector", "Take your first Percy photo", "First AR photo", BadgeUnlockRule.TakeFirstPhoto, 1)
    };

    public static int TotalCount => All.Count;

    static BadgeDefinition B(string id, string name, string description, string requirement, BadgeUnlockRule rule, int value)
    {
        return new BadgeDefinition
        {
            id = id,
            displayName = name,
            description = description,
            requirementText = requirement,
            rule = rule,
            ruleValue = value
        };
    }
}
