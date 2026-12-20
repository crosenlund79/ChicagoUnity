using System.Collections.Generic;
using UnityEngine;

namespace Chicago.Characters
{
    /// <summary>What the costume designer added: the foundation garments and underlayers of 1932, a trench coat's details, a few small things.</summary>
    sealed partial class Tailor
    {
        /// <summary>How high a garment on straps comes: under the arms.</summary>
        float Bodice => m.Neck - .1f;
        float Leg => m.Woman ? m.Thigh : m.BareThigh;

        bool Under(Cut cut)
        {
            if (cut < Cut.Camisole) return false;
            Cloth cloth = C("cloth"), edge = C("trim");
            switch (cut)
            {
                case Cut.Camisole:
                    OnStraps(cloth, edge, .014f, .0015f, Region.Braces, s.vNeck);
                    Hips(cloth, 1.06f, -.075f);
                    break;
                case Cut.Chemise:
                    OnStraps(cloth, edge, .026f, .002f);
                    Hips(cloth, 1.06f, -.08f);
                    Hang(0, -.01f, m.TrunkBottom * 1.06f, m.TrunkBottom * 1.5f, m.Depth * 1.15f, s.length, cloth, edge, .02f, null);
                    break;
                case Cut.Teddy:
                    OnStraps(cloth, edge, .016f, .0015f);
                    Seat(cloth, 1);
                    Hips(cloth, 1.06f, -.07f);
                    Flared(cloth, edge, .15f, 1.5f);
                    break;
                case Cut.Combinations:
                    Trunk(cloth, 0);
                    Yoke(cloth);
                    Seat(cloth, 1);
                    Hips(cloth, 1.06f, -.07f);
                    foreach (int side in Sides)
                    {
                        Add(UpperArm(side), "sleeve", Region.UpperArms, Cyl(m.Arm * 1.04f, m.Arm * 1.1f, .09f), cloth, V(0, -.035f, 0));
                        Add(UpperArm(side), "sleeve edge", Region.UpperArms, Cyl(m.Arm * 1.12f, m.Arm * 1.12f, .012f), edge, V(0, -.082f, 0));
                        Add(Thigh(side), "thigh", Region.Thighs, Characters.Solid.Limb(Leg * 1.2f, Leg * 1.06f, m.UpperLeg * .84f), cloth, V(0, -m.UpperLeg * .5f, 0));
                        Add(Thigh(side), "leg edge", Region.Thighs, Cyl(Leg * 1.09f, Leg * 1.09f, .016f), edge, V(0, -m.UpperLeg * .86f, 0));
                    }
                    for (int i = 0; i < 5; i++) Stick("button", Region.Torso, C("cloth", .3f, .5f), Ball(.0075f, .015f), 0, .05f + i * .065f, .001f);
                    Lay("neck edge", Region.Torso, edge, m.Shape.Band("neck edge", m.Neck - .012f, m.Neck + .004f, .003f));
                    break;

                case Cut.BaseLayer:
                    Seat(cloth, .975f);
                    Hips(cloth, 1.036f, -.085f);
                    if (s.collar == Collar.Plain)   // up to the neck
                    {
                        Trunk(cloth, 0);
                        Yoke(cloth);
                        Lay("neck edge", Region.Shoulders, edge, m.Shape.Band("base neck", m.Neck - .012f, m.Neck + .004f, .002f));
                    }
                    else
                    {
                        Lay("bodice", Region.Torso, cloth, m.Shape.Patch("base bodice", -.06f, Bodice, _ => (-Mathf.PI, Mathf.PI), 0, 16, 36));
                        Lay("upper edge", Region.Torso, edge, m.Shape.Band("base edge", Bodice - .01f, Bodice + .002f, .0008f));
                        if (s.straps > 0) Straps(cloth, s.straps, .07f, .055f, false, Region.Shoulders);
                    }
                    if (s.sleeves == Sleeves.Short)
                        foreach (int side in Sides)
                        {
                            Add(UpperArm(side), "sleeve", Region.UpperArms, Cyl(m.Arm * .97f, m.Arm * .98f, .11f), cloth, V(0, -.045f, 0));
                            Add(UpperArm(side), "sleeve edge", Region.UpperArms, Cyl(m.Arm, m.Arm, .01f), edge, V(0, -.098f, 0));
                        }
                    break;

                case Cut.Corset:
                    Hips(cloth, 1.085f, -.1f);
                    Lay("corset", Region.Torso, cloth, m.Shape.Patch("corset", -.05f, Bodice - .06f, _ => (-Mathf.PI, Mathf.PI), .0065f, 18, 36));
                    Lay("upper edge", Region.Torso, edge, m.Shape.Band("corset edge", Bodice - .075f, Bodice - .052f, .0085f));
                    foreach (int side in Sides)
                    foreach (float x in new[] { .042f, .085f }) Seam("bone", C("cloth", .2f, .5f), x * side, 0, Bodice - .08f, .0078f);
                    Seam("busk", C("cloth", .32f, .4f), 0, 0, Bodice - .08f, .008f);
                    for (int i = 0; i < 7; i++)   // laced behind
                        Lay("lacing", Region.Torso, edge, m.Shape.PatchX("lacing" + i, .02f + i * .035f, .026f + i * .035f, _ => (-.022f, .022f), .009f, true, 1, 4));
                    break;
                case Cut.Girdle:
                    Hips(cloth, 1.08f, -.115f);
                    Lay("girdle", Region.Torso, cloth, m.Shape.Patch("girdle", -.05f, .075f, _ => (-Mathf.PI, Mathf.PI), .006f, 8, 36));
                    Lay("upper edge", Region.Torso, edge, m.Shape.Band("girdle edge", .062f, .08f, .008f));
                    foreach (int side in Sides) Seam("panel", C("cloth", .2f, .5f), .055f * side, 0, .064f, .0075f);
                    break;
                case Cut.Brassiere:
                {
                    float low = Bodice - s.length;
                    Lay("band", Region.Torso, cloth, m.Shape.Patch("brassiere", low, Bodice, _ => (-Mathf.PI, Mathf.PI), .0045f, 10, 36));
                    Lay("lower edge", Region.Torso, C("cloth", .12f, .6f), m.Shape.Band("brassiere edge", low - .007f, low + .013f, .006f));
                    Lay("upper edge", Region.Torso, edge, m.Shape.Band("brassiere upper", Bodice - .012f, Bodice + .003f, .006f));
                    Seam("seam", C("cloth", .18f, .6f), 0, low + .013f, Bodice - .012f, .0055f);
                    if (s.length > .2f)   // a long-line one: panels, and hooks down the front
                    {
                        foreach (int side in Sides) Seam("panel", C("cloth", .18f, .6f), .062f * side, low + .013f, Bodice - .012f, .0055f);
                        for (int i = 0; i < 6; i++) Stick("hook", Region.Torso, edge, Box(.012f, .005f, .003f), 0, Mathf.Lerp(low + .03f, Bodice - .03f, i / 5f), .0075f);
                    }
                    if (s.straps > 0) Straps(cloth, s.straps);
                    break;
                }
                case Cut.HighBriefs:
                    Seat(cloth, .985f);
                    Hips(cloth, 1.045f, -.085f);
                    Lay("panel", Region.Torso, cloth, m.Shape.Patch("high briefs", -.05f, .105f, _ => (-Mathf.PI, Mathf.PI), .0028f, 8, 36));
                    Lay("waistband", Region.Torso, edge, m.Shape.Band("high waistband", .092f, .112f, .0042f));
                    foreach (int side in Sides) Seam("panel seam", C("cloth", .16f, .8f), .048f * side, .02f, .092f, .0036f);
                    for (int i = 0; i < 3; i++)   // buttoned at the side
                        Put(On(FigureJoint.Chest), "button", Region.Torso, Ball(.006f, .012f), edge, m.Shape.TrunkAt(Mathf.PI * .5f, .03f + i * .026f, .0035f), Quaternion.LookRotation(Vector3.right), Vector3.one);
                    break;
                case Cut.ThighStockings:
                    foreach (int side in Sides)
                    {
                        Add(Thigh(side), "stocking", Region.Thighs, Characters.Solid.Limb(Leg * 1.1f, Leg * .965f, m.UpperLeg * .66f), cloth, V(0, -m.UpperLeg * .73f, 0));
                        Add(Thigh(side), "welt", Region.Thighs, Cyl(Leg * 1.125f, Leg * 1.105f, .055f), edge, V(0, -m.UpperLeg * .43f, 0));
                        Add(Shin(side), "stocking", Region.Shins, Characters.Solid.Limb(m.Shin * 1.05f, m.Shin * .91f, m.LowerLeg + m.Shin), cloth, V(0, -m.LowerLeg * .5f, 0));
                        Add(Shin(side), "seam", Region.Shins, Box(.005f, m.LowerLeg * .9f, .005f), C("cloth", .35f, .7f), V(0, -m.LowerLeg * .5f, m.Shin * .99f));
                    }
                    Toes(cloth);
                    break;
                case Cut.RolledStockings:
                    foreach (int side in Sides)
                    {
                        Add(Shin(side), "stocking", Region.Shins, Cyl(m.Shin * 1.045f, m.Shin * .93f, m.LowerLeg - .04f), cloth, V(0, -m.LowerLeg * .5f - .04f, 0));
                        Add(Shin(side), "roll", Region.Shins, Cyl(m.Shin * 1.16f, m.Shin * 1.2f, .016f), cloth, V(0, -.052f, 0));
                        Add(Shin(side), "roll", Region.Shins, Cyl(m.Shin * 1.2f, m.Shin * 1.1f, .016f), C("cloth", .12f, .8f), V(0, -.068f, 0));
                    }
                    Toes(cloth);
                    break;

                case Cut.Briefs:
                    Seat(cloth, .985f);
                    Hips(cloth, 1.045f, -.085f);
                    Waist(edge);
                    break;
                case Cut.Bloomers:
                    Seat(cloth, 1.03f);
                    Hips(cloth, 1.05f, -.08f);
                    Waist(edge);
                    foreach (int side in Sides)
                    {
                        Add(Thigh(side), "leg", Region.Thighs, Characters.Solid.Limb(Leg * 1.3f, Leg * 1.36f, m.UpperLeg * .88f), cloth, V(0, -m.UpperLeg * .5f, 0));
                        Add(Thigh(side), "gathered edge", Region.Thighs, Cyl(Leg * 1.1f, Leg * 1.06f, .03f), edge, V(0, -m.UpperLeg * .94f, 0));
                    }
                    break;
                case Cut.FrenchKnickers:
                    Seat(cloth, 1.01f);
                    Hips(cloth, 1.045f, -.08f);
                    Waist(edge);
                    Flared(cloth, edge, .17f, 1.6f);
                    break;
                case Cut.BoxerShorts:
                    Seat(cloth, 1);
                    Hips(cloth, 1.045f, -.08f);
                    Waist(C("cloth", .12f, .8f));
                    Flared(cloth, C("cloth", .1f, .9f), .23f, 1.42f);
                    for (int i = 0; i < 2; i++) Stick("button", Region.Belt, edge, Ball(.006f, .012f), 0, .012f - i * .02f, .007f);
                    break;

                case Cut.GarterBelt:
                    Hips(cloth, 1.075f, -.055f);
                    Lay("upper edge", Region.Torso, edge, m.Shape.Band("garter belt", .012f, .03f, .006f));
                    foreach (int side in Sides)
                    foreach (float turn in new[] { 28f, 150f })   // in front and behind, towards the outside
                    {
                        var line = new List<(Vector3, Vector3)>();
                        Vector3 way = Quaternion.Euler(0, turn * side, 0) * Vector3.forward;
                        float end = m.UpperLeg * .44f;
                        for (int i = 0; i <= 8; i++)
                        {
                            float y = Mathf.Lerp(.03f, end, i / 8f);
                            line.Add((way * (Leg * Mathf.Lerp(1.18f, .99f, y / m.UpperLeg) + .003f) + Vector3.down * y, way));
                        }
                        Strap(Thigh(side), "garter", Region.Thighs, cloth, .016f, .003f, line);
                        Put(On(Thigh(side)), "clip", Region.Thighs, Box(.02f, .024f, .006f), C("clips"), line[^1].Item1 + way * .002f, Quaternion.LookRotation(way), Vector3.one);
                    }
                    break;
                case Cut.SockGarters:
                    foreach (int side in Sides)
                    {
                        float shin = m.BareShin, top = .085f, sock = m.LowerLeg - .165f;
                        Add(Shin(side), "band", Region.Shins, Cyl(shin * 1.06f, shin * 1.05f, .026f), cloth, V(0, -top, 0));
                        var way = new Vector3(.75f * side, 0, .66f).normalized;
                        Vector3 At(float y) => way * (shin * Mathf.Lerp(1.03f, .95f, y / m.LowerLeg) + .004f) + Vector3.down * y;
                        Strap(Shin(side), "strap", Region.Shins, cloth, .014f, .003f, new List<(Vector3, Vector3)> { (At(top), way), (At(sock), way) });
                        Put(On(Shin(side)), "clip", Region.Shins, Box(.018f, .022f, .006f), C("clips"), At(sock) + way * .002f, Quaternion.LookRotation(way), Vector3.one);
                    }
                    break;

                case Cut.Undershirt:
                {
                    Cloth hem = C("cloth", .08f, .9f);
                    Hips(cloth, 1.06f, -.09f);
                    if (s.sleeves == Sleeves.None)
                    {
                        OnStraps(cloth, hem, .046f, .001f, Region.Shoulders);
                        break;
                    }
                    Trunk(cloth, 0);
                    Yoke(cloth);
                    foreach (int side in Sides)
                    {
                        Add(UpperArm(side), "sleeve", Region.UpperArms, Cyl(m.Arm * .98f, m.Arm, .15f), cloth, V(0, -.06f, 0));
                        Add(UpperArm(side), "sleeve edge", Region.UpperArms, Cyl(m.Arm * 1.02f, m.Arm * 1.02f, .012f), hem, V(0, -.13f, 0));
                    }
                    Lay("neck edge", Region.Torso, hem, m.Shape.Band("undershirt neck", m.Neck - .014f, m.Neck + .004f, .003f));
                    break;
                }
                case Cut.ButtonUndershirt:
                {
                    Cloth hem = C("cloth", .1f, .9f);
                    Trunk(cloth, 0);
                    Yoke(cloth);
                    Hips(cloth, 1.06f, -.1f);
                    foreach (int side in Sides)
                        if (s.sleeves == Sleeves.Long)
                        {
                            Sleeve(side, cloth, m.BareArm * 1.06f, true, true);
                            Add(Forearm(side), "cuff", Region.Forearms, Cyl(m.BareArm * .95f, m.BareArm * .92f, .04f), hem, V(0, -.235f, 0));
                        }
                        else
                        {
                            Add(UpperArm(side), "sleeve", Region.UpperArms, Cyl(m.Arm * .98f, m.Arm * 1.02f, .23f), cloth, V(0, -.1f, 0));
                            Add(UpperArm(side), "sleeve edge", Region.UpperArms, Cyl(m.Arm * 1.04f, m.Arm * 1.04f, .018f), hem, V(0, -.21f, 0));
                        }
                    Lay("placket", Region.Torso, hem, m.Shape.PatchX("placket", m.Neck - .19f, m.Neck, _ => (-.018f, .018f), .003f, false, 14, 4));
                    Lay("neckband", Region.Torso, hem, m.Shape.Band("button undershirt neck", m.Neck - .018f, m.Neck + .006f, .004f));
                    for (int i = 0; i < 4; i++) Stick("button", Region.Torso, C("buttons"), Ball(.0085f, .016f), 0, m.Neck - .17f + i * .05f, .0045f);
                    break;
                }
                case Cut.LongDrawers:
                {
                    Cloth cuff = C("cloth", .1f, .9f);
                    Seat(cloth, .99f);
                    Hips(cloth, 1.048f, -.085f);
                    Waist(edge);
                    Legs(cloth, m.BareThigh * 1.04f, m.BareShin * 1.02f);
                    foreach (int side in Sides) Add(Shin(side), "cuff", Region.Shins, Cyl(m.BareShin * 1.08f, m.BareShin * 1.07f, .03f), cuff, V(0, -m.LowerLeg + .172f, 0));
                    for (int i = 0; i < 2; i++) Stick("button", Region.Belt, edge, Ball(.007f, .014f), 0, .012f - i * .022f, .007f);
                    break;
                }
                case Cut.LongUnderwear:
                {
                    Cloth cuff = C("cloth", .1f, .9f);
                    Trunk(cloth, 0);
                    Yoke(cloth);
                    Seat(cloth, .985f);
                    Hips(cloth, 1.05f, -.08f);
                    Legs(cloth, m.BareThigh * 1.04f, m.BareShin * 1.02f);
                    foreach (int side in Sides)
                    {
                        Sleeve(side, cloth, m.BareArm * 1.06f, true, true);
                        Add(Forearm(side), "cuff", Region.Forearms, Cyl(m.BareArm * .95f, m.BareArm * .92f, .04f), cuff, V(0, -.235f, 0));
                        Add(Shin(side), "cuff", Region.Shins, Cyl(m.BareShin * 1.08f, m.BareShin * 1.07f, .03f), cuff, V(0, -m.LowerLeg + .172f, 0));
                    }
                    for (int i = 0; i < 5; i++) Stick("button", Region.Torso, C("cloth", .35f, .5f), Ball(.009f, .018f), 0, .06f + i * .075f, .001f);
                    break;
                }

                case Cut.AnkleBoots:
                    foreach (int side in Sides)
                    {
                        Cloth leather = C("leather"), sole = C("leather", .45f, .6f);
                        void A(string name, Mesh mesh, Cloth of, Vector3 at, Vector3? scale = null) => Add(Foot(side), name, Region.Feet, mesh, of, at + V(0, -.035f, 0), default, scale);
                        A("shaft", Cyl(m.Shin * 1.14f, m.Shin * 1.02f, .15f), leather, V(0, .065f, .004f));
                        A("boot", Ball(.045f, .058f), leather, V(0, .004f, -.066f), V(.95f, 1, 1.95f));
                        A("sole", Cyl(.045f, .043f, .012f), sole, V(0, -.024f, -.066f), V(.97f, 1, 1.96f));
                        A("heel", Cyl(.026f, .02f, .035f), sole, V(0, -.026f, .018f));
                        for (int i = 0; i < 5; i++) A("lace", Box(.034f, .004f, .004f), C("laces"), V(0, .03f + i * .022f, -m.Shin * 1.09f));
                    }
                    break;

                case Cut.Necklace:
                {
                    var line = new List<(Vector3, Vector3)>();
                    for (int i = 0; i <= 28; i++)
                    {
                        float a = Mathf.PI * 2 * i / 28, front = Mathf.Max(0, Mathf.Cos(a)), y = m.Neck - .004f - .075f * front * front;
                        line.Add((m.Shape.TrunkAt(a, y, .005f), m.Shape.TrunkNormal(a, y)));
                    }
                    Strap(FigureJoint.Chest, "chain", Region.Front, C("cloth"), .004f, .003f, line);
                    Stick("pendant", Region.Front, C("stone"), Ball(.011f, .026f), 0, m.Neck - .092f, .005f);
                    break;
                }
                case Cut.Earrings:
                    foreach (int side in Sides)
                    {
                        Add(FigureJoint.Head, "stud", Region.None, Ball(.0075f), C("cloth"), V(.104f * side, -.03f, .004f));
                        if (s.length <= 0) continue;
                        Add(FigureJoint.Head, "wire", Region.None, Cyl(.0015f, .0015f, s.length), C("cloth"), V(.104f * side, -.034f - s.length * .5f, .004f));
                        Add(FigureJoint.Head, "drop", Region.None, Ball(.0085f, .024f), C("stone"), V(.104f * side, -.04f - s.length, .004f));
                    }
                    break;
                default: return false;
            }
            return true;
        }

        /// <summary>A bodice to under the arms, its upper edge trimmed, on two straps; or rising to them in a V, with a broad edging.</summary>
        void OnStraps(Cloth cloth, Cloth edge, float strap, float off, Region straps = Region.Braces, bool v = false)
        {
            Lay("bodice", Region.Torso, cloth, m.Shape.Patch("bodice", -.06f, Bodice, _ => (-Mathf.PI, Mathf.PI), off, 18, 36));
            if (!v) Lay("upper edge", Region.Torso, edge, m.Shape.Band("bodice edge", Bodice - .018f, Bodice + .004f, off + .0015f));
            else
            {
                float low = Bodice - .002f, high = Bodice + .055f;
                Lay("upper edge", Region.Torso, edge, m.Shape.Patch("bodice edge behind", Bodice - .018f, Bodice + .004f, _ => (1.3f, Mathf.PI * 2 - 1.3f), off + .0015f, 2, 26));
                foreach (int side in Sides)
                {
                    (float from, float to) Panel(float y)
                    {
                        float k = Mathf.Clamp01((y - low) / (high - low));
                        return (Mathf.Lerp(.002f, .064f, k) * side, Mathf.Lerp(.129f, .085f, Mathf.Sqrt(k)) * side);
                    }
                    Lay("panel", Region.Torso, cloth, m.Shape.PatchX("v panel" + side, low, high, y => Panel(y), off, false, 10, 8));
                    Lay("inner edge", Region.Torso, edge, m.Shape.PatchX("v edge" + side, low - .012f, high, y => (Panel(y).from - .001f * side, Panel(y).from + .014f * side), off + .0015f, false, 10, 2));
                }
            }
            Straps(cloth, strap, .075f, .06f, false, straps);
        }

        /// <summary>From the waist over the hips as far down as low, open below.</summary>
        void Hips(Cloth cloth, float k, float low)
        {
            // an oval with the tops of both thighs inside it; k, how far out of it, keeps one layer over the other
            float w = Mathf.Max(m.TrunkBottom, m.HipX + m.ThighTop) * 1.03f, d = m.TrunkBottom * m.Depth * 1.05f;
            for (float a = 0; a < 1.4f; a += .1f)
            {
                float x = (m.HipX + m.ThighTop * Mathf.Sin(a)) / w;
                d = Mathf.Max(d, m.ThighTop * Mathf.Cos(a) / Mathf.Sqrt(Mathf.Max(.02f, 1 - x * x)));
            }
            (w, d) = (w / 1.03f * k, d * (k - .02f));
            float snug = 1.005f + (k - 1) * .35f;   // close at the waist, wide enough for the thighs below it
            var rings = new Vector3[6];
            for (int i = 0; i < rings.Length; i++)
            {
                float y = Mathf.Lerp(.03f, low, i / (rings.Length - 1f)), t = Mathf.SmoothStep(0, 1, (.03f - y) / .055f);
                rings[i] = V(y, Mathf.Lerp(m.TrunkBottom * snug, w, t), Mathf.Lerp(m.TrunkBottom * m.Depth * 1.05f * snug, d, t));
            }
            Put(On(FigureJoint.Hips), "hips", Region.Seat, BodyShape.Loft($"hips {k} {low} {m.Woman} {m.Girth}", rings), cloth, Vector3.zero, Quaternion.identity, Vector3.one).Narrow = .75f;
        }

        void Waist(Cloth cloth) => Lay("waistband", Region.Belt, cloth, m.Shape.Band("under waistband", -.012f, .016f, .0045f));

        /// <summary>Short wide legs; close at the hip, so that whatever is worn over the hips lies over them.</summary>
        void Flared(Cloth cloth, Cloth edge, float length, float wide)
        {
            const float near = .075f;
            foreach (int side in Sides)
            {
                Add(Thigh(side), "leg", Region.Thighs, Cyl(m.ThighTop * .96f, m.ThighTop * 1.02f, near), cloth, V(0, -.03f - near * .5f, 0));
                Add(Thigh(side), "leg", Region.Thighs, Cyl(m.ThighTop * 1.02f, Leg * wide, length - near), cloth, V(0, -.03f - near - (length - near) * .5f, 0));
                Add(Thigh(side), "leg edge", Region.Thighs, Cyl(Leg * (wide + .02f), Leg * (wide + .03f), .016f), edge, V(0, -.03f - length, 0));
            }
        }

        /// <summary>How far short wide legs stand out from the thigh: a skirt over them makes room.</summary>
        public static float Room(Cut cut) => cut switch { Cut.Bloomers => .02f, Cut.FrenchKnickers => .024f, Cut.Teddy => .02f, Cut.BoxerShorts => .02f, _ => 0 };

        void Trench(Cloth cloth, Cloth dark)
        {
            float r = m.Woman ? .058f : .075f;
            foreach (int side in Sides)
            {
                // along the top of the shoulder (Across) and a little down its end
                Vector3 inner = V(.035f * side, m.Neck - .022f, 0), outer = V((m.ShoulderWidth * .5f + .02f - r) * side, m.Neck - .042f, 0), along = (outer - inner).normalized, up = Vector3.Cross(along, Vector3.forward) * -side;
                float half = (outer - inner).magnitude * .5f - r * .47f;
                var line = new List<(Vector3, Vector3)>();
                for (int i = 0; i <= 8; i++)
                {
                    float s = Mathf.Lerp(-half * .7f, half + r * .55f, i / 8f), over = Mathf.Max(0, s - half), high = Mathf.Sqrt(r * r * .9f - over * over);
                    Vector3 outward = (up * high + along * over).normalized;
                    line.Add(((inner + outer) * .5f + along * s + up * high + outward * .004f, outward));
                }
                Strap(FigureJoint.Chest, "shoulder strap", Region.None, dark, .034f, .005f, line);
                Put(On(FigureJoint.Chest), "button", Region.None, Ball(.009f), C("cloth", .5f, .4f), line[1].Item1 + Vector3.up * .005f, Quaternion.identity, Vector3.one);
                Add(Forearm(side), "cuff strap", Region.Forearms, Cyl(m.Arm * .99f, m.Arm * 1.01f, .02f), dark, V(0, -.19f, 0));
            }
            // the storm flap, on one side
            Lay("storm flap", Region.Torso, C("cloth", .08f, .88f, 0, true), m.Shape.PatchX("storm flap", m.Neck - .2f, m.Neck - .075f,
                y => (.066f, .066f + .085f * Mathf.Clamp01((y - m.Neck + .2f) / .05f + .55f)), .0085f, false, 8, 6));
        }
    }
}
