using System;
using System.Collections.Generic;

[Serializable]
public class PlayerProfile
{
    public string userId;
    public string email;
    public string displayName;
    public long createdAt;
    public long lastLoginAt;
    public int questsCompleted;
    public int photosTaken;

    public List<string> completedQuestIds = new List<string>();
    public List<string> trophyIds = new List<string>();

    public Dictionary<string, object> ToDictionary()
    {
        var completed = new Dictionary<string, object>();
        if (completedQuestIds != null)
        {
            for (int i = 0; i < completedQuestIds.Count; i++)
                completed[completedQuestIds[i]] = true;
        }

        var trophies = new Dictionary<string, object>();
        if (trophyIds != null)
        {
            for (int i = 0; i < trophyIds.Count; i++)
                trophies[trophyIds[i]] = true;
        }

        return new Dictionary<string, object>
        {
            { "email", email ?? string.Empty },
            { "displayName", displayName ?? string.Empty },
            { "createdAt", createdAt },
            { "lastLoginAt", lastLoginAt },
            {
                "quests", new Dictionary<string, object>
                {
                    { "completedQuestIds", completed }
                }
            },
            { "trophies", trophies },
            {
                "stats", new Dictionary<string, object>
                {
                    { "photosTaken", photosTaken },
                    { "locationsExplored", questsCompleted }
                }
            }
        };
    }

    public static PlayerProfile FromSnapshot(string userId, IDictionary<string, object> data)
    {
        var profile = new PlayerProfile { userId = userId };
        if (data == null)
            return profile;

        if (data.TryGetValue("email", out object emailObj))
            profile.email = emailObj as string ?? string.Empty;

        if (data.TryGetValue("displayName", out object nameObj))
            profile.displayName = nameObj as string ?? string.Empty;

        profile.createdAt = ReadLong(data, "createdAt");
        profile.lastLoginAt = ReadLong(data, "lastLoginAt");

        if (data.TryGetValue("quests", out object questsObj) && questsObj is IDictionary<string, object> questsMap)
            profile.completedQuestIds = ReadKeyList(questsMap, "completedQuestIds");
        else
            profile.completedQuestIds = ReadKeyList(data, "completedQuestIds");

        if (data.TryGetValue("trophies", out object trophiesObj) && trophiesObj is IDictionary<string, object> trophiesMap)
            profile.trophyIds = ReadKeyListFromMap(trophiesMap);
        else
            profile.trophyIds = ReadKeyList(data, "trophyIds"); // legacy

        if (data.TryGetValue("stats", out object statsObj) && statsObj is IDictionary<string, object> statsMap)
        {
            profile.photosTaken = (int)ReadLong(statsMap, "photosTaken");
            profile.questsCompleted = (int)ReadLong(statsMap, "locationsExplored");
        }
        else
        {
            profile.photosTaken = (int)ReadLong(data, "photosTaken");
            profile.questsCompleted = (int)ReadLong(data, "questsCompleted");
        }

        if (profile.questsCompleted <= 0 && profile.completedQuestIds != null)
            profile.questsCompleted = profile.completedQuestIds.Count;

        return profile;
    }

    public static PlayerProfile CreateNew(string userId, string email, string displayName)
    {
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        return new PlayerProfile
        {
            userId = userId,
            email = email ?? string.Empty,
            displayName = string.IsNullOrWhiteSpace(displayName)
                ? (string.IsNullOrEmpty(email) ? "Explorer" : email.Split('@')[0])
                : displayName.Trim(),
            createdAt = now,
            lastLoginAt = now,
            questsCompleted = 0,
            photosTaken = 0,
            completedQuestIds = new List<string>(),
            trophyIds = new List<string>()
        };
    }

    static long ReadLong(IDictionary<string, object> data, string key)
    {
        if (!data.TryGetValue(key, out object value) || value == null)
            return 0;

        try { return Convert.ToInt64(value); }
        catch { return 0; }
    }

    static List<string> ReadKeyList(IDictionary<string, object> data, string key)
    {
        if (!data.TryGetValue(key, out object value) || value == null)
            return new List<string>();

        if (value is IDictionary<string, object> map)
            return ReadKeyListFromMap(map);

        return new List<string>();
    }

    static List<string> ReadKeyListFromMap(IDictionary<string, object> map)
    {
        var list = new List<string>();
        if (map == null)
            return list;

        foreach (string mapKey in map.Keys)
        {
            if (!string.IsNullOrEmpty(mapKey))
                list.Add(mapKey);
        }

        return list;
    }
}
