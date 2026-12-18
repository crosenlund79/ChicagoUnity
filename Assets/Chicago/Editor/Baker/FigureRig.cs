using System;
using System.Collections.Generic;
using UnityEngine;

namespace Chicago.EditorTools
{
    /// <summary>
    /// A person on joints, put together and posed as the original's Godot baker does it (DudeThatsMyCar,
    /// tools/character_baker/bake.gd, class Rig), so the sheets can be baked inside Unity. Ported from the visual lab's
    /// FigureRig (ChicagoVisualLab), which covered seven outfits and the main poses, and completed from bake.gd: every top,
    /// hat, haircut, shoe, extra and flag its APPEARANCES use, the pistol and the Thompson, and the aim, tommy and down poses.
    /// Anything the table names that the rig does not know throws, so nothing is left out quietly.
    /// </summary>
    public class FigureRig
    {
        public readonly RigJoint Root = new();
        public readonly List<Cloth> Cloths = new();
        readonly Outfit o;
        readonly Dictionary<string, Cloth> byKey = new();
        readonly RigJoint hips, chest, head;
        RigJoint skirt, pistol, tommy;
        readonly Dictionary<int, RigJoint[]> arm = new(), leg = new();
        readonly float hipY;
        string part;   // the tag new materials get (Cloth.Part)
        static readonly int[] Sides = { -1, 1 }, One = { 1 };

        public FigureRig(Outfit outfit)
        {
            o = outfit;
            hipY = o.Woman ? .93f : .95f;
            Root.Scale = Vector3.one * o.Tall;
            hips = Node(Root, Vector3.zero);
            chest = Node(hips, Vector3.zero);
            head = Node(chest, Vector3.zero);
            Build();
            if (o.Child) head.Scale = Vector3.one * 1.3f;   // Streets Alive: a child's head is large for the body
        }

        static Vector3 V(float x, float y, float z) => new(x, y, z);

        Cloth Mat(string hex, float rough = .85f, float metal = 0, string pattern = "")
        {
            hex = hex.ToLowerInvariant();
            pattern ??= "";
            string key = $"{hex}/{rough:F2}/{metal:F2}/{pattern}";
            if (byKey.TryGetValue(key, out var c))
            {
                c.Part ??= part;
                return c;
            }
            if (!ColorUtility.TryParseHtmlString("#" + hex, out var col)) throw new ArgumentException($"not a colour: \"{hex}\"");
            c = new Cloth { Hex = hex, Color = col, Rough = rough, Metal = metal, Pattern = pattern, Part = part, Number = Cloths.Count + 1 };
            if (c.Number > 255) throw new InvalidOperationException("more than 255 materials: the number has to fit a byte");
            Cloths.Add(c);
            return byKey[key] = c;
        }

        Cloth Tagged(string tag, string hex, float rough = .85f, float metal = 0, string pattern = "")
        {
            part = tag;
            try { return Mat(hex, rough, metal, pattern); }
            finally { part = null; }
        }

        // the original darkens by |k| whichever sign it has; kept, so the figures match
        static string Shade(string hex, float k)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            k = 1 - Mathf.Abs(k);
            return ColorUtility.ToHtmlStringRGB(new Color(c.r * k, c.g * k, c.b * k)).ToLowerInvariant();
        }

        static RigJoint Node(RigJoint parent, Vector3 at)
        {
            var j = new RigJoint { Pos = at };
            parent.Children.Add(j);
            return j;
        }

        static void Add(RigJoint parent, Mesh mesh, Cloth cloth, Vector3 at = default, Vector3 rot = default, Vector3? scale = null)
        {
            var j = Node(parent, at);
            j.Rot = rot;
            j.Scale = scale ?? Vector3.one;
            j.Mesh = mesh;
            j.Cloth = cloth;
        }

        static RigJoint[] Limb(RigJoint parent, Vector3 at, float l1, float r1, Cloth m1, float l2, float r2, Cloth m2)
        {
            var a = Node(parent, at);
            Add(a, Solid.Cap(r1, l1 + r1), m1, V(0, -l1 * .5f, 0));
            var b = Node(a, V(0, -l1, 0));
            Add(b, Solid.Cap(r2, l2 + r2), m2, V(0, -l2 * .5f, 0));
            return new[] { a, b, Node(b, V(0, -l2, 0)) };
        }

        // ------------------------------------------------------------------ putting a person together

        void Build()
        {
            float G(float k) => Mathf.Lerp(1, o.Girth, k);
            bool woman = o.Woman, sleeves = o.Kind == "waistcoat";
            string sequin = o.Sequins ? "sequin" : "";
            Cloth coat = Tagged("coat", o.Coat, .88f, 0, o.Pattern), dark = Mat(Shade(o.Coat, .3f), .9f), light = Mat(Shade(o.Coat, -.12f), .85f, 0, o.Pattern);
            Cloth shirt = Mat(o.Shirt, .8f), skin = Mat(o.Skin, .7f), legs = Mat(o.Legs, woman ? .6f : .88f, 0, woman ? "" : o.LegsPattern);
            Cloth shoe = Mat(o.ShoeColor, o.Shoes == "boot" ? .55f : .35f);
            Cloth hand = o.Gloves != null ? Mat(o.Gloves, .55f) : skin, sleeve = o.BareArms ? skin : sleeves ? shirt : coat;
            float shW = (woman ? .37f : .47f) * G(.5f), shY = woman ? 1.37f : 1.45f;
            float thigh = (woman ? .058f : .069f) * G(.6f), shin = (woman ? .045f : .057f) * G(.4f), armR = (woman ? .046f : .056f) * G(.5f);
            hips.Pos.y = hipY;
            // legs, trouser turn-ups, creases and shoes
            foreach (int side in Sides)
            {
                var l = leg[side] = Limb(hips, V(.09f * side * G(.5f), 0, 0), hipY * .5f, thigh, legs, hipY * .47f, shin, legs);
                if (!woman)
                {
                    Cloth crease = Mat(Shade(o.Legs, -.18f), .9f);
                    Add(l[1], Solid.Cyl(shin * 1.18f, shin * 1.25f, .045f), Mat(Shade(o.Legs, .12f), .9f), V(0, -hipY * .47f + .035f, 0));
                    Add(l[0], Solid.Box(.008f, hipY * .42f, .008f), crease, V(0, -hipY * .25f, -thigh * .97f));
                    Add(l[1], Solid.Box(.008f, hipY * .38f, .008f), crease, V(0, -hipY * .23f, -shin * .97f));
                }
                Shoe(l[2], shoe);
            }
            // the trunk: a tapered oval, broader in the shoulders; a belly on a heavy man
            float depth = .6f * G(.8f), tTop = shW * .43f, tBottom = (woman ? .13f : .165f) * o.Girth;
            Add(chest, Solid.Cyl(tTop, tBottom, .5f), o.Kind == "gown" ? Mat(o.Coat, .5f, 0, sequin) : sleeves ? shirt : coat, V(0, .26f, 0), default, V(1, 1, depth));
            if (o.Girth > 1.12f && !woman)
                Add(chest, Solid.Ball(tBottom * 1.08f, tBottom * 1.6f), coat, V(0, .12f, -.03f), default, V(1, 1, depth * 1.1f));
            Add(chest, Solid.Cap(woman ? .058f : .075f, shW + .05f), o.BareArms ? skin : sleeves ? shirt : coat, V(0, shY - hipY - .05f, 0), V(0, 0, 90), V(1, 1, .86f));
            float front = -tTop * depth * .98f, mid = -(tTop + tBottom) * .5f * depth;
            // arms: the sleeve, a shirt cuff, the hand
            foreach (int side in Sides)
            {
                var a = arm[side] = Limb(chest, V((shW * .5f - .02f) * side, shY - hipY - .04f, 0), .29f, armR, sleeve, .26f, armR * .88f, sleeve);
                if (!o.BareArms && !woman)
                {
                    Add(a[1], Solid.Cyl(armR * .92f, armR * .98f, .03f), Mat(sleeves ? o.Shirt : Shade(o.Coat, .25f), .9f), V(0, -.235f, 0));
                    Add(a[2], Solid.Cyl(armR * .72f, armR * .78f, .035f), shirt);
                }
                else if (o.FurCuffs)
                    Add(a[2], Solid.Cyl(armR * 1.05f, armR * 1.1f, .05f), Tagged("fur", o.FurCollar ?? "5a4532", 1), V(0, .02f, 0));
                if (o.Garters) Add(a[0], Solid.Cyl(armR * 1.04f, armR * 1.04f, .022f), Mat("1a1a1a", .6f), V(0, -.13f, 0));
                // the hand: a palm and a thumb, a touch bigger than life to read at this size
                var h = Node(a[2], V(0, -.02f, 0));
                Add(h, Solid.Ball(.047f, .11f), hand, V(0, -.04f, 0), default, V(.85f, 1, 1.1f));
                Add(h, Solid.Ball(.018f, .05f), hand, V(-.035f * side, -.03f, -.03f));
            }
            head.Pos = V(0, shY - hipY + .17f, 0);
            Garment(coat, dark, light, shirt, tTop, tBottom, depth, front, mid, shW, shY);
            Head(skin);
            if (o.Hat != null) Hat();
            foreach (var e in o.Extras) Extra(e, tTop, depth, front);
            if (o.Armed) Pistol();
            if (o.Tommy) Thompson();
        }

        void Shoe(RigJoint ankle, Cloth m)
        {
            var s = Node(ankle, V(0, -.035f, 0));
            var sole = Mat(Shade(o.ShoeColor, .45f), .6f);
            switch (o.Shoes)
            {
                case "heel":
                    Add(s, Solid.Ball(.04f, .05f), m, V(0, .01f, -.07f), default, V(.9f, 1, 2));
                    Add(s, Solid.Box(.022f, .06f, .022f), sole, V(0, -.01f, .03f));
                    break;
                case "boot":
                    Add(s, Solid.Cyl(.058f, .06f, .11f), m, V(0, .03f, 0));
                    Add(s, Solid.Ball(.06f, .07f), m, V(0, -.005f, -.08f), default, V(.95f, 1, 1.75f));
                    Add(s, Solid.Box(.11f, .022f, .27f), sole, V(0, -.035f, -.04f));
                    break;
                case "spectator":
                    Add(s, Solid.Ball(.055f, .065f), Mat("ece6d6", .4f), V(0, 0, -.06f), default, V(.95f, 1, 2.1f));
                    Add(s, Solid.Ball(.04f, .05f), m, V(0, .01f, -.15f), default, V(1.1f, 1, 1.2f));   // the toe cap
                    Add(s, Solid.Ball(.045f, .05f), m, V(0, .005f, .03f));                             // the heel counter
                    Add(s, Solid.Box(.1f, .018f, .25f), sole, V(0, -.03f, -.05f));
                    break;
                case "oxford":
                    Add(s, Solid.Ball(.054f, .062f), m, V(0, 0, -.065f), default, V(.95f, 1, 2.1f));
                    Add(s, Solid.Box(.1f, .018f, .25f), sole, V(0, -.03f, -.05f));
                    break;
                default: throw new ArgumentException($"unknown shoes \"{o.Shoes}\"");
            }
        }

        /// <summary>The garment over the trunk: its skirt, collar, lapels, buttons, pockets, belt and seams.</summary>
        void Garment(Cloth coat, Cloth dark, Cloth light, Cloth shirt, float tTop, float tBottom, float depth, float front, float mid, float shW, float shY)
        {
            float neck = shY - hipY - .02f, length = o.Length;
            var tie = o.Tie != null ? Mat(o.TieColor, .55f) : null;
            var seam = Mat(Shade(o.Coat, .42f), .9f);
            switch (o.Kind)
            {
                case "overcoat": case "greatcoat": case "rubbercoat": case "whitecoat": case "coatdress":
                    LongCoat(coat, dark, light, shirt, tie, seam, tTop, tBottom, depth, front, mid, shW, neck);
                    break;
                case "suit": case "jacket": case "peacoat":
                {
                    // a jacket to the hip: its skirt, lapels on a shirt and tie (a big collar on a pea coat), buttons, pockets
                    bool brief = o.Kind != "suit";
                    float rTop = tBottom * 1.04f, rBottom = tBottom * 1.14f, d = depth * 1.12f, jl = length > 0 ? length : .22f;
                    skirt = Node(hips, V(0, -.02f, 0));
                    Add(skirt, Solid.Cyl(rTop, rBottom, jl), coat, V(0, -jl * .5f + .02f, 0), default, V(1, 1, d));
                    Add(skirt, Solid.Cyl(rBottom * 1.01f, rBottom * 1.01f, .018f), dark, V(0, -jl + .03f, 0), default, V(1, 1, d));
                    if (o.Waistcoat != null) Add(chest, Solid.Box(.16f, .22f, .02f), Mat(o.Waistcoat, .85f), V(0, .2f, mid + .006f), V(-6, 0, 0));
                    if (o.Kind == "peacoat")
                    {
                        Add(chest, Solid.Cyl(.08f, .12f, .08f), light, V(0, neck + .03f, .01f));
                        Add(chest, Solid.Ring(.08f, .13f), dark, V(0, neck + .06f, .01f), V(6, 0, 0), V(1, .5f, 1));
                    }
                    else
                    {
                        Add(chest, Solid.Box(.09f, .13f, .02f), shirt, V(0, neck - .07f, front + .004f), V(-14, 0, 0));
                        Tie(tie, neck, front);
                        Lapels(light, neck, front, brief ? .18f : .24f, .065f);
                    }
                    Add(chest, Solid.Box(.01f, .3f, .012f), seam, V(o.Double ? .05f : 0, .12f, mid - .004f), V(-6, 0, 0));
                    for (int i = 0; i < (brief ? 3 : 2); i++)
                        foreach (int s in o.Double ? Sides : One)
                            Add(chest, Solid.Ball(.013f), Mat(Shade(o.Coat, .5f), .4f), V(o.Double ? .065f * s : .02f, .05f + i * .08f, mid - .008f));
                    foreach (int s in Sides)
                    {
                        Add(skirt, Solid.Box(.09f, .014f, .025f), dark, V(.11f * s, -.06f, -rTop * depth * 1.13f - .004f), V(-6, 0, 0));
                        Add(chest, Solid.Box(.008f, .44f, .008f), seam, V(tTop * .98f * s, .25f, 0));
                    }
                    if (o.Square != null) Add(chest, Solid.Box(.04f, .022f, .012f), Mat(o.Square, .6f), V(-.11f, neck - .14f, front + .006f), V(-10, 0, 0));
                    if (o.WatchChain) Add(chest, Solid.Box(.11f, .006f, .006f), Mat("d4b35a", .3f, .8f), V(.05f, .1f, mid - .012f), V(0, 0, 12));
                    break;
                }
                case "waistcoat":
                    // shirtsleeves under a waistcoat with its points and buttons
                    Add(chest, Solid.Cyl(tTop * 1.02f, tBottom * 1.04f, .36f), coat, V(0, .2f, 0), default, V(1, 1, depth * 1.04f));
                    Add(chest, Solid.Box(.09f, .14f, .02f), shirt, V(0, neck - .07f, front + .003f), V(-14, 0, 0));
                    Tie(tie, neck, front);
                    for (int i = 0; i < 4; i++) Add(chest, Solid.Ball(.011f), Mat("c9b06a", .35f, .6f), V(0, .05f + i * .065f, mid - .01f));
                    foreach (int s in Sides)
                    {
                        Add(chest, Solid.Box(.06f, .012f, .02f), dark, V(.08f * s, .14f, mid - .006f), V(-6, 0, 0));   // welt pockets
                        Add(chest, Solid.Box(.008f, .36f, .008f), seam, V(tTop * .99f * s, .22f, 0));
                    }
                    if (o.WatchChain) Add(chest, Solid.Box(.11f, .006f, .006f), Mat("d4b35a", .3f, .8f), V(.05f, .1f, mid - .014f), V(0, 0, 12));
                    // the belt and the trousers' seat showing below
                    Add(chest, Solid.Cyl(tBottom * 1.02f, tBottom * 1.02f, .04f), Mat("1b1714", .5f), default, default, V(1, 1, depth));
                    break;
                case "cardigan":
                    Add(chest, Solid.Box(.09f, .13f, .02f), shirt, V(0, neck - .07f, front + .003f), V(-14, 0, 0));
                    Tie(tie, neck, front);
                    Add(chest, Solid.Box(.01f, .38f, .012f), seam, V(0, .18f, mid - .004f), V(-6, 0, 0));
                    for (int i = 0; i < 4; i++) Add(chest, Solid.Ball(.012f), Mat(Shade(o.Coat, .5f), .5f), V(.02f, .03f + i * .075f, mid - .008f));
                    skirt = Node(hips, V(0, -.02f, 0));
                    Add(skirt, Solid.Cyl(tBottom * 1.04f, tBottom * 1.1f, .12f), coat, V(0, -.04f, 0), default, V(1, 1, depth * 1.08f));
                    Add(skirt, Solid.Cyl(tBottom * 1.11f, tBottom * 1.11f, .03f), dark, V(0, -.09f, 0), default, V(1, 1, depth * 1.08f));   // the ribbed hem
                    break;
                case "gown":
                {
                    // a fitted bodice and a skirt flaring to the calf or the floor; a short bolero over it
                    string sequin = o.Sequins ? "sequin" : "";
                    float flare = .2f + length * .12f;
                    skirt = Node(hips, V(0, -.01f, 0));
                    Add(skirt, Solid.Cyl(tBottom * 1.02f, flare, length), Mat(o.Coat, .45f, 0, sequin), V(0, -length * .5f, 0), default, V(1, 1, .8f));
                    Add(skirt, Solid.Cyl(flare * 1.01f, flare * 1.01f, .02f), Mat(Shade(o.Coat, .25f), .5f), V(0, -length + .01f, 0), default, V(1, 1, .8f));
                    Add(chest, Solid.Cyl(tBottom * 1.06f, tBottom * 1.06f, .035f), Mat(Shade(o.Coat, .3f), .5f), V(0, .03f, 0), default, V(1, 1, depth));
                    Add(chest, Solid.Box(.008f, .3f, .008f), Mat(Shade(o.Coat, -.2f), .4f), V(0, .2f, mid - .003f));
                    if (o.Bolero != null)
                    {
                        var b = Mat(o.Bolero, .85f);
                        Add(chest, Solid.Cyl(tTop * 1.05f, tTop * .95f, .2f), b, V(0, .36f, 0), default, V(1, 1, depth * 1.06f));
                        foreach (int side in Sides)
                        {
                            Add(arm[side][0], Solid.Cap(.05f, .3f), b, V(0, -.13f, 0));
                            Add(arm[side][1], Solid.Cap(.045f, .27f), b, V(0, -.12f, 0));
                        }
                    }
                    break;
                }
                default: throw new ArgumentException($"unknown top \"{o.Kind}\"");
            }
            if (o.Apron != null)
            {
                // a long apron from the chest to the knees, its strap round the neck and its ties
                var ap = Mat(o.Apron, .9f);
                Add(chest, Solid.Box(.26f, .3f, .012f), ap, V(0, .15f, mid - .014f), V(-5, 0, 0));
                var sk = Node(hips, Vector3.zero);
                skirt ??= sk;
                Add(sk, Solid.Box(.34f, .5f, .012f), ap, V(0, -.24f, -tBottom * depth - .02f), V(-5, 0, 0));
                Add(chest, Solid.Cyl(tBottom * 1.05f, tBottom * 1.05f, .025f), ap, V(0, .03f, 0), default, V(1, 1, depth * 1.02f));
                foreach (int s in Sides) Add(chest, Solid.Box(.018f, .14f, .012f), ap, V(.07f * s, neck - .06f, front + .01f), V(-15, 0, -20 * s));
            }
            skirt ??= Node(hips, Vector3.zero);
        }

        /// <summary>A coat to the knee or the calf: the skirt, an opening down the front, buttons, the collar or lapels, a belt.</summary>
        void LongCoat(Cloth coat, Cloth dark, Cloth light, Cloth shirt, Cloth tie, Cloth seam, float tTop, float tBottom, float depth, float front, float mid,
            float shW, float neck)
        {
            float length = o.Length, rTop = tBottom * 1.06f, rBottom = tBottom * (o.Kind != "whitecoat" ? 1.42f : 1.25f) + length * .06f;
            float openX = o.Double ? .05f : 0, d = depth * 1.18f;
            skirt = Node(hips, V(0, -.02f, 0));
            Add(skirt, Solid.Cyl(rTop, rBottom, length), coat, V(0, -length * .5f, 0), default, V(1, 1, d));
            Add(skirt, Solid.Cyl(rBottom * 1.01f, rBottom * 1.012f, .025f), dark, V(0, -length + .012f, 0), default, V(1, 1, d));
            Add(skirt, Solid.Box(.01f, length * .95f, .012f), seam, V(openX, -length * .5f, -(rTop + rBottom) * .5f * d - .002f), V(-6, 0, 0));
            Add(skirt, Solid.Box(.008f, length * .5f, .01f), seam, V(0, -length * .7f, (rTop + rBottom) * .5f * d), V(6, 0, 0));   // the back vent
            foreach (int s in Sides) Add(skirt, Solid.Box(.1f, .016f, .03f), dark, V(.12f * s, -.12f, -rTop * depth * 1.2f - .005f), V(-8, 0, 0));
            Add(chest, Solid.Box(.01f, .42f, .012f), seam, V(openX, .22f, mid - .004f), V(-6, 0, 0));
            var button = o.Brass ? Mat("d9b04a", .3f, .75f) : Mat(Shade(o.Coat, .5f), .4f);
            for (int i = 0; i < (o.Kind != "coatdress" ? 4 : 3); i++)
                foreach (int s in o.Double ? Sides : One)
                    Add(chest, Solid.Ball(o.Brass ? .016f : .014f), button, V(o.Double ? .07f * s : .022f, .07f + i * .1f, mid - .008f - i * .004f));
            if (o.Brass)
                for (int i = 0; i < 2; i++)
                    foreach (int s in Sides) Add(skirt, Solid.Ball(.016f), button, V(.07f * s, -.06f - i * .1f, -rTop * depth * 1.2f - .004f));
            if (o.Clasps)
                for (int i = 0; i < 4; i++) Add(chest, Solid.Box(.06f, .016f, .014f), Mat("b8a060", .35f, .7f), V(0, .06f + i * .1f, mid - .01f));
            // the collar: turned up round the neck, or lapels open on a shirt and tie
            if (o.CollarUp || o.Kind == "greatcoat" || o.Kind == "rubbercoat")
            {
                Add(chest, Solid.Cyl(.078f, .108f, .1f), light, V(0, neck + .03f, .012f));
                Add(chest, Solid.Ring(.07f, .112f), dark, V(0, neck + .075f, .01f), V(4, 0, 0), V(1, .55f, 1));
            }
            else if (o.Kind == "whitecoat")
            {
                Add(chest, Solid.Cyl(.062f, .075f, .05f), shirt, V(0, neck + .03f, .01f));
                Tie(tie, neck, front);
                Lapels(light, neck, front, .16f, .05f);
            }
            else if (o.Kind == "coatdress")
            {
                if (o.FurCollar == null) Lapels(light, neck, front, .14f, .045f);
            }
            else
            {
                Add(chest, Solid.Box(.09f, .11f, .02f), shirt, V(0, neck - .06f, front + .004f), V(-14, 0, 0));
                Tie(tie, neck, front);
                Lapels(light, neck, front, .2f, .06f);
            }
            if (o.FurCollar != null)
                Add(chest, Solid.Ring(.075f, .15f), Tagged("fur", o.FurCollar, 1), V(0, neck + .02f, 0), V(-8, 0, 0), V(1, .85f, .82f));
            if (o.Belt)
            {
                Add(chest, Solid.Cyl(tBottom * 1.08f, tBottom * 1.08f, .05f), dark, V(0, .03f, 0), default, V(1, 1, depth * 1.06f));
                Add(chest, Solid.Box(.05f, .045f, .014f), Mat("b59a5a", .35f, .6f), V(0, .03f, -tBottom * depth * 1.08f - .006f));
            }
            if (o.Carnation != null) Add(chest, Solid.Ball(.022f), Mat(o.Carnation, .8f), V(-.1f, neck - .07f, front + .01f));
            // side seams and shoulder seams
            foreach (int s in Sides)
            {
                Add(chest, Solid.Box(.008f, .44f, .008f), seam, V(tTop * .98f * s, .25f, 0));
                Add(chest, Solid.Box(.1f, .008f, .008f), seam, V(shW * .32f * s, neck - .01f, 0), V(0, 0, -12 * s));
            }
        }

        void Lapels(Cloth m, float neck, float front, float l, float w)
        {
            foreach (int s in Sides) Add(chest, Solid.Box(w, l, .014f), m, V(.05f * s, neck - l * .5f - .01f, front + .002f), V(-14, 0, 22 * s));
        }

        void Tie(Cloth m, float neck, float front)
        {
            if (m == null) return;
            switch (o.Tie)
            {
                case "bow":
                    foreach (int s in Sides) Add(chest, Solid.Box(.045f, .03f, .02f), m, V(.022f * s, neck - .03f, front + .012f), V(-14, 0, 15 * s));
                    Add(chest, Solid.Ball(.012f), m, V(0, neck - .03f, front + .016f));
                    break;
                case "tie":
                    Add(chest, Solid.Box(.022f, .018f, .02f), m, V(0, neck - .025f, front + .012f), V(-14, 0, 0));   // the knot
                    Add(chest, Solid.Box(.032f, .13f, .014f), m, V(0, neck - .1f, front + .009f), V(-14, 0, 0));
                    break;
                default: throw new ArgumentException($"unknown tie \"{o.Tie}\"");
            }
        }

        /// <summary>The head: skull, jaw, nose, ears, hair, a moustache, the neck.</summary>
        void Head(Cloth skin)
        {
            var hair = Mat(o.Hair, .65f);
            Add(head, Solid.Ball(.1f, .235f), skin, V(0, .005f, 0), default, V(.95f, 1, 1.04f));
            Add(head, Solid.Ball(.072f, .1f), skin, V(0, -.06f, -.035f));   // the jaw
            Add(head, Solid.Ball(.02f, .045f), skin, V(0, -.015f, -.1f), default, V(1, 1, 1.2f));
            foreach (int s in Sides) Add(head, Solid.Ball(.024f, .05f), skin, V(.096f * s, -.005f, .01f), default, V(.6f, 1, 1));
            Add(chest, Solid.Cyl(.048f, .055f, .12f), skin, V(0, head.Pos.y - .13f, 0));
            switch (o.HairCut)
            {
                case "short": Add(head, Solid.Ball(.104f, .19f), hair, V(0, .035f, .012f), default, V(.97f, 1, 1.04f)); break;
                case "slick":
                    Add(head, Solid.Ball(.103f, .17f), hair, V(0, .045f, .01f), default, V(.96f, 1, 1.06f));
                    Add(head, Solid.Box(.006f, .01f, .17f), Mat(Shade(o.Hair, -.4f), .3f), V(-.035f, .115f, 0), V(0, 0, -15));   // the parting
                    break;
                case "bald": Add(head, Solid.Ring(.06f, .104f), hair, V(0, 0, .025f), V(-15, 0, 0), V(1, .7f, 1)); break;
                case "bob":
                    Add(head, Solid.Ball(.118f, .21f), hair, V(0, .005f, .025f), default, V(1.08f, 1, 1));
                    Add(head, Solid.Ball(.06f, .04f), hair, V(.03f, .1f, -.07f));   // a fringe
                    break;
                case "waves":
                    Add(head, Solid.Ball(.112f, .2f), hair, V(0, .02f, .02f), default, V(1.04f, 1, 1.02f));
                    for (int i = 0; i < 3; i++)
                        Add(head, Solid.Ring(.07f + i * .006f, .09f + i * .006f), Mat(Shade(o.Hair, -.15f), .4f), V(0, .085f - i * .04f, .02f), V(10, 0, 0), V(1.05f, .5f, 1));
                    break;
                case "bun":
                    Add(head, Solid.Ball(.108f, .19f), hair, V(0, .03f, .02f));
                    Add(head, Solid.Ball(.05f), hair, V(0, .03f, .1f));
                    break;
                default: throw new ArgumentException($"unknown haircut \"{o.HairCut}\"");
            }
            if (o.Moustache != null) Add(head, Solid.Box(.055f, .014f, .014f), Mat(o.Moustache, .7f), V(0, -.045f, -.098f));
            if (o.Woman) Add(head, Solid.Box(.03f, .008f, .008f), Mat("9b2b2b", .4f), V(0, -.07f, -.085f));   // lipstick
        }

        void Hat()
        {
            // the hat's own colour is tagged "hat", its shades "hatshade" (the pixel finisher keeps a dark hat apart from a dark coat)
            var m = Tagged("hat", o.HatColor);
            var band = Mat(o.HatBand ?? Shade(o.HatColor, .45f), .7f);
            Cloth Own(float k, float rough, string pattern = "") => Tagged("hatshade", Shade(o.HatColor, k), rough, 0, pattern);
            switch (o.Hat)
            {
                case "fedora":
                {
                    // the brim, snapped down at the front; the crown with its band, bow, centre dent and two pinches
                    float k = o.HatSize;
                    var h = Node(head, V(0, .072f, 0));
                    h.Rot.x = -5;
                    Add(h, Solid.Cyl(.185f * k, .19f * k, .012f, 32), m, default, default, V(1, 1, 1.1f));
                    Add(h, Solid.Cyl(.19f * k, .192f * k, .008f, 32), band, V(0, -.004f, 0), default, V(1, 1, 1.1f));
                    Add(h, Solid.Cyl(.082f, .1f, .105f), m, V(0, .055f, 0), default, V(1, 1, 1.15f));
                    Add(h, Solid.Cyl(.102f, .102f, .032f), band, V(0, .02f, 0), default, V(1, 1, 1.15f));
                    Add(h, Solid.Box(.02f, .03f, .012f), band, V(.09f, .02f, .03f));
                    Add(h, Solid.Ball(.06f, .03f), Own(.25f, .9f), V(0, .106f, .005f), default, V(.8f, 1, 1.6f));
                    foreach (int s in Sides) Add(h, Solid.Ball(.022f, .03f), Own(.3f, .9f), V(.05f * s, .085f, -.075f));
                    break;
                }
                case "homburg":
                {
                    var h = Node(head, V(0, .072f, 0));
                    Add(h, Solid.Cyl(.17f, .17f, .012f, 32), m, default, default, V(1, 1, 1.12f));
                    Add(h, Solid.Ring(.155f, .185f), m, V(0, .012f, 0), default, V(1, .5f, 1.12f));   // the curled edge
                    Add(h, Solid.Cyl(.085f, .098f, .11f), m, V(0, .058f, 0), default, V(1, 1, 1.15f));
                    Add(h, Solid.Cyl(.1f, .1f, .034f), band, V(0, .022f, 0), default, V(1, 1, 1.15f));
                    Add(h, Solid.Box(.012f, .025f, .15f), Own(.3f, .9f), V(0, .112f, 0));   // the gutter crease
                    break;
                }
                case "bowler":
                {
                    var h = Node(head, V(0, .07f, 0));
                    Add(h, Solid.Cyl(.15f, .15f, .012f, 32), m, default, default, V(1, 1, 1.12f));
                    Add(h, Solid.Ring(.14f, .165f), m, V(0, .01f, 0), default, V(1, .5f, 1.12f));
                    Add(h, Solid.Ball(.1f, .13f, true), m, default, default, V(1, 1, 1.12f));
                    Add(h, Solid.Cyl(.101f, .101f, .024f), Own(-.2f, .5f), V(0, .012f, 0), default, V(1, 1, 1.12f));
                    break;
                }
                case "flat_cap": case "newsboy":
                {
                    bool newsboy = o.Hat == "newsboy";
                    float puff = newsboy ? 1.15f : 1;
                    var h = Node(head, V(0, .068f, -.012f));
                    Add(h, Solid.Ball(.122f * puff, .1f * puff), m, V(0, 0, -.012f), V(-8, 0, 0), V(1, 1, 1.12f));
                    Add(h, Solid.Cyl(.09f, .09f, .014f), m, V(0, -.016f, -.12f), V(-12, 0, 0), V(1.3f, 1, .82f));   // the peak
                    Add(h, Solid.Box(.008f, .01f, .14f), Own(.35f, .9f), V(0, .045f * puff, -.02f));                  // the seam
                    if (newsboy) Add(h, Solid.Ball(.016f), Own(.3f, .8f), V(0, .058f, -.01f));
                    break;
                }
                case "watch_cap":
                {
                    var h = Node(head, V(0, .045f, 0));
                    Add(h, Solid.Ball(.112f, .15f, true), m, default, default, V(1, 1.1f, 1.05f));
                    Add(h, Solid.Cyl(.114f, .114f, .05f), Own(.15f, .95f, "knit"), default, default, V(1, 1, 1.05f));
                    break;
                }
                case "police":
                {
                    var h = Node(head, V(0, .074f, 0));
                    Add(h, Solid.Cyl(.13f, .1f, .09f), m, V(0, .048f, 0), V(-5, 0, 0), V(1, 1, 1.08f));
                    Add(h, Solid.Cyl(.131f, .131f, .012f), Own(.35f, .6f), V(0, .092f, 0), V(-5, 0, 0), V(1, 1, 1.08f));
                    Add(h, Solid.Cyl(.102f, .102f, .032f), Mat("0c0c10", .4f), V(0, .012f, 0));                                  // the band
                    Add(h, Solid.Cyl(.1f, .1f, .012f, 26), Mat("08080a", .2f), V(0, -.006f, -.08f), V(14, 0, 0), V(1.05f, 1, .68f));   // the visor
                    Add(h, Solid.Box(.05f, .05f, .012f), Mat("e0c060", .25f, .8f), V(0, .055f, -.118f), V(-5, 0, 0));                // the badge
                    Add(h, Solid.Box(.1f, .008f, .01f), Mat("d9b04a", .3f, .75f), V(0, .014f, -.103f));                              // the chin cord
                    break;
                }
                case "cloche":
                {
                    var h = Node(head, V(0, .03f, 0));
                    Add(h, Solid.Ball(.122f, .2f), m, V(0, .02f, 0), default, V(1, 1, 1.02f));
                    Add(h, Solid.Cyl(.135f, .15f, .03f, 28), m, V(0, -.05f, -.01f), V(-6, 0, 0));
                    Add(h, Solid.Cyl(.124f, .124f, .024f), band, V(0, -.015f, 0));
                    Add(h, Solid.Ball(.022f), band, V(.1f, -.01f, -.03f));
                    break;
                }
                case "small_hat":
                {
                    var h = Node(head, V(.03f, .085f, -.01f));
                    h.Rot = V(-6, 0, -16);
                    Add(h, Solid.Cyl(.15f, .15f, .012f, 26), m, default, default, V(1, 1, .9f));
                    Add(h, Solid.Ball(.085f, .09f, true), m, V(0, .004f, 0));
                    Add(h, Solid.Ring(.075f, .09f), Own(-.3f, .5f), V(0, .01f, 0), default, V(1, .6f, 1));
                    Add(h, Solid.Box(.018f, .012f, .22f), Mat(o.HatBand, .8f), V(.09f, .05f, .03f), V(25, 20, 0));   // the feather
                    break;
                }
                case "beret":
                {
                    var h = Node(head, V(.015f, .08f, 0));
                    h.Rot = V(0, 0, -10);
                    Add(h, Solid.Ball(.135f, .07f), m, default, default, V(1, 1, 1.05f));
                    Add(h, Solid.Ball(.012f), m, V(0, .035f, 0));
                    break;
                }
                case "headband":
                    Add(head, Solid.Ring(.098f, .115f), m, V(0, .04f, 0), V(-12, 0, 0), V(1, .4f, 1.05f));
                    Add(head, Solid.Ball(.025f), Mat(o.HatBand, .3f, .6f), V(.075f, .05f, -.07f));
                    break;
                case "eyeshade":
                    Add(head, Solid.Ring(.098f, .112f), Mat("1a1a1a", .5f), V(0, .04f, 0), V(-10, 0, 0), V(1, .4f, 1.05f));
                    Add(head, Solid.Cyl(.1f, .1f, .008f, 24), Tagged("hat", o.HatColor, .4f), V(0, .038f, -.11f), V(18, 0, 0), V(1, 1, .75f));
                    break;
                case "fire_helmet":
                {
                    var h = Node(head, V(0, .07f, 0));
                    Add(h, Solid.Ball(.12f, .16f, true), m, default, V(-6, 0, 0), V(1, 1, 1.15f));
                    Add(h, Solid.Cyl(.17f, .17f, .014f, 30), m, V(0, -.005f, .07f), V(-10, 0, 0), V(1, 1, 1.5f));        // the long back brim
                    Add(h, Solid.Box(.012f, .04f, .24f), Own(-.25f, .4f), V(0, .085f, 0));                                 // the comb
                    Add(h, Solid.Box(.075f, .08f, .012f), Mat(o.HatBand, .35f, .7f), V(0, .05f, -.135f), V(-25, 0, 0));   // the front shield
                    break;
                }
                default: throw new ArgumentException($"unknown hat \"{o.Hat}\"");
            }
        }

        void Extra(string[] e, float tTop, float depth, float front)
        {
            float neck = head.Pos.y - .19f;
            switch (e[0])
            {
                case "scarf":
                    Add(chest, Solid.Ring(.06f, .11f), Mat(e[1], .95f, 0, "knit"), V(0, neck + .03f, 0), V(-6, 0, 0), V(1, .8f, .95f));
                    Add(chest, Solid.Box(.06f, .22f, .018f), Mat(e[1], .95f, 0, "knit"), V(.06f, neck - .1f, front - .012f), V(-10, 0, 8));   // an end hanging down
                    break;
                case "stole": Add(chest, Solid.Ring(.09f, .2f), Mat(e[1], 1), V(0, neck, 0), V(-6, 0, 0), V(1.05f, .9f, .72f)); break;
                case "wrap": Add(chest, Solid.Ring(.1f, .19f), Mat(e[1], .9f), V(0, neck - .06f, .02f), V(-12, 0, 0), V(1.08f, .8f, .7f)); break;
                case "handbag":
                    Add(arm[-1][1], Solid.Box(.05f, .11f, .16f), Mat(e[1], .45f), V(-.045f, -.2f, 0));
                    Add(arm[-1][1], Solid.Ring(.035f, .045f), Mat("c9a85a", .35f, .6f), V(-.045f, -.14f, 0), V(0, 0, 90));
                    break;
                case "pearls": Add(chest, Solid.Ring(.065f, .075f), Mat("f2efe6", .25f), V(0, neck - .02f, -.01f), V(-25, 0, 0)); break;
                case "star": Add(chest, Solid.Box(.055f, .06f, .014f), Mat("ead27a", .25f, .85f), V(-.11f, neck - .1f, front + .006f), V(-12, 0, 45)); break;
                case "sam_browne":
                {
                    var leather = Mat("4a2a14", .45f);
                    Add(chest, Solid.Box(.04f, .62f, .016f), leather, V(0, .26f, -tTop * depth - .006f), V(-8, 0, 36));
                    Add(chest, Solid.Box(.04f, .62f, .016f), leather, V(0, .26f, tTop * depth + .01f), V(8, 0, 36));
                    Add(chest, Solid.Cyl(.2f, .2f, .06f), leather, V(0, .03f, 0), default, V(1, 1, depth * 1.12f));
                    Add(chest, Solid.Box(.05f, .05f, .014f), Mat("d9b04a", .3f, .75f), V(0, .03f, -.2f * depth * 1.12f - .008f));
                    break;
                }
                case "holster":
                {
                    var j = Node(hips, V(.2f, .02f, .04f));
                    Add(j, Solid.Box(.05f, .17f, .09f), Mat("4a2a14", .45f), V(0, -.06f, 0), V(0, 0, 8));
                    Add(j, Solid.Box(.03f, .05f, .06f), Mat("1a1a1c", .35f, .5f), V(0, .03f, 0));   // the butt of the revolver
                    break;
                }
                case "nightstick":
                {
                    var j = Node(hips, V(-.21f, 0, .02f));
                    Add(j, Solid.Cyl(.018f, .018f, .5f), Mat("3a2412", .35f), V(0, -.2f, 0), V(8, 0, -6));
                    Add(j, Solid.Ring(.012f, .022f), Mat("1a1a1a", .5f));
                    break;
                }
                default: throw new ArgumentException($"unknown extra \"{e[0]}\"");
            }
        }

        /// <summary>The .45 in the right hand, along the arm; shown only in the aim poses.</summary>
        void Pistol()
        {
            var metal = Mat("212226", .35f, .6f);
            pistol = Node(arm[1][2], V(0, -.07f, 0));
            Add(pistol, Solid.Box(.034f, .11f, .045f), Mat("3a2418", .5f), V(0, -.01f, 0));   // the grip in the fist
            Add(pistol, Solid.Box(.032f, .21f, .05f), metal, V(0, -.1f, -.02f));              // slide and barrel along the arm
            Add(pistol, Solid.Ball(.008f), Mat("d8d0b8", .4f), V(0, -.205f, -.03f));          // the muzzle catching the light
            pistol.Visible = false;
        }

        /// <summary>The Thompson: walnut stock and grip, the receiver, the finned barrel, the drum; shown only in the tommy poses.</summary>
        void Thompson()
        {
            var metal = Mat("1d1e22", .35f, .65f);
            var wood = Mat("6a3d1f", .5f);
            tommy = Node(chest, V(.06f, .12f, -.1f));
            Add(tommy, Solid.Box(.05f, .06f, .3f), metal, V(0, 0, -.1f));                                   // the receiver
            Add(tommy, Solid.Cyl(.02f, .02f, .3f), metal, V(0, 0, -.38f), V(90, 0, 0));                      // the barrel
            Add(tommy, Solid.Cyl(.028f, .028f, .14f), Mat("2a2b30", .5f, .5f), V(0, 0, -.32f), V(90, 0, 0)); // the fins
            Add(tommy, Solid.Cyl(.085f, .085f, .05f), metal, V(0, -.06f, -.06f), V(0, 0, 90));               // the drum
            Add(tommy, Solid.Box(.04f, .09f, .05f), wood, V(0, -.06f, -.24f));                               // the fore-grip
            Add(tommy, Solid.Box(.045f, .07f, .22f), wood, V(0, -.02f, .14f));                               // the stock
            tommy.Visible = false;
        }

        // ------------------------------------------------------------------ posing

        /// <summary>Faces the game's angle (0 east, clockwise on screen): forward (-Z) to (cos, 0, sin).</summary>
        public void Face(float facing) => Root.Rot.y = -(facing + Mathf.PI * .5f) * Mathf.Rad2Deg;

        /// <summary>
        /// A sheet's column: kind "" (0 standing, 1 to 8 walking, 9 seated), "aim" / "tommy" (0 standing, 1 to 8 walking with the
        /// gun), "down" (lying on the ground; face it -90 degrees afterwards, as bake.gd does).
        /// </summary>
        public void Pose(string kind, int c)
        {
            const int Walk = 8;
            Root.Rot = Vector3.zero;   // stand_up
            Root.Pos = Vector3.zero;
            bool walking = c >= 1 && c <= Walk, skirted = o.Woman;
            float ph = walking ? Mathf.PI * 2 * (c - 1) / Walk : 0, w = walking ? 1 : 0;
            foreach (int side in Sides)
            {
                float p = ph + (side == 1 ? 0 : Mathf.PI), swing = Mathf.Sin(p) * 23 * w * (skirted ? .75f : 1), lift = Mathf.Max(0, -Mathf.Cos(p)) * w;
                leg[side][0].Rot = V(swing, 0, walking ? 0 : (skirted ? 1 : 4) * side);
                leg[side][1].Rot = V(walking ? -(8 + lift * 34) : -3, 0, 0);
                leg[side][2].Rot = V(swing * -.4f, 0, 0);
            }
            hips.Pos = V(0, hipY - Mathf.Abs(Mathf.Sin(ph)) * .025f * w, 0);
            hips.Rot = Vector3.zero;
            chest.Rot = V(4, Mathf.Sin(ph) * 7 * w, 0);
            skirt.Scale = Vector3.one;
            skirt.Rot = V(0, Mathf.Sin(ph) * -5 * w, skirted ? Mathf.Sin(ph) * 2 * w : 0);
            head.Rot = V(0, -chest.Rot.y * .6f, 0);
            foreach (int side in Sides)
            {
                float swing = Mathf.Sin(ph + (side == 1 ? Mathf.PI : 0)) * 22 * w;
                arm[side][0].Rot = V(swing, 0, (walking ? 4 : 6) * side);
                arm[side][1].Rot = V(18 + Mathf.Max(0, swing) * .7f, 0, 0);
            }
            if (o.Has("handbag"))
            {
                arm[-1][0].Rot = V(-4, 0, -10);   // the bag held in the crook of the arm
                arm[-1][1].Rot = V(55, 0, 0);
            }
            if (pistol != null) pistol.Visible = kind == "aim";
            if (tommy != null) tommy.Visible = kind == "tommy";
            switch (kind)
            {
                case "":
                    if (c == 9) Sit();
                    break;
                case "aim":
                    // the right arm straight out at the target, the body turned in behind it; yawed back against the chest's turn,
                    // so the arm runs along the facing (the shot's line)
                    chest.Rot.y = -14 + chest.Rot.y * .3f;
                    head.Rot.y = 12;
                    arm[1][0].Rot = V(88, -chest.Rot.y, 0);
                    arm[1][1].Rot = V(4, 0, 0);
                    arm[-1][0].Rot = V(-6 + Mathf.Sin(ph) * 8 * w, 0, -8);
                    arm[-1][1].Rot = V(30, 0, 0);
                    break;
                case "tommy":
                    // held at the hip, both hands on it, the muzzle along the facing
                    chest.Rot.y = Mathf.Sin(ph) * 2;
                    head.Rot.y = 0;
                    arm[1][0].Rot = V(28, 0, 4);
                    arm[1][1].Rot = V(62, 0, 0);
                    arm[-1][0].Rot = V(55, 0, -12);
                    arm[-1][1].Rot = V(38, 25, 0);
                    break;
                case "down":
                    Lie();
                    break;
                default: throw new ArgumentException($"unknown pose kind \"{kind}\"");
            }
        }

        /// <summary>Seated on a chair: the hips at the chair (the cell's centre), the thighs forward, the shins down.</summary>
        void Sit()
        {
            hips.Pos = V(0, .47f, 0);
            chest.Rot = V(-3, 0, 0);
            head.Rot = V(4, 0, 0);
            foreach (int side in Sides)
            {
                leg[side][0].Rot = V(86, 0, 5 * side);
                leg[side][1].Rot = V(-88, 0, 0);
                leg[side][2].Rot = Vector3.zero;
                arm[side][0].Rot = V(26, 0, 8 * side);
                arm[side][1].Rot = V(48, 0, 0);
            }
            // the coat's or the dress's skirt over the lap; a long one folds over the knees
            skirt.Rot = V(74, 0, 0);
            skirt.Scale = V(1, o.Length > .5f ? o.Woman ? .72f : .55f : .9f, 1);
        }

        /// <summary>Lying on the ground, a little twisted, an arm flung out (bake.gd's _lie).</summary>
        void Lie()
        {
            Root.Rot = V(-90, 0, 0);
            Root.Pos = V(0, .14f, .88f);
            foreach (int side in Sides)
            {
                leg[side][0].Rot = V(4, 0, 8 * side);
                leg[side][1].Rot = V(side == 1 ? -10 : -35, 0, 0);
                arm[side][0].Rot = V(10, 0, (side == 1 ? 70 : 25) * side);
                arm[side][1].Rot = V(30, 0, 0);
            }
            head.Rot = V(0, 25, 0);
            chest.Rot = V(0, 0, 4);
        }

        /// <summary>Every visible shape with its place in the world, for the current pose.</summary>
        public List<(RigJoint part, Matrix4x4 at)> Parts()
        {
            var all = new List<(RigJoint, Matrix4x4)>();
            void Walk(RigJoint j, Matrix4x4 parent)
            {
                if (!j.Visible) return;
                var m = parent * j.Local;
                if (j.Mesh != null) all.Add((j, m));
                foreach (var c in j.Children) Walk(c, m);
            }
            Walk(Root, Matrix4x4.identity);
            return all;
        }
    }
}
