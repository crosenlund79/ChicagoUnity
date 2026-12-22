using System;
using System.Collections.Generic;
using UnityEngine;

namespace Chicago.Characters
{
    /// <summary>The built-in cuts. Numbers are FigureRig's wherever it has the garment; what it never drew (the body under the clothes, skirts, braces, night things) is new.</summary>
    sealed partial class Tailor
    {
        static Mesh Cyl(float top, float bottom, float h, int segs = 22) => Characters.Solid.Cyl(top, bottom, h, segs);
        static Mesh Ball(float r, float h = -1, bool half = false) => Characters.Solid.Ball(r, h, half);
        static Mesh Cap(float r, float h) => Characters.Solid.Cap(r, h);
        static Mesh Ring(float inner, float outer) => Characters.Solid.Ring(inner, outer);
        static Mesh Box(float x, float y, float z) => Characters.Solid.Box(x, y, z);

        void Sew(Cut cut)
        {
            switch (cut)
            {
                case Cut.None: break;
                case Cut.Body: Body(); break;
                case Cut.Head: Head(); break;
                case >= Cut.HairShort and <= Cut.HairBun: Hair(cut); break;
                case Cut.Moustache: Moustache(); break;
                case Cut.Beard:
                    OnHead("beard", Region.None, C("hair", .06f, .9f), BodyShape.HeadPatch("beard", m.Woman, 1.06f, -1.5f, 1.5f,
                        a => (Mathf.Lerp(-.046f, .012f, Mathf.SmoothStep(0, 1, (Mathf.Abs(a) - .4f) / 1f)), BodyShape.Chin), (a, _) => .009f * Mathf.Clamp01((1.5f - Mathf.Abs(a)) / .2f), false, 14, 24));
                    Moustache();
                    break;
                case Cut.UnionSuit: UnionSuit(); break;
                case Cut.Slip: Slip(); break;
                case Cut.Socks:
                    foreach (int side in Sides) Add(Shin(side), "sock", Region.Ankles, Cyl(m.Shin * .92f, m.Shin * .84f, .17f), C("cloth"), V(0, -m.LowerLeg + .075f, 0));
                    Toes(C("cloth"));
                    break;
                case Cut.Stockings:
                    Legs(C("cloth"), m.Thigh, m.Shin);
                    foreach (int side in Sides) Add(Shin(side), "seam", Region.Shins, Box(.005f, m.LowerLeg * .9f, .005f), C("cloth", .35f, .7f), V(0, -m.LowerLeg * .5f, m.Shin * .98f));
                    Toes(C("cloth"));
                    break;
                case Cut.Shirt: Shirt(); break;
                case Cut.Trousers: Trousers(true); break;
                case Cut.PyjamaTrousers: Trousers(false); break;
                case Cut.Skirt: Skirt(); break;
                case Cut.Dress: Dress(); break;
                case Cut.Tie:
                    // the knot, what a jacket's opening shows, and the rest of it on a shirt front
                    Stick("knot", Region.Front, C("cloth", .08f, .55f, 0, true), Ball(.0145f, .026f), 0, m.Neck - .012f, .006f);
                    Lay("tie", Region.Front, C("cloth"), m.Shape.PatchX("tie", Open, m.Neck - .014f, y => Tie(y), .0065f, false, 12, 4));
                    Lay("tie below", Region.Torso, C("cloth"), m.Shape.PatchX("tie below", .05f, Open + .004f, y => Tie(y), .0065f, false, 12, 4));
                    break;
                case Cut.BowTie:
                    foreach (int side in Sides)
                        Lay("bow", Region.Front, C("cloth"), m.Shape.PatchX("bow" + side, m.Neck - .034f, m.Neck + .004f, y =>
                        {
                            float mid = Mathf.Abs(y - m.Neck + .015f) / .019f, inner = .006f, outer = Mathf.Lerp(.05f, .044f, mid);
                            return (inner * side, Mathf.Lerp(outer, Mathf.Max(inner, outer * (1.35f - mid)), Mathf.Clamp01(mid * 2 - 1)) * side);
                        }, .012f, false, 8, 4));
                    Stick("knot", Region.Front, C("cloth", .12f, .5f), Ball(.0095f, .022f), 0, m.Neck - .015f, .012f);
                    break;
                case Cut.Waistcoat: Waistcoat(); break;
                case Cut.Jacket: Jacket(); break;
                case Cut.Cardigan: Cardigan(); break;
                case Cut.LongCoat: LongCoat(); break;
                case Cut.Robe: Robe(); break;
                case >= Cut.Oxfords and <= Cut.Slippers: foreach (int side in Sides) Shoe(cut, side); break;
                case Cut.Gloves: foreach (int side in Sides) HandOf(side, C("cloth")); break;
                case Cut.LongGloves:
                    foreach (int side in Sides)
                    {
                        HandOf(side, C("cloth"));
                        Add(Forearm(side), "glove", Region.Forearms, Cap(m.Arm * .9f, Measures.Forearm * .9f), C("cloth"), V(0, -Measures.Forearm * .58f, 0));
                    }
                    break;
                case >= Cut.Fedora and <= Cut.Headband: Hat(cut); break;
                case Cut.Spectacles: Glasses(false); break;
                case Cut.DarkGlasses: Glasses(true); break;
                default: if (!Under(cut)) Extra(cut); break;
            }
        }

        // ------------------------------------------------------------------ the person

        /// <summary>The body under everything: skin where a bodice leaves it bare, and from under the arms to the hips a dressmaker's form, seams and all.</summary>
        void Body()
        {
            Cloth skin = C("skin"), form = C("form"), seam = C("form", .16f, .9f);
            Lay("form", Region.Torso, form, m.Shape.Patch("form", -.06f, Bodice, _ => (-Mathf.PI, Mathf.PI), 0, 16, 36));
            foreach (bool back in new[] { false, true })
                Lay("form's seam", Region.Torso, seam, m.Shape.PatchX("form's seam", -.03f, Bodice - .002f, _ => (-.002f, .002f), .0006f, back, 12, 1));
            Lay("chest", Region.Shoulders, skin, m.Shape.Patch("chest", Bodice, m.Neck + .011f, _ => (-Mathf.PI, Mathf.PI), -.0015f, 12, 36));
            Across("shoulders", skin, 0);
            Seat(form, .96f);
            Hips(form, 1.03f, -.085f);
            Add(FigureJoint.Chest, "neck", Region.None, Cyl(.047f, .054f, .13f), skin, V(0, m.Neck + .045f, .004f));
            Legs(skin, m.BareThigh, m.BareShin);
            foreach (int side in Sides)
            {
                Sleeve(side, skin, m.BareArm, true, true);
                HandOf(side, skin);
                Add(Foot(side), "foot", Region.Feet, Ball(.042f, .05f), skin, V(0, -.035f, -.055f), default, V(.95f, 1, 2.1f));
            }
        }

        /// <summary>Something small on the face, sunk in or standing out.</summary>
        void Feature(string name, Cloth cloth, Mesh mesh, float a, float y, float off, Vector3? scale = null) =>
            Put(On(FigureJoint.Head), name, Region.None, mesh, cloth, BodyShape.HeadAt(a, y, off, m.Woman, s.size), Quaternion.Euler(0, a * Mathf.Rad2Deg, 0), scale ?? Vector3.one);

        /// <summary>A line on the face: from one angle to another, its middle and half its height at each.</summary>
        void Line(string name, Cloth cloth, float from, float to, float off, Func<float, (float y, float half)> at) =>
            OnHead(name, Region.None, cloth, BodyShape.HeadPatch(name, m.Woman, s.size, from, to, a => { var (y, h) = at(a); return (y + h, y - h); }, (_, _) => off, false, 2, 10));

        void Head()
        {
            Cloth skin = C("skin");
            // size: a broader or a finer jaw; U012: and the person's own jaw, nose, ears and brow on top of it
            var d = who.Definition;
            float jaw = Mathf.Round(s.size * d.jaw * 50f) / 50f, nose = d.nose, along = d.noseLength, ears = d.ears, brow = d.brow * .006f;
            OnHead("head", Region.None, skin, BodyShape.Head(m.Woman, jaw));
            Add(FigureJoint.Head, "nose", Region.None, Ball(m.Woman ? .0125f : .0145f, .052f), skin, V(0, -.008f, -.102f), V(14, 0, 0), V(nose, nose, 1.1f * along));
            Add(FigureJoint.Head, "nose tip", Region.None, Ball(m.Woman ? .0135f : .017f, m.Woman ? .02f : .024f), skin, V(0, -.027f, -.102f - .007f * along), default, V(nose, nose, nose * along));
            foreach (int side in Sides)
            {
                Add(FigureJoint.Head, "ear", Region.None, Ball(.022f, .05f), skin, V(.094f * side, -.008f, .01f), V(0, 14 * side, 0), V(.5f * ears, ears, .95f * ears));
                // a face, which nobody sees from straight above
                Feature("eye", Fixed("e9e4da", .4f), Ball(.0135f, .0145f), .39f * side, .006f, -.004f, V(1.1f, 1, .6f));
                Feature("iris", Fixed("3a2c20", .3f), Ball(.0062f), .385f * side, .0055f, .0026f, V(1, 1, .45f));
                Line("lid" + side, C("skin", .22f, .7f), .25f * side, .55f * side, .0044f, a => (.0125f - Mathf.Pow((Mathf.Abs(a) - .4f) / .15f, 2) * .0045f, m.Woman ? .0022f : .0016f));
                Line("brow" + side, C("hair", .15f, .8f), .2f * side, .6f * side, .0035f, a =>
                {
                    float k = (Mathf.Abs(a) - .2f) / .4f;
                    return m.Woman ? (brow + .0325f + .0045f * Mathf.Sin(Mathf.PI * Mathf.Min(1, k * .95f)) - .002f * k, .0016f * (1.2f - k)) : (brow + .0295f + .0025f * Mathf.Sin(Mathf.PI * k) - .0015f * k, .0034f * (1.15f - k * .6f));
                });
            }
            if (m.Woman) Line("lips", Fixed("9b3434", .4f), -.2f, .2f, .0022f, a => (-.0595f + Mathf.Abs(a) * .006f, .0066f * Mathf.Sqrt(Mathf.Max(.01f, 1 - a * a / .04f))));
            else Line("mouth", C("skin", .4f, .7f), -.24f, .24f, .0012f, a => (-.0595f - a * a * .03f, .0019f));
        }

        void Moustache() => Line("moustache", C("hair", 0, .7f), -.34f, .34f, .0075f, a => (-.0445f - Mathf.Abs(a) * .012f, .0065f * (1.15f - Mathf.Abs(a) * 2)));

        static float Step(float a, float from, float to) => Mathf.SmoothStep(0, 1, (Mathf.Abs(a) - from) / (to - from));

        void Hair(Cut cut)
        {
            var hair = C("hair");
            // a cap on the skull itself: how far down it comes at each angle from the front, and how thick it is
            void OnSkull(string name, Func<float, float> line, Func<float, float, float> thick) =>
                OnHead(name, Region.HairTop, hair, BodyShape.HeadPatch("hair " + cut, m.Woman, 1, -Mathf.PI, Mathf.PI, a => (BodyShape.Crown, line(a)), thick, true, 22, 44));
            switch (cut)
            {
                case Cut.HairShort:
                    OnSkull("hair", a => .064f - .02f * Step(a, .45f, .95f) - .062f * Step(a, 1.12f, 1.35f) - .04f * Step(a, 1.6f, 2), (a, y) => .0065f + .004f * Mathf.Clamp01(y / .08f));
                    break;
                case Cut.HairSlick:
                    OnSkull("hair", a => .07f - .026f * Step(a, .55f, 1) - .06f * Step(a, 1.14f, 1.36f) - .042f * Step(a, 1.6f, 2), (a, y) => .006f + .005f * Mathf.Clamp01(y / .08f) * (1 - Step(a, .2f, 1.4f) * .5f));
                    Line("parting", C("hair", .45f, .35f), -.52f, -.4f, .0118f, _ => (.0875f, .017f));
                    break;
                case Cut.HairBald:
                    OnHead("fringe", Region.None, hair, BodyShape.HeadPatch("hair " + cut, false, 1, 1.3f, Mathf.PI * 2 - 1.3f, a =>
                    {
                        float b = Mathf.PI - Mathf.Abs(a - Mathf.PI);   // from the front, on either side
                        return (.034f - .02f * (1 - Step(b, 1.3f, 1.7f)), -.018f - .04f * Step(b, 1.5f, 2));
                    }, (_, _) => .0065f, true, 8, 30));
                    break;
                case Cut.HairBob:
                    OnSkull("bob", a => .044f - .128f * Step(a, .72f, .9f), (a, y) => .009f + .014f * Step(a, .7f, 1.2f) + .004f * Mathf.Clamp01(-y / .06f));
                    break;
                case Cut.HairWaves:
                    OnSkull("hair", a => .062f - .028f * Step(a, .5f, .85f) - .092f * Step(a, .86f, 1.08f) - .014f * Step(a, 1.6f, 2.4f),
                        (a, y) => .011f + .008f * Step(a, .8f, 1.3f) + .0034f * Mathf.Sin(y * 135 + Mathf.Abs(a) * 2.2f));
                    break;
                case Cut.HairBun:
                    OnSkull("hair", a => .064f - .024f * Step(a, .5f, .95f) - .05f * Step(a, 1.02f, 1.3f) - .04f * Step(a, 1.7f, 2.3f), (a, y) => .0075f + .004f * Mathf.Clamp01(y / .08f));
                    Add(FigureJoint.Head, "bun", Region.None, Ball(.046f, .08f), hair, V(0, .012f, .118f));
                    Add(FigureJoint.Head, "bun's twist", Region.None, Ring(.02f, .036f), C("hair", .18f, .5f), V(0, .012f, .15f), V(90, 0, 0), V(1, .6f, 1));
                    break;
            }
        }

        // ------------------------------------------------------------------ the shapes garments share

        /// <summary>The trunk: a tapered oval, broader in the shoulders, round to the neck; a belly on a heavy man.</summary>
        void Trunk(Cloth cloth, float ease) => Lay("trunk", Region.Torso, cloth, m.Shape.Trunk(ease));

        /// <summary>From the waistband to the fork, wide enough for both thighs.</summary>
        void Seat(Cloth cloth, float k)
        {
            float w = Mathf.Max(m.TrunkBottom, m.HipX + m.ThighTop * .96f) * k, d = m.TrunkBottom * m.Depth * 1.05f * k;
            var rings = new[] { V(.03f, m.TrunkBottom * 1.005f * k, d), V(-.03f, Mathf.Lerp(m.TrunkBottom, w, .7f), d * .98f), V(-.09f, w, Mathf.Lerp(d, m.ThighTop, .6f)), V(-.14f, w * .9f, m.ThighTop * .92f), V(-.175f, w * .5f, m.ThighTop * .6f), V(-.185f, .001f, .001f) };
            Put(On(FigureJoint.Hips), "seat", Region.Seat, BodyShape.Loft("seat", rings), cloth, Vector3.zero, Quaternion.identity, Vector3.one);
        }

        void Yoke(Cloth cloth) =>
            Across("yoke", cloth, 0);

        /// <summary>Over both shoulders, sloping a little from the neck.</summary>
        void Across(string name, Cloth cloth, float ease, Region region = Region.Shoulders)
        {
            float r = (m.Woman ? .058f : .075f) + ease;
            foreach (int side in Sides)
            {
                Vector3 inner = V(.035f * side, m.Neck - .022f, 0), outer = V((m.ShoulderWidth * .5f + .02f - r) * side, m.Neck - .042f, 0);
                Put(On(FigureJoint.Chest), name, region, Characters.Solid.Limb(r * .96f, r * .92f, (outer - inner).magnitude + r * .94f), cloth, (inner + outer) * .5f, Quaternion.FromToRotation(Vector3.up, inner - outer), V(1, 1, .86f));
            }
        }

        void Sleeve(int side, Cloth cloth, float r, bool upper, bool lower)
        {
            if (upper) Add(UpperArm(side), "upper arm", Region.UpperArms, Cap(r, Measures.UpperArm + r), cloth, V(0, -Measures.UpperArm * .5f, 0));
            if (lower) Add(Forearm(side), "forearm", Region.Forearms, Cap(r * .88f, Measures.Forearm + r * .88f), cloth, V(0, -Measures.Forearm * .5f, 0));
        }

        void Legs(Cloth cloth, float thigh, float shin)
        {
            foreach (int side in Sides)
            {
                Add(Thigh(side), "thigh", Region.Thighs, Characters.Solid.Limb(thigh * 1.16f, thigh * .93f, m.UpperLeg + thigh * .4f), cloth, V(0, -m.UpperLeg * .5f - thigh * .3f, 0));   // from the hip down: above it is the seat
                Add(Shin(side), "shin", Region.Shins, Characters.Solid.Limb(shin * 1.04f, shin * .9f, m.LowerLeg + shin), cloth, V(0, -m.LowerLeg * .5f, 0));
            }
        }

        /// <summary>The foot of a stocking or a sock.</summary>
        void Toes(Cloth cloth)
        {
            foreach (int side in Sides)
            {
                Add(Foot(side), "foot", Region.Feet, Ball(.0428f, .051f), cloth, V(0, -.035f, -.055f), default, V(.96f, 1, 2.1f));
                Add(Foot(side), "ankle", Region.Feet, Ball(m.Shin * (m.Woman ? .93f : .86f), .075f), cloth, V(0, -.008f, 0));
            }
        }

        /// <summary>A palm and a thumb, a touch bigger than life to read at this size.</summary>
        void HandOf(int side, Cloth cloth)
        {
            Add(Hand(side), "palm", Region.Hands, Ball(.047f, .11f), cloth, V(0, -.06f, 0), default, V(.85f, 1, 1.1f));
            Add(Hand(side), "thumb", Region.Hands, Ball(.018f, .05f), cloth, V(-.035f * side, -.05f, -.03f));
        }

        /// <summary>Where a jacket, a coat or a waistcoat opens over a shirt and tie: its lowest point, and half its width at each height.</summary>
        float Open => m.Neck - .2f;
        float Gap(float y) => .05f * Mathf.Pow(Mathf.Clamp01((y - Open) / (m.Neck - Open)), .85f);

        (float, float) Tie(float y)
        {
            float w = Mathf.Lerp(.027f, .011f, Mathf.Clamp01((y - .08f) / (m.Neck - .1f)));
            if (y < .075f) w *= Mathf.Clamp01((y - .049f) / .026f);   // to a point
            return (-w, w);
        }

        void ShirtFront(Cloth cloth)
        {
            Lay("front", Region.Front, cloth, m.Shape.PatchX("front", Open, m.Neck + .008f, y => (-Gap(y), Gap(y)), .003f));
            Add(FigureJoint.Chest, "collar", Region.Front, Cyl(.056f, .063f, .04f), cloth, V(0, m.Neck + .018f, 0));
            foreach (int side in Sides)
                Lay("collar point", Region.Front, C("cloth", 0, .7f), m.Shape.PatchX("collar point" + side, m.Neck - .036f, m.Neck + .011f, y =>
                {
                    float k = (y - m.Neck + .036f) / .047f;   // from its point up to the neck
                    return (Mathf.Lerp(.03f, .005f, k) * side, Mathf.Lerp(.034f, .052f, k) * side);
                }, .0095f, false, 6, 4));
        }

        /// <summary>Turned back along the opening, with a notch where the collar begins.</summary>
        void Lapels(Cloth cloth, float w, float off = .012f)
        {
            foreach (int side in Sides)
                Lay("lapel", Region.Lapels, cloth, m.Shape.PatchX($"lapel{side} {w}", Open - .004f, m.Neck + .008f, y =>
                {
                    float k = (y - Open) / (m.Neck - Open);
                    float wide = k < .66f ? Mathf.Lerp(.004f, w, k / .66f) : Mathf.Lerp(w * .72f, w * .5f, (k - .66f) / .34f);
                    return ((Gap(y) - .003f) * side, (Gap(y) + wide) * side);
                }, off, false, 24, 4));
            Neckband(cloth, off);
        }

        /// <summary>The edges of a closed front, over the tie's end.</summary>
        void Closed(Cloth cloth)
        {
            foreach (int side in Sides)
                Lay("front edge", Region.Torso, cloth, m.Shape.PatchX("front edge" + side, Open - .02f, Open + .12f, y => ((Gap(y) - (y < Open ? .001f : 0)) * side, (Gap(y) + .04f) * side), .0105f, false, 18, 4));
        }

        /// <summary>A collar round the back of the neck, from one side of the opening to the other.</summary>
        void Neckband(Cloth cloth, float off, float from = .05f) =>
            Lay("collar behind", Region.Lapels, cloth, m.Shape.Patch($"collar behind {from}", m.Neck - .028f, m.Neck + .011f, y => (m.Shape.Angle(from, y), Mathf.PI * 2 - m.Shape.Angle(from, y)), off, 6, 26));

        /// <summary>A line down the trunk: an opening, a seam.</summary>
        void Seam(string name, Cloth cloth, float x, float from, float to, float off = .0025f) =>
            Lay(name, Region.Torso, cloth, m.Shape.PatchX($"{name} {x}", from, to, _ => (x - .004f, x + .004f), off, false, 14, 1));

        void SideSeams(Cloth cloth)
        {
            foreach (int side in Sides)
                Lay("side seam", Region.Torso, cloth, m.Shape.Patch("side seam" + side, -.03f, m.Neck - .12f, _ => (Mathf.PI * .5f * side - .025f, Mathf.PI * .5f * side + .025f), .0015f, 10, 1));
        }

        // ------------------------------------------------------------------ next to the skin

        void UnionSuit()
        {
            var cloth = C("cloth");
            Trunk(cloth, 0);
            Yoke(cloth);
            Seat(cloth, .98f);
            foreach (int side in Sides)
            {
                Add(UpperArm(side), "sleeve", Region.UpperArms, Cyl(m.Arm * .95f, m.Arm * .95f, .17f), cloth, V(0, -.07f, 0));
                Add(Thigh(side), "thigh", Region.Thighs, Characters.Solid.Limb(m.BareThigh * 1.2f, m.BareThigh, m.UpperLeg + m.BareThigh * .4f), cloth, V(0, -m.UpperLeg * .5f - m.BareThigh * .3f, 0));
            }
            for (int i = 0; i < 4; i++) Stick("button", Region.Torso, C("cloth", .3f, .5f), Ball(.009f, .018f), 0, .1f + i * .09f, .001f);
        }

        void Slip()
        {
            var cloth = C("cloth");
            var edge = item.Channel("trim") != null ? C("trim") : C("cloth", .12f, .6f);
            OnStraps(cloth, edge, .016f, .0015f, Region.Braces, s.vNeck);
            Seat(cloth, .98f);
            Hips(cloth, 1.06f, -.08f);
            Hang(-.01f, -.01f, m.TrunkBottom * 1.01f, m.TrunkBottom * 1.35f, m.Depth * 1.15f, s.length, cloth, edge, s.vNeck ? .045f : .02f, null);
        }

        /// <summary>Over both shoulders, front and back; from the waistband, crossing behind, or only as high as a slip needs.</summary>
        void Straps(Cloth cloth, float width, float spread = .075f, float behind = .06f, bool toWaist = false, Region region = Region.Braces)
        {
            foreach (int side in Sides)
            {
                var line = new List<(Vector3, Vector3)>();
                float low = m.Neck - .1f, off = (toWaist ? .004f : .007f) + (side > 0 ? .0015f : 0);
                void Point(float x, float y, bool back)
                {
                    float a = m.Shape.Angle(x, y);
                    if (back) a = Mathf.PI - a;
                    line.Add((m.Shape.TrunkAt(a, y, off), m.Shape.TrunkNormal(a, y)));
                }
                if (toWaist) for (int i = 0; i < 6; i++) Point(spread * side, Mathf.Lerp(.01f, low, i / 6f), false);
                for (int i = 0; i <= 12; i++) line.Add(m.Shape.Over(Mathf.Lerp(spread, behind, i / 12f) * side, Mathf.Lerp(-90, 90, i / 12f), off));
                if (toWaist) for (int i = 5; i >= 0; i--) Point(Mathf.Lerp(-.045f, behind, i / 6f) * side, Mathf.Lerp(.01f, low, i / 6f), true);
                int first = worn.Parts.Count;
                Strap(FigureJoint.Chest, "strap", region, cloth, width, .004f, line);
                if (!toWaist)
                    for (int i = first; i < worn.Parts.Count; i++) worn.Parts[i].In = worn.Parts[i].Transform.localRotation * Vector3.back * .0105f;
            }
        }

        // ------------------------------------------------------------------ shirt, trousers, skirt, dress

        void Shirt()
        {
            Cloth cloth = C("cloth"), cuff = C("cloth", 0, .9f);
            Trunk(cloth, 0);
            Yoke(cloth);
            foreach (int side in Sides)
            {
                switch (s.sleeves)
                {
                    case Sleeves.Long:
                        Sleeve(side, cloth, m.Arm, true, true);
                        if (!m.Woman) Add(Forearm(side), "cuff edge", Region.Forearms, Cyl(m.Arm * .92f, m.Arm * .98f, .03f), cuff, V(0, -.235f, 0));
                        Add(Hand(side), "cuff", Region.Cuffs, Cyl(m.Arm * .72f, m.Arm * .78f, .035f), cloth);
                        break;
                    case Sleeves.Rolled:
                        Sleeve(side, cloth, m.Arm, true, false);
                        Add(Forearm(side), "roll", Region.Forearms, Cyl(m.Arm * 1.06f, m.Arm * 1.1f, .05f), cuff, V(0, -.035f, 0));
                        Add(Forearm(side), "roll edge", Region.Forearms, Cyl(m.Arm * 1.1f, m.Arm * 1.02f, .016f), C("cloth", .14f, .9f), V(0, -.066f, 0));
                        break;
                    case Sleeves.Short:
                        Add(UpperArm(side), "sleeve", Region.UpperArms, Cyl(m.Arm * 1.04f, m.Arm * 1.2f, .17f), cloth, V(0, -.08f, 0));
                        Add(UpperArm(side), "shoulder", Region.UpperArms, Ball(m.Arm * 1.04f), cloth);
                        Add(UpperArm(side), "sleeve edge", Region.UpperArms, Cyl(m.Arm * 1.22f, m.Arm * 1.22f, .014f), C("cloth", .15f, .9f), V(0, -.16f, 0));
                        break;
                }
            }
            if (s.collar != Collar.Plain) ShirtFront(cloth);
            for (int i = 0; i < 4; i++)
            {
                float y = .06f + i * .08f;
                Stick("button", Region.Torso, C("buttons"), Ball(.008f, .016f), 0, y, .001f);
            }
        }

        void Trousers(bool dress)
        {
            var cloth = C("cloth");
            Cloth crease = C("cloth", .18f, .9f);
            Legs(cloth, m.Thigh, m.Shin);
            foreach (int side in Sides)
            {
                if (!dress) continue;
                Add(Shin(side), "turn-up", Region.Shins, Cyl(m.Shin * 1.18f, m.Shin * 1.25f, .045f), C("cloth", .12f, .9f), V(0, -m.LowerLeg + .035f, 0));
                Add(Thigh(side), "crease", Region.Thighs, Box(.008f, m.HipY * .42f, .008f), crease, V(0, -m.HipY * .25f, -m.Thigh * .97f));
                Add(Shin(side), "crease", Region.Shins, Box(.008f, m.HipY * .38f, .008f), crease, V(0, -m.HipY * .23f, -m.Shin * .97f));
            }
            Seat(cloth, 1.02f);
            if (s.belt)
            {
                Lay("belt", Region.Belt, C("belt"), m.Shape.Band("belt", -.016f, .024f, .0075f));
                Stick("buckle", Region.Belt, Fitting("buckle", "b59a5a", .35f, .6f), Box(.036f, .032f, .006f), 0, .004f, .009f);
            }
            else Lay("waistband", Region.Belt, C("cloth", .1f, .9f), m.Shape.Band("waistband", -.016f, .02f, .0068f));
        }

        float Flare => s.flare > 0 ? s.flare : .2f + s.length * .12f;

        void Skirt()
        {
            Cloth cloth = C("cloth");
            var d = Hang(0, -.01f, m.TrunkBottom * 1.04f, Flare, .78f, s.length, cloth, C("cloth", .22f, .9f), .018f, C("cloth", .3f, .9f));
            d.Strip(0, true, s.length * .25f, s.length * .98f);
            d.Strip(0, false, .02f, s.length * .98f);
            Lay("waistband", Region.Belt, C("cloth", .25f, .8f), m.Shape.Band("waistband", -.02f, .024f, .0085f));
        }

        /// <summary>A fitted bodice and a skirt flaring to the calf or the floor (the baker's gown), with sleeves if it has them.</summary>
        void Dress()
        {
            var bodice = C("cloth");
            float rough = item.Channel("cloth")?.roughness ?? .5f;
            Trunk(bodice, 0);
            Hang(-.01f, -.01f, m.TrunkBottom * 1.02f, Flare, .8f, s.length, C("cloth", 0, rough - .05f, 0, true), C("cloth", .25f, .5f), .02f, null);
            Lay("waist", Region.Belt, s.belt ? C("trim") : C("cloth", .3f, .5f), m.Shape.Band("waist", -.018f, .022f, .0085f));
            Seam("centre line", C("cloth", .2f, .4f), 0, .03f, m.Neck - .05f, .0015f);
            if (s.sleeves != Sleeves.None)
            {
                Yoke(bodice);
                foreach (int side in Sides)
                    if (s.sleeves == Sleeves.Long)
                    {
                        Sleeve(side, bodice, m.Arm * 1.04f, true, true);
                        Add(Forearm(side), "cuff", Region.Forearms, Cyl(m.Arm * 1f, m.Arm * 1.04f, .03f), C("trim"), V(0, -.235f, 0));
                    }
                    else
                    {
                        Add(UpperArm(side), "sleeve", Region.UpperArms, Cyl(m.Arm * 1.05f, m.Arm * 1.35f, .15f), bodice, V(0, -.07f, 0));
                        Add(UpperArm(side), "shoulder", Region.UpperArms, Ball(m.Arm * 1.05f), bodice);
                        Add(UpperArm(side), "sleeve edge", Region.UpperArms, Cyl(m.Arm * 1.37f, m.Arm * 1.37f, .014f), C("trim"), V(0, -.142f, 0));
                    }
            }
            if (s.collar != Collar.Lapels)   // a gown has none: Plain, an edge of trimming
            {
                Lay("neckline", Region.Front, C("trim"), m.Shape.Band("neckline", m.Neck - .006f, m.Neck + .008f, .0035f));
                return;
            }
            foreach (int side in Sides)
                Lay("collar", Region.Front, C("trim"), m.Shape.PatchX("flat collar" + side, m.Neck - .045f, m.Neck + .011f, y =>
                {
                    float k = Mathf.Clamp01((y - m.Neck + .045f) / .056f);
                    return (Mathf.Lerp(.02f, .002f, k) * side, (.02f + .058f * Mathf.Sin(Mathf.PI * .5f * Mathf.Sqrt(k))) * side);
                }, .006f, false, 12, 6));
            Lay("collar band", Region.Front, C("trim"), m.Shape.Patch("collar band", m.Neck - .03f, m.Neck + .011f, y => (.6f, Mathf.PI * 2 - .6f), .005f, 6, 26));
        }

        // ------------------------------------------------------------------ waistcoat, jacket, coats

        void Waistcoat()
        {
            Cloth cloth = C("cloth"), dark = C("cloth", .3f, .9f), seam = C("cloth", .42f, .9f);
            float off = .0085f, arm = m.Neck - .13f;
            float Reach(float y) => y < arm ? m.Shape.Radius(y) * .999f : Mathf.Lerp(m.Shape.Radius(arm), .1f, Mathf.Sqrt(Mathf.Clamp01((y - arm) / .06f)));
            Lay("waistcoat", Region.Torso, cloth, m.Shape.Band("waistcoat", -.035f, Open, off));
            Lay("back", Region.Torso, dark, m.Shape.PatchX("waistcoat", Open, m.Neck + .004f, y => (-Reach(y), Reach(y)), off, true, 12, 12));
            foreach (int side in Sides)
            {
                Lay("front", Region.Torso, cloth, m.Shape.PatchX("waistcoat front" + side, Open, m.Neck + .004f, y => (Gap(y) * side, Reach(y) * side), off, false, 18, 8));
                Lay("pocket", Region.Torso, dark, m.Shape.PatchX("waistcoat pocket" + side, .115f, .127f, _ => (.045f * side, .1f * side), off + .0015f, false, 1, 4));
            }
            Seam("opening", seam, 0, -.035f, Open, off + .001f);
            foreach (int side in s.doubleBreasted ? Sides : One)
                for (int i = 0; i < (s.doubleBreasted ? 3 : 4); i++) Stick("button", Region.Torso, C("buttons"), Ball(.01f, .02f), s.doubleBreasted ? .038f * side : .012f, .03f + i * (Open - .05f) / (s.doubleBreasted ? 2.3f : 3.4f), off + .002f);
            if (s.doubleBreasted)   // with lapels of its own
                foreach (int side in Sides)
                    Lay("revers", Region.Torso, dark, m.Shape.PatchX("waistcoat revers" + side, Open - .004f, m.Neck - .01f, y =>
                    {
                        float k = (y - Open) / (m.Neck - Open);
                        return (Gap(y) * side, (Gap(y) + .034f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(k * .8f + .12f))) * side);
                    }, off + .0015f, false, 14, 4));
            // what shows of it in a jacket's opening
            Lay("in the opening", Region.Waist, C("cloth", 0, .85f), m.Shape.PatchX("in the opening", Open, Open + .05f, y => (-Gap(y), Gap(y)), off + .0005f, false, 4, 6));
        }

        /// <summary>To the hip: its skirt, lapels on a shirt and tie, buttons, pockets.</summary>
        void Jacket()
        {
            Cloth cloth = C("cloth", "coat"), dark = C("cloth", .3f, .9f), light = C("cloth", .12f, .85f, 0, true), seam = C("cloth", .42f, .9f);
            float rTop = m.TrunkBottom * 1.04f, rBottom = m.TrunkBottom * 1.14f, d = m.Depth * 1.12f, l = s.length;
            Trunk(cloth, 0);
            Yoke(cloth);
            Cuffs(cloth);
            var skirt = Hang(0, -.02f, rTop, rBottom, d, l, cloth, dark, .018f, null, Region.JacketSkirt);
            Lapels(light, l < .22f ? .05f : .062f);
            Closed(cloth);
            Seam("opening", seam, s.doubleBreasted ? .05f : 0, -.03f, Open);
            for (int i = 0; i < (s.doubleBreasted ? 3 : 2); i++)
                foreach (int side in s.doubleBreasted ? Sides : One)
                    Stick("button", Region.Torso, C("cloth", .5f, .4f), Ball(.0125f, .025f), s.doubleBreasted ? .062f * side : .014f, Open - .03f - i * .085f, .003f);
            foreach (int side in Sides) PinOn(skirt, "pocket", Box(.09f, .014f, .008f), dark, .1f * side, .08f, .002f);
            SideSeams(seam);
        }

        void Cuffs(Cloth cloth)
        {
            foreach (int side in Sides)
            {
                Sleeve(side, cloth, m.Arm, true, true);
                if (!m.Woman) Add(Forearm(side), "cuff", Region.Forearms, Cyl(m.Arm * .92f, m.Arm * .98f, .03f), C("cloth", .25f, .9f), V(0, -.235f, 0));
            }
        }

        void Cardigan()
        {
            Cloth cloth = C("cloth", "coat"), dark = C("cloth", .3f, .9f);
            Trunk(cloth, 0);
            Yoke(cloth);
            Cuffs(cloth);
            Seam("opening", C("cloth", .42f, .9f), 0, -.03f, Open);
            Lapels(dark, .014f, .006f);
            for (int i = 0; i < 4; i++) Stick("button", Region.Torso, C("cloth", .5f, .5f), Ball(.011f, .022f), .012f, Open - .02f - i * .062f, .003f);
            Hang(0, -.02f, m.TrunkBottom * 1.04f, m.TrunkBottom * 1.1f, m.Depth * 1.08f, s.length, cloth, dark, .03f, null, Region.JacketSkirt);
        }

        /// <summary>A coat to the knee or the calf: the skirt, an opening down the front, buttons, the collar or lapels, a belt.</summary>
        void LongCoat()
        {
            Cloth cloth = C("cloth", "coat"), dark = C("cloth", .3f, .9f), light = C("cloth", .12f, .85f, 0, true), seam = C("cloth", .42f, .9f);
            float l = s.length, rTop = m.TrunkBottom * 1.06f, rBottom = m.TrunkBottom * 1.42f + l * .06f, openX = s.doubleBreasted ? .05f : 0, d = m.Depth * 1.18f;
            Trunk(cloth, 0);
            Yoke(cloth);
            Cuffs(cloth);
            var skirt = Hang(.006f, -.02f, rTop, rBottom, d, l + .026f, cloth, dark, .025f, seam);
            skirt.Strip(openX, true, .01f, l * .985f);
            skirt.Strip(0, false, l * .45f, l * .95f);   // the back vent
            foreach (int side in Sides) PinOn(skirt, "pocket", Box(.1f, .016f, .03f), dark, .12f * side, .12f);
            Seam("opening", seam, openX, -.02f, s.collar == Collar.TurnedUp ? m.Neck - .02f : Open);
            bool brass = s.brassButtons;
            var button = brass ? Fitting("buttons", "d9b04a", .3f, .75f) : C("cloth", .5f, .4f);
            for (int i = 0; i < (m.Woman ? 3 : 4); i++)
                foreach (int side in s.doubleBreasted ? Sides : One)
                    Stick("button", Region.Torso, button, Ball(brass ? .015f : .0135f, brass ? .03f : .027f), s.doubleBreasted ? .07f * side : .016f, .075f + i * (s.collar == Collar.TurnedUp ? .088f : (Open - .1f) / 3), .004f);
            if (brass)
                for (int i = 0; i < 2; i++)
                    foreach (int side in Sides) PinOn(skirt, "button", Ball(.016f), button, .07f * side, .06f + i * .1f);
            // the collar: turned up round the neck, or lapels open on a shirt and tie
            switch (s.collar)
            {
                case Collar.TurnedUp:
                    Add(FigureJoint.Chest, "collar", Region.None, Cyl(.078f, .108f, .1f), light, V(0, m.Neck + .03f, .012f));
                    Add(FigureJoint.Chest, "collar edge", Region.None, Ring(.07f, .112f), dark, V(0, m.Neck + .075f, .01f), V(4, 0, 0), V(1, .55f, 1));
                    break;
                case Collar.Lapels: Lapels(light, m.Woman ? .048f : .064f); Closed(cloth); break;
                case Collar.Fur:
                    if (!m.Woman) { Lapels(light, .062f); Closed(cloth); }
                    Add(FigureJoint.Chest, "fur collar", Region.None, Ring(.075f, .15f), C("fur", "fur"), V(0, m.Neck + .02f, 0), V(-8, 0, 0), V(1, .85f, .82f));
                    break;
            }
            if (s.furCuffs)
                foreach (int side in Sides) Add(Hand(side), "fur cuff", Region.None, Cyl(m.Arm * 1.05f, m.Arm * 1.1f, .05f), C("fur", "fur"), V(0, .02f, 0));
            if (s.belt)
            {
                Lay("belt", Region.None, dark, m.Shape.Band("coat belt", .0f, .05f, .012f));
                Stick("buckle", Region.None, Fitting("buckle", "b59a5a", .35f, .6f), Box(.048f, .046f, .008f), 0, .025f, .015f);
            }
            SideSeams(seam);
            if (s.trench) Trench(cloth, dark);
        }

        /// <summary>A bathrobe or a dressing gown: loose, a shawl collar, a sash tied at the side.</summary>
        void Robe()
        {
            Cloth cloth = C("cloth", "coat"), trim = C("trim");
            float l = s.length, rTop = m.TrunkBottom * 1.1f, rBottom = s.flare > 0 ? s.flare : m.TrunkBottom * 1.4f + l * .05f, d = m.Depth * 1.2f;
            Trunk(cloth, .004f);
            Yoke(cloth);
            foreach (int side in Sides)
            {
                Sleeve(side, cloth, m.Arm * 1.1f, true, false);
                Add(Forearm(side), "sleeve", Region.Forearms, Cyl(m.Arm * 1.08f, m.Arm * 1.3f, Measures.Forearm * .86f), cloth, V(0, -Measures.Forearm * .43f, 0));
                Add(Forearm(side), "elbow", Region.Forearms, Ball(m.Arm * 1.1f), cloth);
                Add(Forearm(side), "turned cuff", Region.Forearms, Cyl(m.Arm * 1.3f, m.Arm * 1.36f, .04f), trim, V(0, -Measures.Forearm * .8f, 0));
                // the shawl collar, from the nape to the sash
                Lay("shawl", Region.Lapels, trim, m.Shape.PatchX("shawl" + side, .04f, m.Neck + .01f, y =>
                {
                    float k = (y - .04f) / (m.Neck - .04f), inner = Gap(y) - .002f + (1 - k) * .012f * side;
                    return (inner * side, (inner + Mathf.Lerp(.016f, .046f, Mathf.Clamp01(k * 1.6f))) * side);
                }, side > 0 ? .0125f : .0115f, false, 26, 4));
            }
            Neckband(trim, .012f, .09f);
            Closed(cloth);
            var skirt = Hang(.006f, -.02f, rTop, rBottom, d, l + .016f, cloth, trim, .025f, C("cloth", .4f, .9f));
            skirt.Strip(.045f, true, .01f, l * .97f);
            Lay("sash", Region.None, trim, m.Shape.Band("sash", -.004f, .05f, .0175f));
            Stick("knot", Region.None, trim, Ball(.022f, .04f), .05f, .022f, .024f);
            PinOn(skirt, "sash end", Box(.03f, .2f, .008f), trim, .05f, .12f, .008f);
            PinOn(skirt, "sash end", Box(.028f, .16f, .008f), trim, .085f, .1f, .008f);
        }

        // ------------------------------------------------------------------ feet and eyes

        void Shoe(Cut cut, int side)
        {
            var shoe = C("leather");
            var at = new Vector3(0, -.035f, 0);
            var sole = C("leather", .45f, .6f);
            void A(string name, Mesh mesh, Cloth cloth, Vector3 p, Vector3? scale = null) => Add(Foot(side), name, Region.Feet, mesh, cloth, at + p, default, scale);
            switch (cut)
            {
                case Cut.Heels:
                    A("shoe", Ball(.04f, .05f), shoe, V(0, .01f, -.07f), V(.9f, 1, 2));
                    A("heel", Box(.022f, .06f, .022f), sole, V(0, -.01f, .03f));
                    break;
                case Cut.Boots:
                    A("shaft", Cyl(.058f, .06f, .11f), shoe, V(0, .03f, 0));
                    A("boot", Ball(.06f, .07f), shoe, V(0, -.005f, -.08f), V(.95f, 1, 1.75f));
                    A("sole", Cyl(.06f, .058f, .02f), sole, V(0, -.034f, -.08f), V(.97f, 1, 1.76f));
                    A("heel", Cyl(.042f, .04f, .024f), sole, V(0, -.036f, .004f));
                    break;
                case Cut.Spectators:
                    A("shoe", Ball(.055f, .065f), C("white"), V(0, 0, -.06f), V(.95f, 1, 2.1f));
                    A("toe cap", Ball(.04f, .05f), shoe, V(0, .01f, -.15f), V(1.1f, 1, 1.2f));
                    A("heel counter", Ball(.045f, .05f), shoe, V(0, .005f, .03f));
                    A("sole", Cyl(.054f, .052f, .016f), sole, V(0, -.03f, -.063f), V(.97f, 1, 2.1f));
                    A("heel", Cyl(.036f, .034f, .02f), sole, V(0, -.034f, .012f));
                    break;
                case Cut.Oxfords:
                    A("shoe", Ball(.054f, .062f), shoe, V(0, 0, -.065f), V(.95f, 1, 2.1f));
                    A("sole", Cyl(.054f, .052f, .016f), sole, V(0, -.03f, -.063f), V(.97f, 1, 2.1f));
                    A("heel", Cyl(.036f, .034f, .02f), sole, V(0, -.034f, .012f));
                    break;
                case Cut.Slippers:
                    A("slipper", Ball(.05f, .055f), shoe, V(0, -.004f, -.075f), V(.98f, 1, 1.9f));
                    A("sole", Cyl(.05f, .049f, .01f), sole, V(0, -.03f, -.075f), V(.98f, 1, 1.9f));
                    A("trim", Ring(.03f, .046f), C("trim"), V(0, .014f, -.02f), V(1, .6f, 1.3f));
                    break;
            }
        }

        void Glasses(bool dark)
        {
            var frame = C("frame");
            foreach (int side in Sides)
            {
                if (dark) Add(FigureJoint.Head, "lens", Region.None, Cyl(.024f, .024f, .005f), C("lens"), V(.036f * side, .006f, -.112f), V(90, 0, 0));
                Add(FigureJoint.Head, "rim", Region.None, Ring(.021f, .027f), frame, V(.036f * side, .006f, -.113f), V(90, 0, 0), V(1, .8f, 1));
                Add(FigureJoint.Head, "temple", Region.None, Box(.004f, .005f, .112f), frame, V(.081f * side, .01f, -.056f), V(0, -14 * side, 0));
            }
            Add(FigureJoint.Head, "bridge", Region.None, Box(.02f, .004f, .004f), frame, V(0, .012f, -.117f));
        }

        // ------------------------------------------------------------------ hats

        void Hat(Cut cut)
        {
            // the hat's own colour is tagged "hat", its shades "hatshade" (the pixel finisher keeps a dark hat apart from a dark coat)
            var felt = C("cloth", "hat");
            Cloth Own(float k, float rough) => C("cloth", k, rough, 0, false, "hatshade");
            Transform h;
            void A(string name, Mesh mesh, Cloth cloth, Vector3 at = default, Vector3 rot = default, Vector3? scale = null) => Add(h, name, Region.None, mesh, cloth, at, rot, scale);
            switch (cut)
            {
                case Cut.Fedora:
                {
                    float k = s.size;
                    var band = C("band");
                    h = Node(FigureJoint.Head, V(0, .072f, 0), V(-5, 0, 0));
                    A("brim", Cyl(.185f * k, .19f * k, .012f, 32), felt, default, default, V(1, 1, 1.1f));
                    A("brim edge", Cyl(.19f * k, .192f * k, .008f, 32), band, V(0, -.004f, 0), default, V(1, 1, 1.1f));
                    A("crown", Cyl(.082f, .1f, .105f), felt, V(0, .055f, 0), default, V(1, 1, 1.15f));
                    A("band", Cyl(.102f, .102f, .032f), band, V(0, .02f, 0), default, V(1, 1, 1.15f));
                    A("bow", Box(.02f, .03f, .012f), band, V(.09f, .02f, .03f));
                    A("dent", Ball(.06f, .03f), Own(.25f, .9f), V(0, .106f, .005f), default, V(.8f, 1, 1.6f));
                    foreach (int side in Sides) A("pinch", Ball(.02f, .04f), Own(.2f, .9f), V(.047f * side, .082f, -.0785f), V(-8, -40 * side, 0), V(1, 1, .3f));
                    break;
                }
                case Cut.Homburg:
                {
                    var band = C("band");
                    h = Node(FigureJoint.Head, V(0, .072f, 0));
                    A("brim", Cyl(.17f, .17f, .012f, 32), felt, default, default, V(1, 1, 1.12f));
                    A("curled edge", Ring(.155f, .185f), felt, V(0, .012f, 0), default, V(1, .5f, 1.12f));
                    A("crown", Cyl(.085f, .098f, .11f), felt, V(0, .058f, 0), default, V(1, 1, 1.15f));
                    A("band", Cyl(.1f, .1f, .034f), band, V(0, .022f, 0), default, V(1, 1, 1.15f));
                    A("gutter crease", Box(.012f, .025f, .15f), Own(.3f, .9f), V(0, .112f, 0));
                    break;
                }
                case Cut.Bowler:
                    h = Node(FigureJoint.Head, V(0, .07f, 0));
                    A("brim", Cyl(.15f, .15f, .012f, 32), felt, default, default, V(1, 1, 1.12f));
                    A("curled edge", Ring(.14f, .165f), felt, V(0, .01f, 0), default, V(1, .5f, 1.12f));
                    A("crown", Ball(.1f, .13f, true), felt, default, default, V(1, 1, 1.12f));
                    A("band", Cyl(.101f, .101f, .024f), Own(.2f, .5f), V(0, .012f, 0), default, V(1, 1, 1.12f));
                    break;
                case Cut.FlatCap: case Cut.NewsboyCap:
                {
                    bool newsboy = cut == Cut.NewsboyCap;
                    float puff = newsboy ? 1.15f : 1;
                    h = Node(FigureJoint.Head, V(0, .068f, -.012f));
                    A("cap", Ball(.122f * puff, .1f * puff), felt, V(0, 0, -.012f), V(-8, 0, 0), V(1, 1, 1.12f));
                    A("peak", Cyl(.09f, .09f, .014f), felt, V(0, -.016f, -.12f), V(-12, 0, 0), V(1.3f, 1, .82f));
                    A("seam", Box(.008f, .01f, .14f), Own(.35f, .9f), V(0, .045f * puff, -.02f));
                    if (newsboy) A("button", Ball(.016f), Own(.3f, .8f), V(0, .058f, -.01f));
                    break;
                }
                case Cut.PoliceCap:
                    h = Node(FigureJoint.Head, V(0, .074f, 0));
                    A("crown", Cyl(.13f, .1f, .09f), felt, V(0, .048f, 0), V(-5, 0, 0), V(1, 1, 1.08f));
                    A("top", Cyl(.131f, .131f, .012f), Own(.35f, .6f), V(0, .092f, 0), V(-5, 0, 0), V(1, 1, 1.08f));
                    A("band", Cyl(.102f, .102f, .032f), Fitting("band", "0c0c10", .4f), V(0, .012f, 0));
                    A("visor", Cyl(.1f, .1f, .012f, 26), Fitting("visor", "08080a", .2f), V(0, -.006f, -.08f), V(14, 0, 0), V(1.05f, 1, .68f));
                    A("badge", Box(.05f, .05f, .012f), Fitting("badge", "e0c060", .25f, .8f), V(0, .055f, -.118f), V(-5, 0, 0));
                    A("chin cord", Box(.1f, .008f, .01f), Fitting("cord", "d9b04a", .3f, .75f), V(0, .014f, -.103f));
                    break;
                case Cut.Cloche:
                {
                    var band = C("band");
                    h = Node(FigureJoint.Head, V(0, .076f, .004f), V(5, 0, 0));   // down to the brows, not over the eyes
                    A("crown", Ball(.126f, .19f), felt, V(0, 0, 0), default, V(1, 1, 1.02f));
                    A("brim", Cyl(.135f, .15f, .03f, 28), felt, V(0, -.05f, -.01f), V(-6, 0, 0));
                    A("band", Cyl(.126f, .129f, .026f), band, V(0, -.018f, 0), default, V(1, 1, 1.02f));
                    A("knot", Ball(.022f), band, V(.1f, -.01f, -.03f));
                    break;
                }
                case Cut.Beret:
                    h = Node(FigureJoint.Head, V(.015f, .08f, 0), V(0, 0, -10));
                    A("beret", Ball(.135f, .07f), felt, default, default, V(1, 1, 1.05f));
                    A("stalk", Ball(.012f), felt, V(0, .035f, 0));
                    break;
                case Cut.SmallHat:
                    h = Node(FigureJoint.Head, V(.03f, .085f, -.01f), V(-6, 0, -16));
                    A("brim", Cyl(.15f, .15f, .012f, 26), felt, default, default, V(1, 1, .9f));
                    A("crown", Ball(.085f, .09f, true), felt, V(0, .004f, 0));
                    A("ribbon", Ring(.075f, .09f), Own(.3f, .5f), V(0, .01f, 0), default, V(1, .6f, 1));
                    A("feather", Box(.018f, .012f, .22f), C("band"), V(.09f, .05f, .03f), V(25, 20, 0));
                    break;
                case Cut.Headband:
                    Add(FigureJoint.Head, "band", Region.None, Ring(.098f, .115f), felt, V(0, .04f, 0), V(-12, 0, 0), V(1.06f, .4f, 1.1f));
                    Add(FigureJoint.Head, "jewel", Region.None, Ball(.025f), C("band"), V(.075f, .05f, -.07f));
                    break;
            }
        }

        // ------------------------------------------------------------------ the rest

        void Extra(Cut cut)
        {
            float neck = m.Neck;
            switch (cut)
            {
                case Cut.Braces:
                    Straps(C("cloth"), .03f, .078f, .07f, true);
                    foreach (int side in Sides) Stick("clip", Region.Braces, C("clips"), Box(.024f, .028f, .006f), .078f * side, .036f, .0075f);
                    break;
                case Cut.WatchChain:
                {
                    var line = new List<(Vector3, Vector3)>();
                    for (int i = 0; i <= 8; i++)
                    {
                        float x = Mathf.Lerp(.012f, .085f, i / 8f), y = .128f - .03f * Mathf.Sin(Mathf.PI * i / 8f), a = m.Shape.Angle(x, y);
                        line.Add((m.Shape.TrunkAt(a, y, .013f), m.Shape.TrunkNormal(a, y)));
                    }
                    Strap(FigureJoint.Chest, "chain", Region.Torso, C("metal"), .005f, .004f, line);
                }
                    break;
                case Cut.PocketSquare:
                    Lay("square", Region.Lapels, C("cloth"), m.Shape.PatchX("square", neck - .15f, neck - .12f, y => (-.135f, -.135f + .038f * (1 - Mathf.Max(0, (y - neck + .132f) / .012f) * .6f)), .005f, false, 4, 4));
                    break;
                case Cut.Scarf:
                    Add(FigureJoint.Chest, "scarf", Region.None, Ring(.06f, .11f), C("cloth"), V(0, neck + .03f, 0), V(-6, 0, 0), V(1, .8f, .95f));
                    Lay("scarf end", Region.None, C("cloth"), m.Shape.PatchX("scarf end", neck - .2f, neck + .011f, _ => (.012f, .068f), .019f, false, 16, 4));
                    Lay("scarf end", Region.None, C("cloth", .08f, .95f, 0, true), m.Shape.PatchX("scarf other end", neck - .14f, neck + .011f, _ => (-.05f, .006f), .016f, false, 12, 4));
                    break;
                case Cut.Handbag:
                    Add(FigureJoint.LeftForearm, "bag", Region.None, Box(.05f, .11f, .16f), C("leather"), V(-.045f, -.2f, 0));
                    Add(FigureJoint.LeftForearm, "clasp", Region.None, Ring(.035f, .045f), Fitting("clasp", "c9a85a", .35f, .6f), V(-.045f, -.14f, 0), V(0, 0, 90));
                    break;
                case Cut.Pearls: Add(FigureJoint.Chest, "pearls", Region.None, Ring(.065f, .075f), C("cloth"), V(0, neck - .02f, -.01f), V(-25, 0, 0)); break;
                case Cut.Stole: Add(FigureJoint.Chest, "stole", Region.None, Ring(.09f, .2f), C("cloth"), V(0, neck, 0), V(-6, 0, 0), V(1.05f, .9f, .72f)); break;
                case Cut.Wrap: 
                    // over the shoulders, its two ends hanging in front
                    Lay("wrap", Region.None, C("cloth"), m.Shape.Patch("wrap", neck - .17f, neck + .002f, _ => (.62f, Mathf.PI * 2 - .62f), .016f, 14, 30));
                    Across("over the shoulders", C("cloth"), .014f, Region.None);
                    foreach (int side in Sides) Lay("end", Region.None, C("cloth", .06f, .9f, 0, true), m.Shape.PatchX("wrap end" + side, .15f, neck - .02f, y => (.066f * side, .118f * side), .0185f, false, 16, 5));
                    break;
                case Cut.PoliceStar: 
                    foreach (float turn in new[] { 0f, 30f, 60f }) Stick("star", Region.None, C("metal"), Box(.044f, .044f, .007f), -.11f, neck - .13f, .006f, turn);
                    break;
                case Cut.SamBrowne:
                {
                    var leather = C("leather");
                    foreach (bool back in new[] { false, true })
                        Lay("strap", Region.None, leather, m.Shape.PatchX("sam browne", .02f, neck + .006f, y => { float x = Mathf.Lerp(.15f, -.085f, Mathf.Pow((y - .02f) / neck, .9f)); return (x - .02f, x + .02f); }, .011f, back, 22, 4));
                    Add(FigureJoint.Chest, "strap", Region.None, Box(.04f, .016f, .1f), leather, V(-.088f, neck + .045f, 0), V(0, 0, -20));
                    Lay("belt", Region.None, leather, m.Shape.Band("sam browne belt", -.004f, .052f, .0155f));
                    Stick("buckle", Region.None, Fitting("buckle", "d9b04a", .3f, .75f), Box(.048f, .048f, .008f), 0, .024f, .019f);
                    var holster = Node(FigureJoint.Hips, V(.2f, .02f, .04f));
                    Add(holster, "holster", Region.None, Box(.05f, .17f, .09f), leather, V(0, -.06f, 0), V(0, 0, 8));
                    Add(holster, "butt", Region.None, Box(.03f, .05f, .06f), Fitting("revolver", "1a1a1c", .35f, .5f), V(0, .03f, 0));
                    break;
                }
                case Cut.Nightstick:
                {
                    var j = Node(FigureJoint.Hips, V(-.21f, 0, .02f));
                    Add(j, "nightstick", Region.None, Cyl(.018f, .018f, .5f), C("wood"), V(0, -.2f, 0), V(8, 0, -6));
                    Add(j, "ring", Region.None, Ring(.012f, .022f), Fitting("ring", "1a1a1a", .5f));
                    break;
                }
                default: throw new ArgumentOutOfRangeException(nameof(cut), cut, "no such cut");
            }
        }
    }
}
