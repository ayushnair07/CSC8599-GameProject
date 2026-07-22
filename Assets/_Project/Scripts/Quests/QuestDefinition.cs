using System;
using UnityEngine;

[Serializable]
public class QuestDefinition
{
    public Sprite refImage;
    public string id;
    public string displayName;
    public float latitude;
    public float longitude;
    [TextArea(2, 4)] public string shortDescription;
    [TextArea(2, 5)] public string whyVisit;
    public float triggerRadiusMetres = 40f;
}
