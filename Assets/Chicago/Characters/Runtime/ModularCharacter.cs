using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Chicago.Characters
{
    /// <summary>What somebody looks like, as plain data: goes to JSON and back (JsonUtility), for a save or a message.</summary>
    [Serializable]
    public class Appearance
    {
        [Serializable]
        public class Worn
        {
            public string item;
            public List<Change> changes = new();
        }

        [Serializable]
        public class Change
        {
            public string channel, colour, pattern;   // colour "" or pattern "-": as the item has it
        }

        public string character;
        public List<Worn> worn = new();
    }

    /// <summary>
    /// A figure on joints whose clothes, hair and accessories are separate things, put on and taken off while the game runs.
    /// Give it a catalogue and a character (in the Inspector, or with Setup), then Equip, Unequip, SetColour, Apply ...
    /// Every figure has its own appearance; the assets are never changed.
    /// </summary>
    [DisallowMultipleComponent]
    public class ModularCharacter : MonoBehaviour
    {
        [SerializeField] WardrobeCatalog catalog;
        [SerializeField] CharacterDefinition definition;
        [SerializeField, Tooltip("Worn at the start. Empty: the character's own default outfit.")] OutfitPreset startOutfit;
        [SerializeField, Tooltip("Follow: coats and skirts go round the legs. As Baked: stiff, as in the shipped sheets.")] DrapeMode drapes = DrapeMode.Follow;

        public WardrobeCatalog Catalog => catalog;
        public CharacterDefinition Definition => definition;
        public Measures Measures { get; private set; }
        /// <summary>The outfit last put on as a whole; null once nothing of one is on.</summary>
        public OutfitPreset Outfit { get; private set; }
        /// <summary>Something was put on, taken off or recoloured.</summary>
        public event Action Changed;

        readonly List<WornItem> worn = new();
        readonly Transform[] joints = new Transform[16];
        readonly List<Cloth> cloths = new();
        readonly List<Drape> drapeList = new();
        readonly FigurePose pose = new();
        readonly WornItem held = new();
        Dictionary<Held, Transform> heldThings;
        int batch;
        bool stale;

        public IReadOnlyList<WornItem> WornItems => worn;
        public IReadOnlyList<Cloth> Cloths => cloths;
        public FigurePose Pose => pose;

        public DrapeMode Drapes
        {
            get => drapes;
            set { if (drapes == value) return; drapes = value; Touched(); }   // what is hidden depends on it too
        }

        /// <summary>The joint to hang something on.</summary>
        public Transform Socket(FigureJoint j) => joints[(int)j];

        void Start()
        {
            if (Measures == null && catalog != null && definition != null) Setup(catalog, definition, startOutfit);
        }

        /// <summary>Makes the figure anew as this character, in this outfit (or the character's own).</summary>
        public void Setup(WardrobeCatalog wardrobe, CharacterDefinition who, OutfitPreset outfit = null)
        {
            if (wardrobe == null || who == null) throw new ArgumentNullException(wardrobe == null ? nameof(wardrobe) : nameof(who));
            Strip();
            catalog = wardrobe;
            definition = who;
            startOutfit = outfit;
            Measures = new Measures(who.body == BodyTypes.Woman, who.girth);
            Joints();
            heldThings = Tailor.MakeHeld(this, held);
            Batch(() =>
            {
                Identity();
                Apply(outfit != null ? outfit : who.defaultOutfit);
            });
            Poses.Step(pose, PoseBody, 0, 0);
            SetPose(pose);
        }

        void Strip()
        {
            foreach (var w in worn) w.Clear();
            worn.Clear();
            held.Clear();
            heldThings = null;
            if (joints[0] != null)
            {
                joints[0].gameObject.SetActive(false);
                Destroy(joints[0].gameObject);
            }
            foreach (var c in cloths)
                if (!c.Foreign && c.Material != null) Destroy(c.Material);
            cloths.Clear();
            Outfit = null;
            Measures = null;
        }

        void OnDestroy() => Strip();

        void Joints()
        {
            Transform Make(FigureJoint j, Transform parent, Vector3 at)
            {
                var t = new GameObject(j.ToString()) { layer = gameObject.layer }.transform;
                t.SetParent(parent, false);
                t.localPosition = at;
                return joints[(int)j] = t;
            }
            var m = Measures;
            var root = Make(FigureJoint.Root, transform, Vector3.zero);
            root.localScale = Vector3.one * definition.height;
            var hips = Make(FigureJoint.Hips, root, new Vector3(0, m.HipY, 0));
            var chest = Make(FigureJoint.Chest, hips, Vector3.zero);
            Make(FigureJoint.Head, chest, new Vector3(0, m.ShoulderY - m.HipY + .17f, 0));
            foreach (int side in new[] { -1, 1 })
            {
                int arm = (int)(side < 0 ? FigureJoint.LeftUpperArm : FigureJoint.RightUpperArm), leg = (int)(side < 0 ? FigureJoint.LeftThigh : FigureJoint.RightThigh);
                var a = Make((FigureJoint)arm, chest, new Vector3((m.ShoulderWidth * .5f - .02f) * side, m.ShoulderY - m.HipY - .04f, 0));
                var b = Make((FigureJoint)(arm + 1), a, new Vector3(0, -Measures.UpperArm, 0));
                Make((FigureJoint)(arm + 2), b, new Vector3(0, -Measures.Forearm, 0));
                a = Make((FigureJoint)leg, hips, new Vector3(m.HipX * side, 0, 0));
                b = Make((FigureJoint)(leg + 1), a, new Vector3(0, -m.UpperLeg, 0));
                Make((FigureJoint)(leg + 2), b, new Vector3(0, -m.LowerLeg, 0));
            }
        }

        void Identity()
        {
            foreach (var item in new[] { definition.baseBody, definition.head, definition.hair, definition.facialHair })
                if (item != null) Equip(item);
        }

        // ------------------------------------------------------------------ putting on and taking off

        /// <summary>What is worn in this slot, or null (the first one, of Accessories).</summary>
        public WornItem Worn(Slot slot) => worn.Find(w => w.Slot == slot);
        public WornItem Worn(string itemId) => worn.Find(w => w.Item.id == itemId);
        public bool Wears(string itemId) => Worn(itemId) != null;

        /// <summary>Puts on an item of the catalogue by its id.</summary>
        public bool Equip(string itemId)
        {
            var item = catalog.Item(itemId);
            if (item == null) Debug.LogWarning($"[Characters] nothing in the wardrobe is called \"{itemId}\"", this);
            return item != null && Equip(item);
        }

        /// <summary>Puts something on, in place of what was in its slot; what cannot be worn with it comes off. False: it does not fit this body.</summary>
        public bool Equip(ClothingItem item, IEnumerable<ChannelOverride> overrides = null)
        {
            if (item == null || Measures == null || !item.Fits(definition.body)) return false;
            if (!Slots.TakesMany(item.slot)) Remove(w => w.Slot == item.slot);
            else Remove(w => w.Item == item);
            Remove(w => !Slots.IsRequired(w.Slot) && w.Slot != item.slot && (item.displaces.Contains(w.Slot) || w.Item.displaces.Contains(item.slot)));
            var it = new WornItem { Item = item };
            if (overrides != null)
                foreach (var o in overrides)
                    it.Overrides.Add(new ChannelOverride { channel = o.channel, changeColour = o.changeColour, colour = o.colour, changePattern = o.changePattern, pattern = o.pattern, material = o.material });
            worn.Add(it);
            worn.Sort((a, b) => a.Slot.CompareTo(b.Slot));
            new Tailor(this, it).Make();
            Touched();
            return true;
        }

        /// <summary>Takes off what is in this slot (all the accessories). False: nothing there, or a slot that is never empty.</summary>
        public bool Unequip(Slot slot) => !Slots.IsRequired(slot) && TakeOff(w => w.Slot == slot);
        public bool Unequip(string itemId) => TakeOff(w => w.Item.id == itemId && !Slots.IsRequired(w.Slot));

        bool TakeOff(Predicate<WornItem> which)
        {
            if (!Remove(which)) return false;
            Touched();
            return true;
        }

        bool Remove(Predicate<WornItem> which)
        {
            foreach (var w in worn)
                if (which(w)) w.Clear();
            return worn.RemoveAll(which) > 0;
        }

        // ------------------------------------------------------------------ colours and materials

        public bool SetColour(Slot slot, string channel, Color colour) => Change(Worn(slot), channel, o => { o.changeColour = true; o.colour = colour; });
        public bool SetColour(string itemId, string channel, Color colour) => Change(Worn(itemId), channel, o => { o.changeColour = true; o.colour = colour; });
        /// <summary>One of Weave.Names.</summary>
        public bool SetPattern(string itemId, string channel, string pattern) => Change(Worn(itemId), channel, o => { o.changePattern = true; o.pattern = pattern; });
        /// <summary>A material of your own on this channel; null: back to colour and weave.</summary>
        public bool SetMaterial(string itemId, string channel, Material material) => Change(Worn(itemId), channel, o => o.material = material);

        /// <summary>The item's own colours again.</summary>
        public bool ClearChanges(string itemId)
        {
            var w = Worn(itemId);
            if (w == null) return false;
            w.Overrides.Clear();
            Remake(w);
            return true;
        }

        bool Change(WornItem w, string channel, Action<ChannelOverride> how)
        {
            if (w == null || channel != "skin" && channel != "hair" && w.Item.Channel(channel) == null) return false;
            var o = w.Override(channel);
            if (o == null) w.Overrides.Add(o = new ChannelOverride { channel = channel, changeColour = false });
            how(o);
            Remake(w);
            return true;
        }

        void Remake(WornItem w)
        {
            w.Clear();
            new Tailor(this, w).Make();
            Touched();
        }

        // ------------------------------------------------------------------ whole outfits

        /// <summary>Takes everything off but the person and what is next to the skin, and puts this outfit on.</summary>
        public bool Apply(OutfitPreset outfit)
        {
            if (outfit == null || (outfit.fits & definition.body) == 0) return false;
            Batch(() =>
            {
                Remove(w => !Slots.IsIdentity(w.Slot));
                foreach (var e in outfit.items)
                    if (!Equip(e.item, e.overrides)) Debug.LogWarning($"[Characters] {outfit.Title}: {(e.item != null ? e.item.Title : "a missing item")} does not fit {definition.Title}; left out", this);
                if (Worn(Slot.Underlayers) == null)
                {
                    // something is always worn next to the skin: an outfit that forgets it gets the plainest there is
                    var under = catalog.For(Slot.Underlayers, definition.body);
                    if (under.Count > 0) Equip(under[0]);
                    else Debug.LogWarning($"[Characters] the wardrobe has no underlayers for {definition.Title}", this);
                }
                Outfit = outfit;
            });
            return true;
        }

        public bool Apply(string outfitId) => Apply(catalog.Outfit(outfitId));

        /// <summary>As the character is known: their own body, head and hair, their default outfit, nothing recoloured.</summary>
        public void ResetAppearance() => Batch(() =>
        {
            Remove(_ => true);
            Identity();
            Apply(definition.defaultOutfit);
        });

        /// <summary>Several changes as one: the figure is brought up to date, and Changed is told, once.</summary>
        public void Batch(Action changes)
        {
            batch++;
            try { changes(); }
            finally
            {
                if (--batch == 0 && stale) Touched();
            }
        }

        public Appearance Capture()
        {
            var a = new Appearance { character = definition.id };
            foreach (var w in worn)
            {
                var e = new Appearance.Worn { item = w.Item.id };
                foreach (var o in w.Overrides)
                    e.changes.Add(new Appearance.Change { channel = o.channel, colour = o.changeColour ? Cloth.HexOf(o.colour) : "", pattern = o.changePattern ? o.pattern : "-" });
                a.worn.Add(e);
            }
            return a;
        }

        /// <summary>Back to a captured appearance. Items that no longer exist are left out. (Own materials are not captured.)</summary>
        public void Restore(Appearance a) => Batch(() =>
        {
            Remove(_ => true);
            foreach (var e in a.worn)
            {
                var item = catalog.Item(e.item);
                if (item == null)
                {
                    Debug.LogWarning($"[Characters] \"{e.item}\" is not in the wardrobe any more; left out", this);
                    continue;
                }
                var changes = new List<ChannelOverride>();
                foreach (var c in e.changes)
                {
                    bool coloured = ColorUtility.TryParseHtmlString("#" + c.colour, out var colour);
                    changes.Add(new ChannelOverride { channel = c.channel, changeColour = coloured, colour = colour, changePattern = c.pattern != "-", pattern = c.pattern });
                }
                Equip(item, changes);
            }
            // never without a body, a head or something next to the skin
            foreach (var need in new[] { definition.baseBody, definition.head, catalog.For(Slot.Underlayers, definition.body).FirstOrDefault() })
                if (need != null && Worn(need.slot) == null) Equip(need);
            Outfit = null;
        });

        // ------------------------------------------------------------------ keeping it together

        internal Cloth ClothOf(string hex, float rough, float metal, string pattern, string tag)
        {
            foreach (var c in cloths)
                if (!c.Foreign && c.Hex == hex && Mathf.Abs(c.Rough - rough) < .005f && Mathf.Abs(c.Metal - metal) < .005f && c.Pattern == pattern)
                {
                    c.Tag ??= tag;
                    return c;
                }
            ColorUtility.TryParseHtmlString("#" + hex, out var colour);
            var made = new Cloth { Hex = hex, Colour = colour, Rough = rough, Metal = metal, Pattern = pattern, Tag = tag };
            made.Make(catalog.characterShader);
            cloths.Add(made);
            return made;
        }

        /// <summary>Somebody else's material: drawn as it is; its colour is what the pixel figure gets.</summary>
        internal Cloth ClothOf(Material material)
        {
            foreach (var c in cloths)
                if (c.Foreign && c.Material == material) return c;
            Color colour = material == null ? Color.grey : material.HasColor("_BaseColor") ? material.GetColor("_BaseColor") : material.HasColor("_Color") ? material.GetColor("_Color") : Color.grey;
            var made = new Cloth { Hex = Cloth.HexOf(colour), Colour = colour, Rough = .8f, Material = material, Foreign = true };
            cloths.Add(made);
            return made;
        }

        void Touched()
        {
            stale = true;
            if (batch > 0) return;
            stale = false;
            if (worn.TrueForAll(w => Slots.IsIdentity(w.Slot) || Slots.IsRequired(w.Slot))) Outfit = null;
            // what lies under something is not drawn
            foreach (var w in worn)
            {
                foreach (var p in w.Parts)
                    // (a stiff skirt, as baked, does not hide a leg that steps out of it)
                    p.Renderer.enabled = p.Region == Region.None || p.Region == Region.Thighs && drapes == DrapeMode.AsBaked && w.Slot != Slot.Base || !worn.Exists(o => o != w && o.Layer > Slots.Layer(w.Slot, p.Region) && (o.Item.covers & p.Region) != 0);
                foreach (var d in w.Drapes) d.Shown = w.Parts.Exists(p => p.Drape == d && p.Renderer.enabled);
            }
            // the materials nothing uses any more
            var used = new HashSet<Cloth>(worn.SelectMany(w => w.Parts).Concat(held.Parts).Select(p => p.Cloth));
            cloths.RemoveAll(c =>
            {
                if (used.Contains(c)) return false;
                if (!c.Foreign && c.Material != null) Destroy(c.Material);
                return true;
            });
            if (cloths.Count > 255) Debug.LogError($"[Characters] {definition.Title} is made of {cloths.Count} materials; the pixel figure can tell 255 apart", this);
            for (int i = 0; i < cloths.Count; i++) cloths[i].Number = i + 1;
            drapeList.Clear();
            foreach (var w in worn) drapeList.AddRange(w.Drapes.Where(d => d.Shown));
            if (joints[0] != null) SetPose(pose);
            Changed?.Invoke();
        }

        public PoseBody PoseBody
        {
            get
            {
                var b = new PoseBody
                {
                    Woman = Measures.Woman, HipY = Measures.HipY,
                    Shoulder = new Vector2(Measures.ShoulderWidth * .5f - .02f, Measures.ShoulderY - Measures.HipY - .04f),
                    Crate = Poses.CrateAt(Measures)
                };
                foreach (var w in worn)
                {
                    if (w.Item.cut == Cut.Handbag) b.CarriesBag = true;
                    foreach (var d in w.Drapes) b.SkirtLength = Mathf.Max(b.SkirtLength, d.Length);
                }
                return b;
            }
        }

        /// <summary>Moves the joints; clothes go with them. The pose is copied.</summary>
        public void SetPose(FigurePose p)
        {
            if (p != pose) FigurePose.Blend(p, p, 0, pose);
            for (int i = 1; i < joints.Length; i++) joints[i].localRotation = Baker.Rotation(pose.Rot[i]);
            joints[(int)FigureJoint.Root].SetLocalPositionAndRotation(Baker.Point(pose.RootPos), Baker.Rotation(pose.RootRot));
            joints[(int)FigureJoint.Hips].localPosition = Baker.Point(pose.HipsPos);
            foreach (var (what, t) in heldThings)
                if (t.gameObject.activeSelf != (what == pose.Held)) t.gameObject.SetActive(what == pose.Held);
            if (pose.Held == Held.Thompson)   // where the hands take it, or a hand's width below them as the baker has it, for the sheets
                heldThings[Held.Thompson].localPosition = drapes == DrapeMode.Follow ? Poses.GunAt(PoseBody) : Baker.Point(new Vector3(.06f, .12f, -.1f));
            bool full = pose.Held is Held.Crate or Held.Thompson;
            foreach (var w in worn)
                if (w.Item.awayWhenHandsFull)
                    foreach (var g in w.Groups.Values)
                        if (g.gameObject.activeSelf == full) g.gameObject.SetActive(!full);
            if (drapeList.Count == 0) return;
            var legs = LegsNow();
            foreach (var d in drapeList) d.Update(legs, pose, drapes, drapeList);
        }

        /// <summary>The middle of a hand.</summary>
        public Vector3 Palm(FigureJoint hand) => Socket(hand).TransformPoint(new Vector3(0, -Poses.Palm, 0));

        /// <summary>Where the legs are, in the hips' space.</summary>
        public Drape.Legs LegsNow()
        {
            Transform hips = Socket(FigureJoint.Hips);
            Vector3 At(FigureJoint j) => hips.InverseTransformPoint(Socket(j).position);
            return new Drape.Legs
            {
                HipL = At(FigureJoint.LeftThigh), KneeL = At(FigureJoint.LeftShin), AnkleL = At(FigureJoint.LeftFoot),
                HipR = At(FigureJoint.RightThigh), KneeR = At(FigureJoint.RightShin), AnkleR = At(FigureJoint.RightFoot),
                Thigh = Measures.ThighTop, Shin = Measures.Shin, Upper = Measures.UpperLeg
            };
        }

        /// <summary>The skirts being worn and shown.</summary>
        public IReadOnlyList<Drape> DrapesShown => drapeList;

        /// <summary>Everything that is drawn now, held things too.</summary>
        public IEnumerable<WornPart> Visible()
        {
            foreach (var w in worn)
                foreach (var p in w.Parts)
                    if (p.Visible) yield return p;
            foreach (var p in held.Parts)
                if (p.Visible) yield return p;
        }

        // ------------------------------------------------------------------ for people to read

        /// <summary>What is worn, slot by slot, with what was changed.</summary>
        public string Describe()
        {
            var s = new StringBuilder();
            s.AppendLine($"{definition.Title} ({definition.id}), {definition.body}, height {definition.height:0.00}, girth {definition.girth:0.00}");
            s.AppendLine($"outfit: {(Outfit != null ? Outfit.Title : "own choice")}; {cloths.Count} materials");
            foreach (var w in worn)
            {
                int shown = w.Parts.Count(p => p.Visible);
                s.Append($"{Slots.Title(w.Slot)}: {w.Item.Title}  [{shown}/{w.Parts.Count} parts]");
                foreach (var o in w.Overrides)
                    s.Append($"  {o.channel}{(o.changeColour ? " #" + Cloth.HexOf(o.colour) : "")}{(o.changePattern ? $" \"{o.pattern}\"" : "")}{(o.material != null ? " " + o.material.name : "")}");
                s.AppendLine();
            }
            return s.ToString();
        }

        /// <summary>The joints with what hangs on each; [hidden] is what something over it covers.</summary>
        public string Hierarchy()
        {
            var s = new StringBuilder();
            void Walk(Transform t, int depth)
            {
                int j = Array.IndexOf(joints, t);
                if (j < 0) return;
                s.Append(' ', depth * 2).AppendLine(t.name);
                foreach (var w in worn)
                {
                    if (!w.Groups.TryGetValue((FigureJoint)j, out var g)) continue;
                    var parts = w.Parts.Where(p => p.Transform.IsChildOf(g)).ToList();
                    int shown = parts.Count(p => p.Visible);
                    s.Append(' ', depth * 2 + 2).Append("- ").Append(w.Item.Title).Append(": ").Append(string.Join(", ", parts.Select(p => p.Name).Distinct()))
                        .AppendLine(shown == 0 ? " [hidden]" : shown < parts.Count ? $" [{shown} of {parts.Count} shown]" : "");
                }
                foreach (Transform c in t) Walk(c, depth + 1);
            }
            if (joints[0] != null) Walk(joints[0], 0);
            return s.ToString();
        }
    }
}
