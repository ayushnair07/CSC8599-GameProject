using System.Collections.Generic;
using UnityEngine;

public class QuestDatabase : ScriptableObject
{
    public List<QuestDefinition> quests = new List<QuestDefinition>();

    public int Count => quests != null ? quests.Count : 0;

    public QuestDefinition GetById(string id)
    {
        if (quests == null || string.IsNullOrEmpty(id))
            return null;

        for (int i = 0; i < quests.Count; i++)
        {
            if (quests[i] != null && quests[i].id == id)
                return quests[i];
        }

        return null;
    }
}
