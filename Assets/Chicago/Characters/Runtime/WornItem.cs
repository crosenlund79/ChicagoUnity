using System.Collections.Generic;
using UnityEngine;

namespace Chicago.Characters
{
    /// <summary>One solid or model of something worn.</summary>
    public sealed class WornPart
    {
        public string Name;
        public Region Region;
        public Transform Transform;
        public Renderer Renderer;
        public Mesh Mesh;
        public Cloth Cloth;
        /// <summary>The piece of cloth it is, or is pinned on.</summary>
        public Drape Drape;
        /// <summary>Of what bunches up under other clothes (a slip over the hips, its straps): how it is drawn in when something is worn over it.</summary>
        public float Narrow = 1;
        public Vector3 In;
        internal Vector3 At, Size;
        public bool Visible => Renderer != null && Renderer.enabled && Transform.gameObject.activeInHierarchy;
    }

    /// <summary>Something somebody has on: the item, what was changed about it, and what it is made of on this figure.</summary>
    public sealed class WornItem
    {
        public ClothingItem Item { get; internal set; }
        public Slot Slot => Item.slot;
        public int Layer => Item.layer > 0 ? Item.layer : Slots.Layer(Item.slot);
        public int LayerOf(Region part) => Item.layer > 0 ? Item.layer : Slots.Layer(Item.slot, part);
        /// <summary>Worn, but not drawn (ModularCharacter.SetVisible); what is under it shows.</summary>
        public bool Hidden { get; internal set; }
        /// <summary>Some of it can be seen through, so it hides nothing under it.</summary>
        public bool Sheer => Parts.Exists(p => p.Cloth.Sheer);
        public readonly List<ChannelOverride> Overrides = new();
        public readonly List<WornPart> Parts = new();
        public readonly List<Drape> Drapes = new();
        internal readonly Dictionary<FigureJoint, Transform> Groups = new();

        public ChannelOverride Override(string channel) => Overrides.Find(o => o.channel == channel);

        internal void Clear()
        {
            foreach (var g in Groups.Values)
                if (g != null)
                {
                    g.gameObject.SetActive(false);   // Destroy waits for the end of the frame
                    g.SetParent(null, false);
                    Object.Destroy(g.gameObject);
                }
            foreach (var d in Drapes) d.Destroy();
            Groups.Clear();
            Drapes.Clear();
            Parts.Clear();
        }
    }
}
