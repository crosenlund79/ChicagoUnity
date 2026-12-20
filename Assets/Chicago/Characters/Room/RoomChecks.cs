using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace Chicago.Characters.Room
{
    /// <summary>
    /// The room looks itself over: -roomtest FOLDER runs the checks, writes report.txt and pictures into the folder and quits
    /// (0: all passed, 1: something failed). Works without a display (-batchmode), as the game's smoke run does.
    /// </summary>
    public class RoomChecks : MonoBehaviour
    {
        protected CharacterRoom room;
        protected string folder;
        readonly StringBuilder report = new();
        int passed, failed, errors;

        public static void StartIfAsked<T>(CharacterRoom room) where T : RoomChecks
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-roomtest");
            if (i < 0 || i + 1 >= args.Length) return;
            var c = room.gameObject.AddComponent<T>();
            c.room = room;
            c.folder = args[i + 1];
        }

        protected void Say(string s) => report.AppendLine(s);

        protected void Check(string what, bool ok, string detail = "")
        {
            if (ok) passed++; else failed++;
            Say($"{(ok ? "PASS" : "FAIL")}  {what}{(detail != "" ? "  (" + detail + ")" : "")}");
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(folder);
            Application.logMessageReceived += Heard;
            yield return null;
            room.ShowAll(true);   // everybody there: of somebody switched off nothing is visible, and a check would pass by seeing nothing
            var steps = Steps();
            int only = Array.IndexOf(Environment.GetCommandLineArgs(), "-only");
            string wanted = only > 0 ? Environment.GetCommandLineArgs()[only + 1] : "";
            foreach (var (name, run) in steps)
            {
                if (wanted != "" && !name.Contains(wanted)) continue;
                Say($"\n-- {name}");
                var clock = Stopwatch.StartNew();
                var it = run();
                while (true)
                {
                    bool more;
                    try { more = it.MoveNext(); }
                    catch (Exception e)
                    {
                        Check($"{name} ran to its end", false, e.ToString());
                        break;
                    }
                    if (!more) break;
                    yield return it.Current;
                }
                Say($"      {clock.Elapsed.TotalSeconds:0.0} s");
            }
            Check("no error was logged", errors == 0, $"{errors}");
            Say($"\n{passed} passed, {failed} failed");
            File.WriteAllText(Path.Combine(folder, "report.txt"), report.ToString());
            Debug.Log($"[RoomChecks] {passed} passed, {failed} failed -> {folder}");
            Application.Quit(failed == 0 ? 0 : 1);
        }

        protected virtual (string name, Func<IEnumerator> run)[] Steps() => new (string, Func<IEnumerator>)[]
        {
            ("wardrobe", () => Plain(Wardrobe)), ("identity", () => Plain(Identity)), ("clothes and legs", () => Plain(Legs)), ("layers", () => Plain(Layers)), ("outside models", Outside),
            ("the shipped sheets", () => Plain(Sheets)), ("speed", () => Plain(Speed)), ("nothing left behind", Leaks), ("hands", Hands), ("controls", Controls), ("pictures", Pictures)
        };

        protected static IEnumerator Plain(Action run)
        {
            run();
            yield break;
        }

        void Heard(string text, string stack, LogType type)
        {
            if (type is LogType.Log) return;
            if (type is not LogType.Warning) errors++;
            Say($"{type}: {text}" + (type is LogType.Exception ? "\n" + stack : ""));
        }

        protected static string Json(ModularCharacter c) => JsonUtility.ToJson(c.Capture());
        protected ModularCharacter Person(string id) => room.People.Find(p => p.Definition.id == id);

        // ------------------------------------------------------------------ what can be done with the clothes

        void Wardrobe()
        {
            var bad = new List<string>();
            int put = 0;
            foreach (var who in new[] { Person("man"), Person("woman") })
            {
                foreach (var item in room.catalog.items)
                {
                    bool fits = item.Fits(who.Definition.body), did = who.Equip(item);
                    if (did != fits) bad.Add($"{item.id} on {who.Definition.id}: {did}");
                    if (!did) continue;
                    put++;
                    var w = who.Worn(item.id);
                    if (w == null || w.Parts.Count == 0) bad.Add($"{item.id}: nothing to see");
                    else if (w.Parts.Any(p => p.Mesh == null || p.Cloth?.Material == null)) bad.Add($"{item.id}: a part without a shape or a material");
                }
                who.ResetAppearance();
            }
            Check("every item goes on whom it fits and on nobody else", bad.Count == 0, bad.Count == 0 ? $"{room.catalog.items.Count} items, {put} times" : string.Join("; ", bad));

            var man = Person("man");
            string before = Json(man);
            var empty = new List<string>();
            foreach (var s in Slots.All)
            {
                bool could = man.Unequip(s);
                if (Slots.IsRequired(s) && (could || man.Worn(s) == null)) empty.Add(s + " came off");
                if (!Slots.IsRequired(s) && man.Worn(s) != null) empty.Add(s + " stayed on");
            }
            Check("every optional slot can be emptied; body, head and underlayer cannot", empty.Count == 0, string.Join("; ", empty));
            Check("undressed to the union suit, trunk and seat are still covered", man.Visible().All(p => !(p.Cloth.Hex == Cloth.HexOf(man.Definition.skin) && (p.Region & (Region.Torso | Region.Seat)) != 0)));
            man.ResetAppearance();
            Check("reset gives back the very same appearance", Json(man) == before);

            man.Equip("overcoat");
            man.SetColour("overcoat", "cloth", Color.red);
            man.SetPattern("overcoat", "cloth", "check");
            string changed = Json(man);
            var saved = JsonUtility.FromJson<Appearance>(changed);
            man.Apply("pyjamas");
            man.Restore(saved);
            Check("an appearance goes to JSON and back unchanged", Json(man) == changed, $"{changed.Length} characters");
            Check("a colour is seen on the figure", man.Visible().Any(p => p.Cloth.Hex == "ff0000" && p.Cloth.Pattern == "check"));
            Check("the asset keeps its own colour", Cloth.HexOf(room.catalog.Item("overcoat").Channel("cloth").colour) == "2c2b31");
            man.ClearChanges("overcoat");
            Check("an item's own colours come back", !man.Visible().Any(p => p.Cloth.Hex == "ff0000"));
            man.ResetAppearance();

            var woman = Person("woman");
            woman.Apply("blouse_and_skirt");
            woman.Equip("day_dress");
            bool dress = woman.Worn(Slot.Shirt) == null && woman.Worn(Slot.Skirt) == null;
            woman.Equip("blouse");
            Check("a dress takes off blouse and skirt, a blouse takes off the dress", dress && woman.Worn(Slot.Dress) == null && woman.Wears("blouse"));
            woman.ResetAppearance();

            // two figures of the same character
            var go = new GameObject("twin");
            var twin = go.AddComponent<ModularCharacter>();
            twin.Setup(room.catalog, man.Definition);
            string theirs = Json(man);
            var shown = man.Cloths.Select(c => c.Hex).ToList();
            twin.Apply("policeman");
            twin.SetColour(Slot.Hat, "cloth", Color.green);
            Check("two figures of one character dress independently", Json(man) == theirs && man.Cloths.Select(c => c.Hex).SequenceEqual(shown) && Json(twin) != theirs);
            Destroy(go);

            var missing = room.catalog.outfits.Where(o => o.items.Any(e => e.item == null)).Select(o => o.id).ToList();
            var gaps = new List<string>();
            foreach (var who in room.People)
            {
                foreach (var o in room.catalog.OutfitsFor(who.Definition.body))
                    if (!who.Apply(o) || o.items.Any(e => !who.Wears(e.item.id))) gaps.Add($"{o.id} on {who.Definition.id}");
                who.ResetAppearance();
            }
            Check("every outfit goes on whole, on everybody it fits", missing.Count + gaps.Count == 0, missing.Count + gaps.Count == 0 ? $"{room.catalog.outfits.Count} outfits" : string.Join("; ", missing.Concat(gaps)));
        }

        // ------------------------------------------------------------------ the same person in any clothes

        void Identity()
        {
            var bad = new List<string>();
            foreach (var who in room.People)
            {
                string Person()
                {
                    var s = new StringBuilder();
                    for (int j = 0; j < 16; j++) s.Append(who.Socket((FigureJoint)j).localPosition.ToString("F4")).Append(who.Socket((FigureJoint)j).lossyScale.ToString("F4"));
                    foreach (var slot in Slots.All.Where(Slots.IsIdentity))
                        if (who.Worn(slot) is { } w) s.Append(w.Item.id).Append(string.Join(",", w.Parts.Select(p => p.Cloth.Hex + p.Transform.localPosition.ToString("F4") + p.Transform.localScale.ToString("F4"))));
                    return s.ToString();
                }
                var pose = new FigurePose();
                Poses.Sheet(pose, who.PoseBody, "", 0);
                who.SetPose(pose);
                string was = Person();
                foreach (var o in room.catalog.OutfitsFor(who.Definition.body))
                {
                    who.Apply(o);
                    Poses.Sheet(pose, new PoseBody { Woman = who.Measures.Woman, HipY = who.Measures.HipY }, "", 0);
                    who.SetPose(pose);
                    if (Person() != was) bad.Add($"{who.Definition.id} in {o.id}");
                }
                who.ResetAppearance();
            }
            Check("joints, head, hair, face and skin are the same in every outfit", bad.Count == 0, string.Join("; ", bad));
        }

        // ------------------------------------------------------------------ do the clothes follow

        static readonly Movement[] Every = (Movement[])Enum.GetValues(typeof(Movement));

        void Legs()
        {
            float worst = float.MinValue, gap = 0;
            string where = "", what = "";
            int tried = 0;
            var bad = new List<string>();
            foreach (var who in room.People)
            {
                var motion = who.GetComponent<FigureMotion>();
                foreach (var o in room.catalog.OutfitsFor(who.Definition.body))
                {
                    who.Apply(o);
                    foreach (var m in Every)
                    for (int i = 0; i < 12; i++)
                    {
                        motion.Snap(m, i * .37f);
                        tried++;
                        var legs = who.LegsNow();
                        foreach (var d in who.DrapesShown)
                        {
                            foreach (var v in d.Cloth.vertices)
                                if (float.IsNaN(v.x + v.y + v.z) || v.sqrMagnitude > 4) { bad.Add($"{who.Definition.id}, {o.id}, {m}: cloth torn"); break; }
                            // both thighs and knees, before, behind and to the outside, from the hip as far as the cloth goes
                            foreach (var (hip, knee, side) in new[] { (legs.HipL, legs.KneeL, Mathf.Sign(legs.HipL.x)), (legs.HipR, legs.KneeR, Mathf.Sign(legs.HipR.x)) })
                                for (int k = 1; k <= 10; k++)
                                {
                                    if (k / 10f * legs.Upper > d.Length - .03f) break;
                                    Vector3 p = Vector3.Lerp(hip, knee, k / 10f), n = Vector3.Cross(knee - hip, Vector3.right).normalized;
                                    foreach (var way in new[] { n, -n, Vector3.right * side })
                                        if (d.Outside(p + way * legs.Thigh) is { } far && far > worst) { worst = far; where = $"{who.Definition.id}, {o.id}, {m}"; }
                                }
                        }
                        // everything hangs on its joint: nothing further from its own than it was made
                        foreach (var w in who.WornItems)
                        foreach (var p in w.Parts)
                        {
                            if (!p.Visible || p.Drape != null || p.Renderer is SkinnedMeshRenderer) continue;
                            float far = p.Transform.localPosition.magnitude;
                            if (far > gap) { gap = far; what = $"{w.Item.id}, {p.Name}"; }
                        }
                    }
                }
                who.ResetAppearance();
                motion.Snap(Movement.Idle, 0);
            }
            Check("no thigh or knee comes through a coat, skirt or dress", worst < .004f, $"{tried} poses; furthest out {worst * 1000:0.0} mm: {where}");
            var lady = Person("woman");
            bool Bag() => lady.Worn("handbag").Parts.Any(p => p.Visible);
            var hands = lady.GetComponent<FigureMotion>();
            hands.Snap(Movement.Carrying, 0);
            bool away = !Bag();
            hands.Snap(Movement.Idle, 0);
            Check("a handbag is put away while both hands carry something, and back after", away && Bag());
            Check("no cloth is torn", bad.Count == 0, string.Join("; ", bad.Distinct().Take(5)));
            Check("nothing floats off its joint", gap < .62f, $"furthest {gap:0.00} m: {what}");
        }

        void Layers()
        {
            var bad = new List<string>();
            foreach (var who in room.People)
            {
                foreach (var o in room.catalog.OutfitsFor(who.Definition.body))
                {
                    who.Apply(o);
                    // of the trunk, the sleeves and the trousers' seat only the outermost layer is drawn
                    foreach (var region in new[] { Region.Torso, Region.Shoulders, Region.UpperArms, Region.Forearms, Region.Seat, Region.Thighs, Region.Shins, Region.Feet, Region.Hands })
                    {
                        var layers = who.WornItems.Where(w => w.Slot != Slot.Accessories && w.Parts.Any(p => p.Visible && p.Region == region)).Select(w => w.Slot).ToList();
                        // a waistcoat lies on the shirt, as in the baker; a glove or a short sleeve leaves the arm in sight
                        // (and a tie on both)
                        layers.Remove(Slot.Waistcoat);
                        layers.Remove(Slot.Neckwear);
                        layers.Remove(Slot.Gloves);
                        if (region is Region.UpperArms or Region.Forearms or Region.Thighs) layers.Remove(Slot.Base);
                        if (region == Region.UpperArms && who.Worn(Slot.Underlayers) != null) layers.Remove(Slot.Underlayers);
                        if (layers.Count > 1) bad.Add($"{who.Definition.id}, {o.id}: {region} by {string.Join(" and ", layers)}");
                    }
                    if (who.Worn(Slot.Coat) != null && who.Visible().Any(p => p.Region is Region.JacketSkirt or Region.Braces)) bad.Add($"{o.id}: a jacket's skirt or braces over the coat");
                }
                who.ResetAppearance();
            }
            Check("what lies under another layer is not drawn", bad.Count == 0, string.Join("; ", bad.Take(8)));
        }

        // ------------------------------------------------------------------ models from outside

        IEnumerator Outside()
        {
            var man = Person("man");
            man.Equip("top_hat");
            var hat = man.Worn("top_hat");
            var part = hat?.Parts.FirstOrDefault();
            Check("the imported top hat sits on the head", part != null && part.Transform.IsChildOf(man.Socket(FigureJoint.Head)) && part.Renderer.bounds.size.y is > .1f and < .25f,
                part != null ? $"{part.Mesh.vertexCount} vertices, {part.Renderer.bounds.size:F2}" : "no model");
            man.SetColour("top_hat", "cloth", Color.white);
            Check("and takes the item's colour", man.Worn("top_hat").Parts.All(p => p.Cloth.Hex == "ffffff"));
            var own = new Material(room.catalog.characterShader) { name = "a material of one's own" };
            own.SetColor("_BaseColor", new Color(.2f, .6f, .3f));
            Check("a material of one's own can be put on a channel", man.SetMaterial("jacket", "cloth", own) && man.Worn("jacket").Parts.Any(p => p.Renderer.sharedMaterial == own));
            man.ResetAppearance();
            Check("and is not destroyed when it comes off", own != null);

            // a garment with bones, as a modelling program would export it: a sleeve over the left arm
            var model = new GameObject("Sleeve model");
            Transform upper = new GameObject("LeftUpperArm").transform, lower = new GameObject("LeftForearm").transform;
            upper.SetParent(model.transform, false);
            lower.SetParent(upper, false);
            upper.position = man.Socket(FigureJoint.LeftUpperArm).position - man.Socket(FigureJoint.Root).position;
            lower.localPosition = new Vector3(0, -Measures.UpperArm, 0);
            var mesh = Object.Instantiate(Solid.Cyl(.08f, .08f, Measures.UpperArm + Measures.Forearm));
            mesh.vertices = mesh.vertices.Select(v => v + upper.position + Vector3.down * (Measures.UpperArm + Measures.Forearm) * .5f).ToArray();
            mesh.boneWeights = mesh.vertices.Select(v => new BoneWeight { boneIndex0 = v.y > lower.position.y ? 0 : 1, weight0 = 1 }).ToArray();
            mesh.bindposes = new[] { upper.worldToLocalMatrix, lower.worldToLocalMatrix };
            var skin = new GameObject("sleeve").AddComponent<SkinnedMeshRenderer>();
            skin.transform.SetParent(model.transform, false);
            skin.sharedMesh = mesh;
            skin.bones = new[] { upper, lower };
            skin.sharedMaterial = own;
            var item = ScriptableObject.CreateInstance<ClothingItem>();
            item.id = item.title = "skinned sleeve";
            item.prefabs.Add(new PrefabSpec { prefab = model, followBones = true });
            man.Equip(item);
            var worn = man.Worn("skinned sleeve").Parts[0].Renderer as SkinnedMeshRenderer;
            man.GetComponent<FigureMotion>().Snap(Movement.Idle, 0);
            var made = new Mesh();
            Vector3 End()
            {
                worn.BakeMesh(made, true);
                var v = made.vertices;
                return worn.transform.TransformPoint(v.Aggregate((a, b) => a + b) / v.Length);
            }
            yield return null;
            Vector3 down = End();
            man.GetComponent<FigureMotion>().Snap(Movement.Carrying, 0);
            float moved = (End() - down).magnitude, off = (End() - (man.Socket(FigureJoint.LeftForearm).position)).magnitude;
            Check("a skinned garment moves with the figure's joints", moved > .05f && off < .2f, $"its middle moved {moved:0.00} m, {off:0.00} m from the elbow");
            man.ResetAppearance();
            man.GetComponent<FigureMotion>().Snap(Movement.Idle, 0);
            foreach (var o in new Object[] { model, mesh, made, item, own }) Destroy(o);
        }

        // ------------------------------------------------------------------ against what the game ships

        static Color32[] Pixels(Texture2D t)
        {
            var rt = RenderTexture.GetTemporary(t.width, t.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default);
            var filter = t.filterMode;
            t.filterMode = FilterMode.Point;
            Graphics.Blit(t, rt);
            t.filterMode = filter;
            var was = RenderTexture.active;
            RenderTexture.active = rt;
            var read = new Texture2D(t.width, t.height, TextureFormat.RGBA32, false);
            read.ReadPixels(new Rect(0, 0, t.width, t.height), 0, 0);
            RenderTexture.active = was;
            RenderTexture.ReleaseTemporary(rt);
            var px = read.GetPixels32();
            Destroy(read);
            return px;
        }

        void Sheets()
        {
            int compared = 0;
            foreach (var who in room.People)
            {
                who.Drapes = DrapeMode.AsBaked;   // the baker's stiff skirts, to compare like with like
                foreach (var sheet in new[] { PixelFigure.Main, PixelFigure.Aim, PixelFigure.Tommy, PixelFigure.Down })
                {
                    string name = who.Definition.shippedSheet;
                    if (!Art.HasFigure(name, sheet == PixelFigure.Main ? "main" : sheet.Suffix.Substring(1))) continue;
                    var ours = room.Pixels.Bake(who, sheet);
                    File.WriteAllBytes(Path.Combine(folder, $"sheet_{name}{sheet.Suffix}.png"), ours.EncodeToPNG());
                    Color32[] a = Pixels(Art.Texture("px/people/" + name + sheet.Suffix)), b = ours.GetPixels32();
                    if (a.Length != b.Length)
                    {
                        Check($"{name}{sheet.Suffix} is the size of the shipped sheet", false);
                        continue;
                    }
                    compared++;
                    int same = 0, near = 0, body = 0, shape = 0;
                    for (int i = 0; i < a.Length; i++)
                    {
                        bool x = a[i].a > 127, y = b[i].a > 127;
                        if (!x && !y) continue;
                        body++;
                        if (x && y) shape++;
                        if (!x || !y) continue;
                        int d = Math.Max(Math.Abs(a[i].r - b[i].r), Math.Max(Math.Abs(a[i].g - b[i].g), Math.Abs(a[i].b - b[i].b)));
                        if (d <= 2) same++;
                        if (d <= 24) near++;
                    }
                    float s = 100f * same / body, n = 100f * near / body, o = 100f * shape / body;
                    Check($"{name}{sheet.Suffix}: the modular figure is the shipped one", o > 95 && n > 85, $"outline {o:0.0} %, same colour {s:0.0} %, nearly {n:0.0} %, of {body} pixels");
                    Destroy(ours);
                }
                who.Drapes = DrapeMode.Follow;
            }
            Check("there were sheets to compare with", compared >= room.People.Count, $"{compared}");
        }

        // ------------------------------------------------------------------ what it costs

        void Speed()
        {
            var who = Person("mercer");
            double Ms(int times, Action<int> what)
            {
                what(0);
                var clock = Stopwatch.StartNew();
                for (int i = 0; i < times; i++) what(i);
                return clock.Elapsed.TotalMilliseconds / times;
            }
            var pose = new FigurePose();
            Say($"      one item changed: {Ms(60, i => who.Equip(i % 2 == 0 ? "overcoat" : "overcoat_belted")):0.00} ms; a colour: {Ms(60, i => who.SetColour("overcoat_belted", "cloth", new Color(i / 60f, .3f, .3f))):0.00} ms");
            Say($"      a whole outfit: {Ms(30, i => who.Apply(i % 2 == 0 ? "policeman" : "mercer_overcoat")):0.00} ms");
            double step = Ms(300, i => { Poses.Step(pose, who.PoseBody, i * .1f, 1); who.SetPose(pose); });
            Say($"      one pose of a figure in a coat: {step:0.000} ms");
            Texture2D live = null;
            Say($"      its pixel picture now: {Ms(40, _ => room.Pixels.Live(who, ref live)):0.00} ms");
            Say($"      a whole main sheet (160 cells): {Ms(2, _ => Destroy(room.Pixels.Bake(who, PixelFigure.Main))):0} ms");
            Say($"      {who.Visible().Count()} parts drawn, {who.Cloths.Count} materials");
            Destroy(live);
            who.ResetAppearance();
            Check("a pose takes less than a millisecond", step < 1, $"{step:0.000} ms");
        }

        IEnumerator Leaks()
        {
            var rng = new System.Random(1932);
            (int meshes, int materials, int objects) Count() => (Resources.FindObjectsOfTypeAll<Mesh>().Length, Resources.FindObjectsOfTypeAll<Material>().Length, Resources.FindObjectsOfTypeAll<GameObject>().Length);
            // every shape there is, made once, and what the checks before left to be destroyed
            foreach (var p in room.People)
            {
                foreach (var item in room.catalog.items) p.Equip(item);
                p.ResetAppearance();
            }
            yield return null;
            yield return null;
            var before = Count();
            for (int i = 0; i < 300; i++)
            {
                var who = room.People[rng.Next(room.People.Count)];
                var all = room.catalog.items.FindAll(x => x.Fits(who.Definition.body));
                switch (rng.Next(4))
                {
                    case 0: who.Equip(all[rng.Next(all.Count)]); break;
                    case 1: who.Unequip(Slots.All[rng.Next(Slots.All.Length)]); break;
                    case 2: who.Apply(room.catalog.OutfitsFor(who.Definition.body)[rng.Next(5)]); break;
                    case 3:
                        var w = who.WornItems[rng.Next(who.WornItems.Count)];
                        who.SetColour(w.Item.id, w.Item.channels[0].name, new Color((float)rng.NextDouble(), (float)rng.NextDouble(), (float)rng.NextDouble()));
                        break;
                }
                if (i % 50 == 49) yield return null;
            }
            foreach (var p in room.People) p.ResetAppearance();
            yield return null;
            yield return null;
            var after = Count();
            Check("300 changes leave nothing behind", after.materials - before.materials <= 2 && after.objects - before.objects <= 2 && after.meshes - before.meshes <= 4, $"{before} before, {after} after");
        }

        /// <summary>What is held is in the hands: from the middle of each hand to the nearest of its shapes is less than a hand.</summary>
        IEnumerator Hands()
        {
            room.ShowAll(true);
            float worst = 0;
            string where = "";
            int looked = 0;
            foreach (var who in room.People)
                foreach (var (motion, both) in new[] { (Movement.Thompson, true), (Movement.ThompsonAndWalking, true), (Movement.Aiming, false), (Movement.CarryingAndWalking, true), (Movement.Drinking, false) })
                {
                    for (int i = 0; i < 8; i++)
                    {
                        who.GetComponent<FigureMotion>().Snap(motion, i * .14f);   // at once: in the blend from another motion there is no gun yet
                        var shapes = who.Visible().Where(p => p.Renderer.transform.IsChildOf(who.transform) && Enum.TryParse<Held>(p.Renderer.transform.parent.name, out _)).ToList();
                        foreach (var hand in both ? new[] { FigureJoint.LeftHand, FigureJoint.RightHand } : new[] { FigureJoint.RightHand })
                        {
                            Vector3 palm = who.Palm(hand);
                            float near = shapes.Count == 0 ? 9 : shapes.Min(p =>
                            {
                                var t = p.Renderer.transform;
                                return Vector3.Distance(palm, t.TransformPoint(p.Renderer.localBounds.ClosestPoint(t.InverseTransformPoint(palm))));
                            });
                            looked++;
                            if (near > worst) (worst, where) = (near, $"{who.Definition.id}, {motion}, {hand}");
                        }
                    }
                }
            Check("what is held is in the hands that hold it", looked > 0 && worst < .05f, $"{looked} looked at; furthest {worst * 1000:0} mm: {where}");
            room.Play(Movement.Idle);
            yield return null;
        }

        // ------------------------------------------------------------------ the controls, as the mouse finds them

        /// <summary>Presses what lies uppermost at the middle of a control: one that is covered, or off the screen, is not pressed.</summary>
        static bool Press(UnityEngine.UI.Button b)
        {
            if (b == null) return false;
            var events = UnityEngine.EventSystems.EventSystem.current;
            var rect = (RectTransform)b.transform;
            var at = new UnityEngine.EventSystems.PointerEventData(events) { position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center)) };
            var hits = new List<UnityEngine.EventSystems.RaycastResult>();
            events.RaycastAll(at, hits);
            if (hits.Count == 0 || UnityEngine.EventSystems.ExecuteEvents.GetEventHandler<UnityEngine.EventSystems.IPointerClickHandler>(hits[0].gameObject) != b.gameObject) return false;
            UnityEngine.EventSystems.ExecuteEvents.Execute(b.gameObject, at, UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
            return true;
        }

        IEnumerator Controls()
        {
            room.Select(0);
            yield return null;
            yield return null;
            UnityEngine.UI.Button Named(string text, int nth = 0) => room.GetComponentsInChildren<UnityEngine.UI.Button>()
                .Where(b => b.GetComponentInChildren<UnityEngine.UI.Text>().text == text).Skip(nth).FirstOrDefault();
            var rows = Slots.All.Where(x => x != Slot.Accessories).ToList();
            var bad = new List<string>();
            int done = 0;
            // looked up when its turn comes: the panels are made anew after a change
            IEnumerator Try(string what, Func<UnityEngine.UI.Button> b, Func<bool> worked)
            {
                bool pressed = Press(b());
                yield return null;
                yield return null;
                done++;
                if (!pressed) bad.Add(what + ": cannot be pressed");
                else if (!worked()) bad.Add(what + ": nothing came of it");
            }
            var who = room.Who;
            foreach (var step in new[]
                     {
                         Try("outfit", () => Named("Pyjamas"), () => who.Wears("pyjama_jacket")),
                         Try("reset", () => Named("Reset appearance"), () => who.Outfit == who.Definition.defaultOutfit && who.Wears("overcoat_belted")),
                         Try("next hat", () => Named(">", rows.IndexOf(Slot.Hat)), () => who.Worn(Slot.Hat) == null || !who.Wears("fedora_wide")),
                         Try("no coat", () => room.GetComponentsInChildren<UnityEngine.UI.Button>().Where(b => b.GetComponentInChildren<UnityEngine.UI.Text>().text == "x")
                             .Skip(rows.Where(x => !Slots.IsRequired(x)).ToList().IndexOf(Slot.Coat)).FirstOrDefault(), () => who.Worn(Slot.Coat) == null),
                         Try("accessory on", () => Named("Pocket square"), () => who.Wears("pocket_square")),
                         Try("accessory off", () => Named("Pocket square"), () => !who.Wears("pocket_square")),
                         Try("item's name", () => Named("Necktie"), () => Named("Its own colours") != null),
                         Try("weave", () => Named("Weave: plain"), () => who.Worn("tie").Override("cloth")?.pattern == Weave.Names[1]),
                         Try("its own colours", () => Named("Its own colours"), () => who.Worn("tie").Override("cloth") == null),
                         Try("walk", () => Named("Walk"), () => who.GetComponent<FigureMotion>().motion == Movement.Walking),
                         Try("light", () => Named("Night street"), () => room.Light == RoomLight.NightStreet),
                         Try("neutral", () => Named("Neutral"), () => room.Light == RoomLight.Neutral),
                         Try("hide notes", () => Named("Notes and pixels"), () => !room.GetComponent<RoomUi>().ShowNotes),
                         Try("show notes", () => Named("Notes and pixels"), () => room.GetComponent<RoomUi>().ShowNotes),
                         Try("somebody else", () => Named("The Bird"), () => room.Who.Definition.id == "bird" && !who.gameObject.activeInHierarchy),
                         Try("everybody", () => Named("All of them"), () => room.LineUp && who.gameObject.activeInHierarchy)
                     })
                while (step.MoveNext()) yield return step.Current;
            // a colour from the palette, and a slider
            room.Select(0);
            yield return null;
            yield return null;
            room.GetComponent<RoomUi>().Pick(who.Worn("tie"));
            yield return null;
            yield return null;
            var swatch = room.GetComponentsInChildren<UnityEngine.UI.Button>().Where(b => b.GetComponentInChildren<UnityEngine.UI.Text>().text == "").Skip(21).FirstOrDefault();
            bool hit = Press(swatch);
            yield return null;
            yield return null;
            if (!hit || Cloth.HexOf(who.Worn("tie").Override("cloth")?.colour ?? Color.black) != "9e1f19") bad.Add("palette");
            var green = room.GetComponentsInChildren<UnityEngine.UI.Slider>().FirstOrDefault(x => x.name == "Green");
            if (green != null) green.value = .8f;
            yield return null;
            if (Mathf.Abs((who.Worn("tie").Override("cloth")?.colour ?? Color.black).g - .8f) > .01f) bad.Add("colour slider");
            var turn = room.GetComponentsInChildren<UnityEngine.UI.Slider>().FirstOrDefault(x => x.name == "Turn");
            if (turn != null) turn.value = 90;
            yield return null;
            if (Mathf.Abs(Mathf.DeltaAngle(who.transform.eulerAngles.y, 90)) > 1) bad.Add("turn slider");
            Check("every kind of control does what it says", bad.Count == 0, bad.Count == 0 ? $"{done + 3} tried" : string.Join("; ", bad));
            room.Play(Movement.Idle);
            foreach (var p in room.People) p.ResetAppearance();
        }

        // ------------------------------------------------------------------ pictures to look at

        RenderTexture cell;

        protected Color32[] Shoot(int w, int h)
        {
            if (cell == null || cell.width != w || cell.height != h)
            {
                if (cell != null) cell.Release();
                cell = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 1 };
            }
            room.View = new Vector2(0, 1);
            room.Aim();
            room.Shadows();
            room.eye.targetTexture = cell;
            room.eye.Render();
            room.eye.targetTexture = null;
            RenderTexture.active = cell;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = null;
            var px = t.GetPixels32();
            Destroy(t);
            return px;
        }

        /// <summary>Many small pictures as one, left to right and down. Between two pictures a frame passes, for the shadows drawn this frame to be gone.</summary>
        protected IEnumerator Contact(string name, int cols, int w, int h, List<Action> shots)
        {
            int rows = (shots.Count + cols - 1) / cols;
            var t = new Texture2D(cols * w, rows * h, TextureFormat.RGBA32, false);
            t.SetPixels32(Enumerable.Repeat(new Color32(20, 20, 22, 255), t.width * t.height).ToArray());
            for (int i = 0; i < shots.Count; i++)
            {
                yield return null;
                shots[i]();
                t.SetPixels32(i % cols * w, (rows - 1 - i / cols) * h, w, h, Shoot(w, h).Select(c => new Color32(c.r, c.g, c.b, 255)).ToArray());
            }
            t.Apply();
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), t.EncodeToPNG());
            Destroy(t);
        }

        IEnumerator Pictures()
        {
            foreach (var p in room.People) p.GetComponent<FigureMotion>().enabled = false;   // the pictures say when
            void Look(int who, float turn, float height, float zoom, Movement m = Movement.Idle, float at = 0)
            {
                if (room.Selected != who || room.LineUp) room.Select(who);
                (room.Turn, room.Height, room.Zoom) = (turn, height, zoom);
                room.Play(m);
                room.Face();
                room.Who.GetComponent<FigureMotion>().Snap(m, at);
            }
            room.SetLight(RoomLight.Neutral);
            var shots = new List<Action>();
            for (int i = 0; i < room.People.Count; i++)
                foreach (var (turn, height) in new[] { (0f, 8f), (35f, 14f), (90f, 8f), (180f, 8f), (0f, 89f) })
                {
                    int n = i;
                    shots.Add(() => Look(n, turn, height, 3.4f));
                }
            yield return Contact("people", 5, 260, 400, shots);

            foreach (var (id, file) in new[] { ("man", "outfits_men"), ("woman", "outfits_women") })
            {
                shots.Clear();
                int n = room.People.FindIndex(p => p.Definition.id == id);
                foreach (var o in room.catalog.OutfitsFor(room.People[n].Definition.body))
                    shots.Add(() => { Look(n, 24, 10, 3.4f); room.Who.Apply(o); room.Who.GetComponent<FigureMotion>().Snap(Movement.Idle, 0); });
                yield return Contact(file, 7, 230, 380, shots);
                room.People[n].ResetAppearance();
            }

            // what is held, from the front and from the right: a side view alone hides a hand beside its gun
            shots.Clear();
            foreach (float turn in new[] { 0f, -70f })
                foreach (var m in new[] { Movement.Thompson, Movement.Carrying })
                    for (int i = 0; i < room.People.Count; i++)
                    {
                        int n = i;
                        shots.Add(() => Look(n, turn, 14, 3.2f, m, .3f));
                    }
            yield return Contact("held", 10, 190, 330, shots);

            foreach (int n in new[] { 0, 3 })
            {
                shots.Clear();
                foreach (var m in Every)
                    foreach (float at in new[] { .15f, .42f, 1.25f }) shots.Add(() => Look(n, 48, 12, 4f, m, at));
                yield return Contact("motions_" + room.People[n].Definition.id, 9, 220, 300, shots);
            }

            shots.Clear();
            for (int l = 0; l < 3; l++)
                foreach (int n in new[] { 0, 1, 4 })
                {
                    var light = (RoomLight)l;
                    shots.Add(() => { room.SetLight(light); Look(n, 20, 10, 3.2f); });
                }
            yield return Contact("lights", 9, 230, 380, shots);
            room.SetLight(RoomLight.Neutral);

            shots.Clear();
            for (int i = 0; i < room.People.Count; i++) { int n = i; shots.Add(() => Look(n, 14, 5, 1f)); }
            yield return Contact("faces", 5, 300, 300, shots);

            foreach (var p in room.People) { p.ResetAppearance(); p.GetComponent<FigureMotion>().Snap(Movement.Idle, 0); }
            yield return Contact("line_up", 1, 1280, 620, new List<Action>
            {
                () => { room.Play(Movement.Idle); room.ShowAll(true); (room.Turn, room.Height, room.Zoom) = (0, 9, 2.7f); room.Face(); }
            });
            if (!Application.isBatchMode)
            {
                // as it is on a screen, not drawn into a picture
                room.Select(0);
                (room.Turn, room.Height, room.Zoom) = (18, 10, 3.3f);
                room.Face();
                for (int i = 0; i < 5; i++) yield return null;
                yield return new WaitForEndOfFrame();
                var t = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(folder, "window.png"), t.EncodeToPNG());
                // the hat's shadow against the bare floor on the other side: drawn straight to the window, which is not the way to a picture
                float Bright(Vector3 at)
                {
                    Vector3 p = room.eye.WorldToScreenPoint(at);
                    return t.GetPixel(Mathf.RoundToInt(p.x * t.width / Screen.width), Mathf.RoundToInt(p.y * t.height / Screen.height)).grayscale;
                }
                float shade = Bright(new Vector3(.6f, 0, -.72f)), bare = Bright(new Vector3(-.5f, 0, -.72f));
                Check("in a window the figure has its shadow", shade < bare * .9f, $"{shade:0.00} against {bare:0.00}");
                Destroy(t);
            }
            var ui = room.GetComponent<RoomUi>();
            yield return Screens(() => ui.Bring(true),
                ("room", () => { room.Select(0); (room.Turn, room.Height, room.Zoom) = (18, 10, 3.3f); room.Play(Movement.Idle); ui.Pick(room.Who.Worn(Slot.Coat)); }),
                ("room_night", () => { room.Select(1); room.SetLight(RoomLight.NightStreet); (room.Turn, room.Height, room.Zoom) = (-20, 12, 3.3f); room.Play(Movement.Idle); ui.Pick(room.Who.Worn(Slot.Jacket)); }),
                ("room_dress", () => { room.Select(4); room.SetLight(RoomLight.WarmRoom); room.Who.Apply("evening_dress"); (room.Turn, room.Height, room.Zoom) = (20, 8, 3.3f); ui.Pick(room.Who.Worn(Slot.Dress)); }));
        }

        /// <summary>The room with its controls, as on a screen: the panels are drawn by a second camera over the picture.</summary>
        protected IEnumerator Screens(Action bring, params (string name, Action set)[] shots)
        {
            var size = new Vector2Int(1600, 900);
            var whole = new RenderTexture(size.x, size.y, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var world = new RenderTexture(size.x, size.y, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var pane = new GameObject("Pane").AddComponent<Camera>();
            pane.transform.position = new Vector3(-2000, 2000, 0);
            pane.orthographic = true;
            pane.clearFlags = CameraClearFlags.SolidColor;
            pane.backgroundColor = Color.black;
            pane.targetTexture = whole;
            pane.enabled = false;
            var under = UiKit.Canvas(transform, "Picture", -100, false);
            var raw = UiKit.Node(under.transform, "World").gameObject.AddComponent<UnityEngine.UI.RawImage>().Fill();
            raw.texture = world;
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsInactive.Include))
            {
                if (!c.isRootCanvas) continue;
                c.renderMode = RenderMode.ScreenSpaceCamera;
                c.worldCamera = pane;
                c.planeDistance = c.sortingOrder < 0 ? 20 : 10;
            }
            foreach (var (name, set) in shots)
            {
                set();
                room.Face();
                room.Who.GetComponent<FigureMotion>().Snap(Movement.Idle, 0);
                for (int i = 0; i < 3; i++) { bring(); Canvas.ForceUpdateCanvases(); yield return null; }
                foreach (var t in FindObjectsByType<UnityEngine.UI.Text>(FindObjectsInactive.Exclude)) t.SetAllDirty();   // the letters as they are in the font's picture now
                Canvas.ForceUpdateCanvases();
                room.Aim();
                room.Shadows();
                room.eye.targetTexture = world;
                RenderTexture.active = world;
                GL.Clear(true, true, Color.black);
                room.eye.Render();
                pane.Render();
                RenderTexture.active = whole;
                var shot = new Texture2D(size.x, size.y, TextureFormat.RGB24, false);
                shot.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0);
                RenderTexture.active = null;
                room.eye.targetTexture = null;
                File.WriteAllBytes(Path.Combine(folder, name + ".png"), shot.EncodeToPNG());
                Destroy(shot);
            }
        }
    }
}
