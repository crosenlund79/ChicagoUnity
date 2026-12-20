using System;
using System.Collections.Generic;
using UnityEngine;

namespace Chicago.Characters
{
    /// <summary>A colour, weave or material chosen for one channel of an item, instead of the item's own.</summary>
    [Serializable]
    public class ChannelOverride
    {
        public string channel = "cloth";
        public bool changeColour = true;
        public Color colour = Color.grey;
        public bool changePattern;
        public string pattern = "";
        public bool changeOpacity, changeSmoothness, changeSheen, changeTexture;
        [Range(0, 1)] public float opacity = 1, smoothness = .15f, sheen;
        public string texture = "";
        [Tooltip("One of Fabrics.All by id; empty: as the item has it")]
        public string fabric = "";
        [Tooltip("Instead of all these: a material of your own")]
        public Material material;

        public ChannelOverride Copy() => (ChannelOverride)MemberwiseClone();
    }

    [Serializable]
    public class OutfitEntry
    {
        public ClothingItem item;
        public List<ChannelOverride> overrides = new();
    }

    /// <summary>A whole outfit: put on together, it replaces everything worn and leaves the person (body, head, hair) alone.</summary>
    [CreateAssetMenu(menuName = "Chicago/Characters/Outfit preset", fileName = "NewOutfit")]
    public class OutfitPreset : ScriptableObject
    {
        public string id, title;
        public BodyTypes fits = BodyTypes.Both;
        public List<OutfitEntry> items = new();
        public string Title => string.IsNullOrEmpty(title) ? name : title;
    }
}
