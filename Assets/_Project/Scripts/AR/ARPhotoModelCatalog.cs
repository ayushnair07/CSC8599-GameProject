using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ARPhotoModelCatalog", menuName = "AR Quest/AR Photo Model Catalog")]
public sealed class ARPhotoModelCatalog : ScriptableObject
{
    [Serializable]
    public sealed class ModelEntry
    {
        public string displayName = "Model";
        public Sprite thumbnail;
        public GameObject prefab;
        [Min(0.05f)] public float targetHeightMetres = 0.9f;
        [Min(0.01f)] public float initialScale = 1f;
        public Vector3 rotationOffset;
    }

    public int defaultModelIndex;
    public List<ModelEntry> models = new List<ModelEntry>();

    public int Count => models != null ? models.Count : 0;

    public ModelEntry Get(int index)
    {
        return index >= 0 && index < Count ? models[index] : null;
    }
}
