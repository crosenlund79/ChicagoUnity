using System;
using System.Collections.Generic;
using UnityEngine;

namespace Chicago.Characters
{
    /// <summary>
    /// Makes what somebody wears: the solids of a cut, the parts and models an item lists, on the joints of one figure. The
    /// cuts are the baker's (FigureRig), taken apart garment by garment; their numbers are in its space (forward -Z) and
    /// turned round when a part is hung up. Parts and models from the Inspector are in Unity's (forward +Z).
    /// </summary>
    sealed partial class Tailor
    {
        readonly ModularCharacter who;
        readonly WornItem worn;
        readonly ClothingItem item;
        readonly Measures m;
        readonly CutSettings s;
        static readonly int[] Sides = { -1, 1 }, One = { 1 };

        public Tailor(ModularCharacter who, WornItem worn)
        {
            this.who = who;
            this.worn = worn;
            item = worn.Item;
            m = who.Measures;
            s = item != null ? item.settings : new CutSettings();
        }

        public void Make()
        {
            Sew(item.cut);
            foreach (var p in item.parts) Solid(p);
            foreach (var p in item.prefabs) Model(p);
        }

        // ------------------------------------------------------------------ cloth

        Cloth Dyed(ClothLook l, float darker, float rough, float metal, string pattern, string tag)
        {
            if (l.Material != null) return who.ClothOf(l.Material);
            string hex = Cloth.HexOf(l.Colour);
            return who.ClothOf(darker == 0 ? hex : Cloth.Shade(hex, darker), rough, metal, pattern, tag, l.Cover, l.Sheen, l.Fabric, l.Texture, worn.Layer);
        }

        /// <summary>A channel of the item as it is.</summary>
        Cloth C(string channel, string tag = null)
        {
            var l = who.LookOf(worn, channel);
            return Dyed(l, 0, 1 - l.Smoothness, l.Metal, l.Pattern, tag);
        }

        /// <summary>A darker shade of a channel, plain unless a weave is asked for; smoother or rougher by as much as the channel was made so.</summary>
        Cloth C(string channel, float darker, float rough, float metal = 0, bool woven = false, string tag = null)
        {
            var l = who.LookOf(worn, channel);
            return Dyed(l, darker, Mathf.Clamp01(rough - l.Smoothness + l.OwnSmoothness), metal, woven ? l.Pattern : "", tag);
        }

        /// <summary>Metal fittings and the like: their own colour, but they fade with the garment.</summary>
        Cloth Fixed(string hex, float rough, float metal = 0)
        {
            if (item == null || item.channels.Count == 0) return who.ClothOf(hex, rough, metal, "", null);
            return who.ClothOf(hex, rough, metal, "", null, who.LookOf(worn, item.channels[0].name).Cover, 0, "", "", worn.Layer);
        }

        /// <summary>A buckle, a clasp, a badge: a channel of its own, or this metal if the item has none.</summary>
        Cloth Fitting(string channel, string hex, float rough, float metal = 0) => item.Channel(channel) != null ? C(channel) : Fixed(hex, rough, metal);

        // ------------------------------------------------------------------ hanging things up

        static Vector3 V(float x, float y, float z) => new(x, y, z);
        static FigureJoint UpperArm(int side) => side < 0 ? FigureJoint.LeftUpperArm : FigureJoint.RightUpperArm;
        static FigureJoint Forearm(int side) => side < 0 ? FigureJoint.LeftForearm : FigureJoint.RightForearm;
        static FigureJoint Hand(int side) => side < 0 ? FigureJoint.LeftHand : FigureJoint.RightHand;
        static FigureJoint Thigh(int side) => side < 0 ? FigureJoint.LeftThigh : FigureJoint.RightThigh;
        static FigureJoint Shin(int side) => side < 0 ? FigureJoint.LeftShin : FigureJoint.RightShin;
        static FigureJoint Foot(int side) => side < 0 ? FigureJoint.LeftFoot : FigureJoint.RightFoot;

        /// <summary>Everything of this item on one joint is under one object, named after it.</summary>
        Transform On(FigureJoint j)
        {
            if (worn.Groups.TryGetValue(j, out var g)) return g;
            g = new GameObject(item != null ? $"{item.slot}: {item.Title}" : "Held").transform;
            g.gameObject.layer = who.gameObject.layer;
            g.SetParent(who.Socket(j), false);
            return worn.Groups[j] = g;
        }

        /// <summary>A joint of the item's own (a hat's tilt).</summary>
        Transform Node(FigureJoint j, Vector3 at, Vector3 rot = default)
        {
            var t = new GameObject("tilt").transform;
            t.SetParent(On(j), false);
            t.localPosition = Baker.Point(at);
            t.localRotation = Baker.Rotation(rot);
            return t;
        }

        WornPart Add(FigureJoint j, string name, Region region, Mesh mesh, Cloth cloth, Vector3 at = default, Vector3 rot = default, Vector3? scale = null) =>
            Add(On(j), name, region, mesh, cloth, at, rot, scale);

        WornPart Add(Transform parent, string name, Region region, Mesh mesh, Cloth cloth, Vector3 at = default, Vector3 rot = default, Vector3? scale = null) =>
            Put(parent, name, region, mesh, cloth, Baker.Point(at), Baker.Rotation(rot), scale ?? Vector3.one);

        WornPart Put(Transform parent, string name, Region region, Mesh mesh, Cloth cloth, Vector3 at, Quaternion rot, Vector3 scale)
        {
            var go = new GameObject(name) { layer = who.gameObject.layer };
            var t = go.transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            t.localRotation = rot;
            t.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = cloth.Materials;
            var p = new WornPart { Name = name, Region = region, Transform = t, Renderer = r, Mesh = mesh, Cloth = cloth, At = at, Size = scale };
            worn.Parts.Add(p);
            return p;
        }

        /// <summary>A strap along a line (from the joint, forward +Z): short flat pieces, each lying on the body.</summary>
        void Strap(FigureJoint j, string name, Region region, Cloth cloth, float width, float thick, List<(Vector3 at, Vector3 outward)> line)
        {
            for (int i = 0; i + 1 < line.Count; i++)
            {
                Vector3 a = line[i].at, b = line[i + 1].at, outward = line[i].outward + line[i + 1].outward;
                Put(On(j), name, region, Characters.Solid.Box(width, 1, thick), cloth, (a + b) * .5f, Quaternion.LookRotation(Vector3.ProjectOnPlane(outward, b - a), b - a), V(1, (b - a).magnitude + .006f, 1));
            }
        }

        /// <summary>Cloth that lies on the body's own surface (BodyShape), from the chest's joint.</summary>
        WornPart Lay(string name, Region region, Cloth cloth, Mesh mesh) => Put(On(FigureJoint.Chest), name, region, mesh, cloth, Vector3.zero, Quaternion.identity, Vector3.one);

        /// <summary>A thing on the trunk's front: this far to the side and over the hips, this far off it, flat against it.</summary>
        WornPart Stick(string name, Region region, Cloth cloth, Mesh mesh, float x, float y, float off, float twist = 0)
        {
            float a = m.Shape.Angle(x, y);
            return Put(On(FigureJoint.Chest), name, region, mesh, cloth, m.Shape.TrunkAt(a, y, off), Quaternion.LookRotation(m.Shape.TrunkNormal(a, y)) * Quaternion.Euler(0, 0, twist), Vector3.one);
        }

        WornPart OnHead(string name, Region region, Cloth cloth, Mesh mesh) => Put(On(FigureJoint.Head), name, region, mesh, cloth, Vector3.zero, Quaternion.identity, Vector3.one);

        Drape Hang(float top, float pivot, float rTop, float rBottom, float depth, float length, Cloth cloth, Cloth hem, float hemWidth, Cloth seam, Region region = Region.Skirts)
        {
            var d = new Drape(top, pivot, rTop, rBottom, depth, length, worn.Layer, hemWidth, m.Depth * 1.03f * (1 + m.Shape.Belly(0)));
            worn.Drapes.Add(d);
            void Sheet(string name, Mesh mesh, Cloth c) => Put(On(FigureJoint.Hips), name, region, mesh, c, Vector3.zero, Quaternion.identity, Vector3.one).Drape = d;
            Sheet("skirt", d.Cloth, cloth);
            if (hem != null) Sheet("hem", d.Hem, hem);
            if (seam != null) Sheet("seams", d.Seams, seam);
            return d;
        }

        void PinOn(Drape d, string name, Mesh mesh, Cloth cloth, float x, float down, float off = .004f)
        {
            var on = worn.Parts.Find(q => q.Drape == d).Region;
            var p = Put(On(FigureJoint.Hips), name, on, mesh, cloth, Vector3.zero, Quaternion.identity, Vector3.one);
            p.Drape = d;
            d.Pin(p.Transform, x, true, down, off);
        }

        // ------------------------------------------------------------------ parts and models from the Inspector

        void Solid(PartSpec p)
        {
            Mesh mesh = p.shape switch
            {
                PartShape.Box => Characters.Solid.Box(p.size.x, p.size.y, p.size.z),
                PartShape.Cylinder => Characters.Solid.Cyl(p.size.x, p.size.y, Mathf.Max(.001f, p.size.z)),
                PartShape.Ball => Characters.Solid.Ball(p.size.x, p.size.y > 0 ? p.size.y : -1),
                PartShape.HalfBall => Characters.Solid.Ball(p.size.x, p.size.y > 0 ? p.size.y : -1, true),
                PartShape.Capsule => Characters.Solid.Cap(p.size.x, p.size.y),
                PartShape.Ring => Characters.Solid.Ring(p.size.x, p.size.y),
                _ => p.mesh
            };
            if (mesh == null)
            {
                Debug.LogWarning($"[Characters] {item.Title}: the part \"{p.name}\" has no mesh; left out", item);
                return;
            }
            var cloth = p.darker == 0 ? C(p.channel) : C(p.channel, p.darker, item.Channel(p.channel)?.roughness ?? .85f);
            foreach (bool other in p.mirrored ? new[] { false, true } : new[] { false })
            {
                var (at, rot) = Mirrored(p.position, p.rotation, other);
                Put(On(other ? Slots.Mirror(p.joint) : p.joint), p.name, p.region, mesh, cloth, at, rot, p.scale);
            }
        }

        static (Vector3, Quaternion) Mirrored(Vector3 at, Vector3 rot, bool other) => other
            ? (new Vector3(-at.x, at.y, at.z), Quaternion.Euler(rot.x, -rot.y, -rot.z)) : (at, Quaternion.Euler(rot));

        void Model(PrefabSpec p)
        {
            if (p.prefab == null)
            {
                Debug.LogWarning($"[Characters] {item.Title}: a model is missing; left out", item);
                return;
            }
            foreach (bool other in p.mirrored ? new[] { false, true } : new[] { false })
            {
                var parent = On(p.followBones ? FigureJoint.Root : other ? Slots.Mirror(p.joint) : p.joint);
                var (at, rot) = Mirrored(p.position, p.rotation, other);
                // a holder, so the model keeps the turn and size its file gives it
                var hold = new GameObject(p.prefab.name).transform;
                hold.SetParent(parent, false);
                hold.SetLocalPositionAndRotation(at, rot);
                hold.localScale = p.scale;
                var go = UnityEngine.Object.Instantiate(p.prefab, hold, false);
                go.name = p.prefab.name;
                foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = who.gameObject.layer;
                foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    var skin = r as SkinnedMeshRenderer;
                    var mesh = skin != null ? skin.sharedMesh : r.TryGetComponent(out MeshFilter f) ? f.sharedMesh : null;
                    if (mesh == null) continue;
                    var cloth = !string.IsNullOrEmpty(p.channel) ? C(p.channel) : who.ClothOf(r.sharedMaterial);
                    var all = r.sharedMaterials;
                    if (!string.IsNullOrEmpty(p.channel))
                    {
                        for (int i = 0; i < all.Length; i++) all[i] = cloth.Material;
                        r.sharedMaterials = all.Length == 1 ? cloth.Materials : all;
                    }
                    if (skin != null && p.followBones) Rebone(skin);
                    worn.Parts.Add(new WornPart { Name = r.name, Region = p.region, Transform = r.transform, Renderer = r, Mesh = mesh, Cloth = cloth });
                }
            }
        }

        /// <summary>A skinned garment moves with the figure's joints instead of the bones it came with, by their names.</summary>
        void Rebone(SkinnedMeshRenderer skin)
        {
            var bones = skin.bones;
            for (int i = 0; i < bones.Length; i++)
            {
                if (bones[i] != null && Enum.TryParse(bones[i].name, true, out FigureJoint j)) bones[i] = who.Socket(j);
                else Debug.LogWarning($"[Characters] {item.Title}: no joint is called \"{(bones[i] != null ? bones[i].name : "(missing)")}\"; that bone stays behind", item);
            }
            skin.bones = bones;
            skin.rootBone = who.Socket(FigureJoint.Hips);
            skin.updateWhenOffscreen = true;
        }

        // ------------------------------------------------------------------ things held

        /// <summary>The guns, as the baker makes them, a crate and a glass; which one shows is the pose's business.</summary>
        public static Dictionary<Held, Transform> MakeHeld(ModularCharacter who, WornItem held)
        {
            var t = new Tailor(who, held);
            var all = new Dictionary<Held, Transform>();
            Cloth F(string hex, float rough, float metal = 0) => t.Fixed(hex, rough, metal);
            Transform N(Held what, FigureJoint j, Vector3 at)
            {
                var n = t.Node(j, at);
                n.name = what.ToString();
                return all[what] = n;
            }
            void A(Transform n, string name, Mesh mesh, Cloth cloth, Vector3 at = default, Vector3 rot = default) => t.Add(n, name, Region.None, mesh, cloth, at, rot);

            var metal = F("212226", .35f, .6f);
            var pistol = N(Held.Pistol, FigureJoint.RightHand, V(0, -.07f, 0));
            A(pistol, "grip", Characters.Solid.Box(.034f, .11f, .045f), F("3a2418", .5f), V(0, -.01f, 0));
            A(pistol, "slide", Characters.Solid.Box(.032f, .21f, .05f), metal, V(0, -.1f, -.02f));
            A(pistol, "muzzle", Characters.Solid.Ball(.008f), F("d8d0b8", .4f), V(0, -.205f, -.03f));

            metal = F("1d1e22", .35f, .65f);
            var wood = F("6a3d1f", .5f);
            var tommy = N(Held.Thompson, FigureJoint.Chest, V(.06f, .12f, -.1f));
            A(tommy, "receiver", Characters.Solid.Box(.05f, .06f, .3f), metal, V(0, 0, -.1f));
            A(tommy, "barrel", Characters.Solid.Cyl(.02f, .02f, .3f), metal, V(0, 0, -.38f), V(90, 0, 0));
            A(tommy, "fins", Characters.Solid.Cyl(.028f, .028f, .14f), F("2a2b30", .5f, .5f), V(0, 0, -.32f), V(90, 0, 0));
            A(tommy, "drum", Characters.Solid.Cyl(.085f, .085f, .05f), metal, V(0, -.06f, -.06f), V(0, 0, 90));
            A(tommy, "fore-grip", Characters.Solid.Box(.04f, .09f, .05f), wood, V(0, -.06f, -.24f));
            A(tommy, "stock", Characters.Solid.Box(.045f, .07f, .22f), wood, V(0, -.02f, .14f));

            var pine = F("8a6a42", .9f);
            var slat = F("6a4f30", .9f);
            var crate = N(Held.Crate, FigureJoint.Chest, Baker.Point(Poses.CrateAt(who.Measures)));
            A(crate, "crate", Characters.Solid.Box(Poses.CrateHalf.x * 2, Poses.CrateHalf.y * 2, Poses.CrateHalf.z * 2), pine);
            foreach (int side in Sides)
            {
                A(crate, "slat", Characters.Solid.Box(.41f, .03f, .29f), slat, V(0, .08f * side, 0));
                A(crate, "post", Characters.Solid.Box(.03f, .25f, .295f), slat, V(.17f * side, 0, 0));
            }

            var glass = N(Held.Glass, FigureJoint.RightHand, V(0, -.08f, -.03f));
            glass.localRotation = Quaternion.Euler(-80, 0, 0);   // upright when the forearm is level
            A(glass, "glass", Characters.Solid.Cyl(.032f, .026f, .09f), F("c8d4d8", .15f, .2f));
            A(glass, "drink", Characters.Solid.Cyl(.029f, .025f, .05f), F("a0622a", .3f), V(0, -.015f, 0), default);
            return all;
        }
    }
}
