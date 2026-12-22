using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using static Chicago.Characters.Designer.Widgets;

namespace Chicago.Characters.Designer
{
    /// <summary>
    /// U012: the Character Studio, the costume designer opened from the game's title. A panel beside the stage, with three
    /// pages: Create Citizen (a new person for the city's crowds, their roles and how often they turn up), Named Characters
    /// (how the story's people look, nothing else of them) and Manage (everything saved: edit, duplicate, delete, switch on or
    /// off, import, export). The designer's own controls dress the person on the stage; this panel says who they are.
    /// Saving draws the person's game sprites at once, as the city will show them.
    /// </summary>
    public class Studio : MonoBehaviour, StudioLink.IStudio
    {
        public enum Page { Create, Named, Manage }

        public const float Wide = 286;

        CharacterDesigner room;
        DesignerUi ui;
        RectTransform panel, body;
        readonly List<Press> presses = new();
        public Page Now { get; private set; } = Page.Create;

        // the person being made or changed
        public SavedCharacter Editing { get; private set; }
        InputField nameField;
        Text frequencyText, said;
        Slider frequency;
        readonly Dictionary<string, Slider> shape = new();
        SavedPhysique wanted;
        float reshapeAt = -1;
        bool quiet;
        string selected = "";   // Manage: the id picked; Named: the person picked
        bool reallyDelete;

        // the pixel figure as the city shows it
        RawImage live;
        Image original;
        Texture2D liveTexture;
        float nextLive;

        static readonly (string key, string title, float from, float to)[] Shape =
        {
            ("Height", "Height", .8f, 1.2f), ("Girth", "Build", .8f, 1.4f), ("Shoulders", "Shoulders", .85f, 1.15f), ("Legs", "Legs", .9f, 1.1f),
            ("Head", "Head", .9f, 1.12f), ("Jaw", "Jaw", .8f, 1.25f), ("Nose", "Nose, broad", .7f, 1.4f), ("NoseLength", "Nose, long", .7f, 1.4f),
            ("Ears", "Ears", .7f, 1.4f), ("Brow", "Brow, high", -1, 1)
        };

        public void Make(CharacterDesigner of, DesignerUi with)
        {
            room = of;
            ui = with;
            ui.Beside = Wide + 2;
            var canvas = (RectTransform)ui.Canvas;
            panel = Panel(canvas, "Studio", Vector2.zero, Vector2.up, new Vector2(DesignerUi.Left + 2, DesignerUi.Under + 2), new Vector2(DesignerUi.Left + 2 + Wide, 0));
            UiKit.Label(panel, "CHARACTER STUDIO", 16, UiKit.Gilt, UiKit.SerifBold).At(Vector2.up, new Vector2(10, 6), new Vector2(Wide - 20, 20));
            Tab(0, "Create citizen", Page.Create);
            Tab(1, "Named characters", Page.Named);
            Tab(2, "Manage", Page.Manage);
            presses.Add(Push(panel, 10, 52, Wide - 20, 20, "Back to the game", () => StudioLink.Close()));
            said = UiKit.Label(panel, "", 10, UiKit.Dim);
            said.rectTransform.anchorMin = Vector2.zero;
            said.rectTransform.anchorMax = Vector2.right;
            said.rectTransform.offsetMin = new Vector2(10, 4);
            said.rectTransform.offsetMax = new Vector2(-10, 44);
            said.horizontalOverflow = HorizontalWrapMode.Wrap;
            said.verticalOverflow = VerticalWrapMode.Truncate;
            body = UiKit.Node(panel, "Page");
            body.anchorMin = Vector2.zero;
            body.anchorMax = Vector2.one;
            body.offsetMin = new Vector2(0, 46);
            body.offsetMax = new Vector2(0, -78);
            NewCitizen(CitizenBases.All[2]);
            Open(Page.Create);
            StudioLink.Open = this;
        }

        void StudioLink.IStudio.Show(int page) => Open((Page)page);
        void StudioLink.IStudio.Named(string person) => PickNamed(person);
        bool StudioLink.IStudio.Citizen(string name, string from, string[] roles)
        {
            Open(Page.Create);
            NewCitizen(CitizenBases.Of(from));
            Editing.Name = name;
            Editing.Occupations = roles.ToList();
            Open(Page.Create);
            return SaveCitizen();
        }

        void Tab(int i, string text, Page p) => presses.Add(Push(panel, 10 + i * 89, 28, 87, 20, text, () => Open(p), () => Now == p, 10));

        public void Say(string text, bool trouble = false)
        {
            room.Say(text, trouble);
            said.text = text;
            said.color = trouble ? UiKit.Tired : UiKit.Dim;
        }

        // ------------------------------------------------------------------ pages

        public void Open(Page p)
        {
            Now = p;
            reallyDelete = false;
            Empty(body);
            shape.Clear();
            live = null;
            original = null;
            switch (p)
            {
                case Page.Create: MakeCreate(); break;
                case Page.Named: MakeNamed(); break;
                case Page.Manage: MakeManage(); break;
            }
        }

        float Line(float y, string text)
        {
            UiKit.Label(body, text, 13, UiKit.Gilt, UiKit.SerifBold).At(Vector2.up, new Vector2(10, y), new Vector2(Wide - 20, 18));
            return y + 20;
        }

        void MakeCreate()
        {
            bool named = Editing.Purpose == "named";
            if (named) NewCitizen(CitizenBases.All[2]);
            float y = Line(0, string.IsNullOrEmpty(Editing.Id) ? "A new citizen" : "Citizen: " + Editing.Name);
            UiKit.Label(body, "Name", 11, UiKit.Dim).At(Vector2.up, new Vector2(10, y), new Vector2(60, 20));
            nameField = Input(body, "Name", "needed");
            nameField.At(Vector2.up, new Vector2(70, y), new Vector2(Wide - 80, 20));
            nameField.text = Editing.Name;
            nameField.onValueChanged.AddListener(t => Editing.Name = t);
            y += 24;
            presses.Add(Push(body, 10, y, 133, 20, "Begin from…", AskBase));
            presses.Add(Push(body, 145, y, 131, 20, "New citizen", () => { NewCitizen(CitizenBases.All[2]); Open(Page.Create); }));
            y += 26;
            y = Line(y, "Roles in the city");
            for (int i = 0; i < Roles.All.Length; i++)
            {
                var r = Roles.All[i];
                presses.Add(Push(body, 10 + i % 2 * 134, y + i / 2 * 19, 132, 17, r.Title, () => Toggle(r.Id), () => Editing.Occupations.Contains(r.Id), 10));
            }
            y += (Roles.All.Length + 1) / 2 * 19 + 4;
            UiKit.Label(body, "How often", 11, UiKit.Dim).At(Vector2.up, new Vector2(10, y), new Vector2(70, 18));
            frequency = Slide(body, "How often", 0, 10, v => { if (!quiet) { Editing.SpawnWeight = v; Frequency(); } });
            frequency.At(Vector2.up, new Vector2(80, y), new Vector2(130, 18));
            frequencyText = UiKit.Label(body, "", 11, UiKit.Cream);
            frequencyText.At(Vector2.up, new Vector2(214, y), new Vector2(66, 18));
            y += 22;
            presses.Add(Push(body, 10, y, Wide - 20, 20, "", () => Editing.Enabled = !Editing.Enabled, () => Editing.Enabled).Named(p => p.Text.text = Editing.Enabled ? "In the city: yes (switched on)" : "In the city: no (switched off)"));
            y += 26;
            y = MakeShape(y);
            MakePreview(y, false);
            presses.Add(Push(body, 10, y + 66, Wide - 20, 22, "Save citizen and draw the sprites", () => SaveCitizen()).Chosen());
            quiet = true;
            frequency.value = Editing.SpawnWeight;
            quiet = false;
            Frequency();
        }

        float MakeShape(float y)
        {
            y = Line(y, "Build and face");
            for (int i = 0; i < Shape.Length; i++)
            {
                var (key, title, from, to) = Shape[i];
                float x = 10 + i % 2 * 134, at = y + i / 2 * 19;
                UiKit.Label(body, title, 9, UiKit.Dim).At(Vector2.up, new Vector2(x, at), new Vector2(56, 17));
                var s = Slide(body, title, from, to, v => { if (!quiet) Reshape(key, v); });
                s.At(Vector2.up, new Vector2(x + 56, at), new Vector2(74, 17));
                shape[key] = s;
            }
            ShowShape();
            return y + (Shape.Length + 1) / 2 * 19 + 4;
        }

        void MakePreview(float y, bool withOriginal)
        {
            UiKit.Label(body, withOriginal ? "Original      Yours, in the city" : "In the city", 10, UiKit.Dim).At(Vector2.up, new Vector2(10, y), new Vector2(Wide - 20, 14));
            if (withOriginal)
            {
                original = UiKit.Box(body, new Color(0, 0, 0, .35f));
                original.preserveAspect = true;
                original.At(Vector2.up, new Vector2(10, y + 14), new Vector2(48, 50));
            }
            var back = UiKit.Box(body, new Color(0, 0, 0, .35f));
            back.At(Vector2.up, new Vector2(withOriginal ? 64 : 10, y + 14), new Vector2(50, 50));
            live = new GameObject("Live", typeof(RectTransform)).AddComponent<RawImage>();
            live.transform.SetParent(back.transform, false);
            live.Fill();
            live.raycastTarget = false;
            nextLive = 0;
        }

        void MakeNamed()
        {
            float y = Line(0, "The story's people");
            UiKit.Label(body, "Only how they look changes: their name, words, voice, work and friends stay theirs.", 10, UiKit.Dim)
                .At(Vector2.up, new Vector2(10, y), new Vector2(Wide - 20, 26)).horizontalOverflow = HorizontalWrapMode.Wrap;
            y += 28;
            var rows = List(body, "Named", out _);
            ((RectTransform)rows.parent.parent).At(Vector2.up, new Vector2(10, y), new Vector2(Wide - 20, 150));
            var people = Roster.NamedPeople;
            rows.sizeDelta = new Vector2(0, people.Length * 19);
            for (int i = 0; i < people.Length; i++)
            {
                var (id, name, _) = people[i];
                bool changed = Roster.Profiles.Any(c => c.Purpose == "named" && c.Target == id);
                presses.Add(Push(rows, 2, i * 19 + 1, Wide - 34, 17, (changed ? "• " : "") + name, () => PickNamed(id), () => selected == id, 10, TextAnchor.MiddleLeft));
            }
            y += 156;
            if (Editing.Purpose != "named" || selected == "") { UiKit.Label(body, "Pick somebody to change how they look.", 11, UiKit.Dim).At(Vector2.up, new Vector2(10, y), new Vector2(Wide - 20, 18)); return; }
            y = MakeShape(y);
            MakePreview(y, true);
            var sheet = Appearances.ShippedSheet(selected);
            if (original != null && sheet != "" && Art.HasFigure(sheet)) original.sprite = Art.Frame("px/people/" + sheet, 10, 16, 40);
            presses.Add(Push(body, 10, y + 66, 133, 22, "Save the look", () => SaveNamed()).Chosen());
            presses.Add(Push(body, 145, y + 66, 131, 22, "Restore the original", RestoreNamed));
        }

        void MakeManage()
        {
            var all = Roster.Files.AllCharacters();
            float y = Line(0, $"Saved characters ({all.Count})");
            var rows = List(body, "Saved", out _);
            ((RectTransform)rows.parent.parent).At(Vector2.up, new Vector2(10, y), new Vector2(Wide - 20, 260));
            rows.sizeDelta = new Vector2(0, Mathf.Max(1, all.Count) * 32);
            if (all.Count == 0) UiKit.Label(rows, "Nothing has been saved yet.", 11, UiKit.Dim).At(Vector2.up, new Vector2(6, 4), new Vector2(240, 18));
            for (int i = 0; i < all.Count; i++)
            {
                var c = all[i];
                string what = c.Purpose == "named" ? "look of " + (Roster.NamedPeople.FirstOrDefault(n => n.id == c.Target).name ?? c.Target)
                    : c.Occupations.Count == 0 ? "no role yet" : string.Join(", ", c.Occupations.Select(o => Roles.Of(o)?.Title ?? o));
                var p = Push(rows, 2, i * 32 + 1, Wide - 34, 30, $"{c.Name}{(c.Enabled ? "" : "  (off)")}\n<size=9>{what}</size>", () => { selected = c.Id; reallyDelete = false; }, () => selected == c.Id, 11, TextAnchor.MiddleLeft);
                p.Text.supportRichText = true;
                presses.Add(p);
            }
            y += 266;
            void Act(int i, int row, string text, Action how) => presses.Add(Push(body, 10 + i * 89, y + row * 24, 87, 22, text, () => { if (selected != "" || row == 2) how(); else Say("Pick a character first.", true); }, null, 10));
            Act(0, 0, "Edit", Edit);
            Act(1, 0, "Duplicate", Duplicate);
            Act(2, 0, "Delete", Delete);
            Act(0, 1, "Switch on", () => Switch(true));
            Act(1, 1, "Switch off", () => Switch(false));
            Act(2, 1, "Export", Export);
            Act(0, 2, "Import", Import);
            Act(1, 2, "Paste in", Paste);
            Act(2, 2, "Export all", ExportAll);
            UiKit.Label(body, "Files: " + Roster.Files.Root, 9, UiKit.Dim).At(Vector2.up, new Vector2(10, y + 74), new Vector2(Wide - 20, 26)).horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        // ------------------------------------------------------------------ the person

        /// <summary>A new citizen, begun from a ready-made person.</summary>
        public void NewCitizen(CitizenBases.Base b)
        {
            int i = room.People.FindIndex(p => p.Definition.id == b.Character);
            if (i < 0) i = 0;
            if (i != room.Selected || room.LineUp) room.Select(i);
            Characters.Profiles.Begin(room.Who, room.catalog, b);
            Editing = new SavedCharacter { Name = "", BasedOn = room.Who.Definition.id, Base = b.Id, Purpose = "citizen", Enabled = true, SpawnWeight = 3, Occupations = new List<string> { room.Who.Definition.body == BodyTypes.Woman ? "pedestrian_w" : "pedestrian" } };
            room.Take(Editing, "");
            wanted = SavedPhysique.Of(room.Who.Definition);
            selected = "";
        }

        void AskBase()
        {
            var p = ui.Ask("Begin from a ready-made person", 450, 420);
            var rows = List(p, "Bases", out _);
            ((RectTransform)rows.parent.parent).At(Vector2.up, new Vector2(16, 40), new Vector2(418, 336));
            rows.sizeDelta = new Vector2(0, CitizenBases.All.Length * 22);
            for (int i = 0; i < CitizenBases.All.Length; i++)
            {
                var b = CitizenBases.All[i];
                Push(rows, 2, i * 22 + 1, 404, 20, b.Title, () =>
                {
                    ui.Close();
                    string name = Editing.Name;
                    var roles = Editing.Occupations.ToList();
                    var (weight, on, id) = (Editing.SpawnWeight, Editing.Enabled, Editing.Id);
                    NewCitizen(b);
                    (Editing.Name, Editing.SpawnWeight, Editing.Enabled, Editing.Id) = (name, weight, on, id);
                    if (!string.IsNullOrEmpty(id)) Editing.Occupations = roles;
                    Open(Page.Create);
                    Say($"Begun from: {b.Title}. Dress them with the controls on the left and right.");
                }, null, 12, TextAnchor.MiddleLeft);
            }
        }

        void Toggle(string role)
        {
            if (!Editing.Occupations.Remove(role)) Editing.Occupations.Add(role);
            var r = Roles.Of(role);
            if (Editing.Occupations.Contains(role) && (r.Body & room.Who.Definition.body) == 0) Say($"{r.Title}: the city only gives this role to a {(r.Body == BodyTypes.Woman ? "woman" : "man")}.", true);
        }

        void Frequency()
        {
            float w = Editing.SpawnWeight;
            frequencyText.text = w <= 0 ? "never" : w < 2 ? "seldom" : w < 5 ? "now and then" : w < 8 ? "often" : "very often";
        }

        void ShowShape()
        {
            quiet = true;
            var p = SavedPhysique.Of(room.Who.Definition);
            foreach (var (key, s) in shape) s.value = (float)typeof(SavedPhysique).GetField(key).GetValue(p);
            quiet = false;
        }

        void Reshape(string key, float v)
        {
            wanted ??= SavedPhysique.Of(room.Who.Definition);
            typeof(SavedPhysique).GetField(key).SetValue(wanted, v);
            reshapeAt = Time.unscaledTime + .12f;
        }

        /// <summary>The build and face asked for, on the figure, with everything they wear.</summary>
        void Reshaped()
        {
            reshapeAt = -1;
            var c = room.Character();
            c.Physique = wanted.Copy();
            Characters.Profiles.Dress(room.Who, room.catalog, c);
            room.Pixels.Forget();
        }

        void Update()
        {
            if (reshapeAt > 0 && Time.unscaledTime >= reshapeAt) Reshaped();
            Show(presses);
            if (live != null && Time.unscaledTime >= nextLive)
            {
                nextLive = Time.unscaledTime + .1f;
                room.Pixels.Live(room.Who, ref liveTexture, 180);
                live.texture = liveTexture;
            }
            if (room.Said != said.text && room.Said != "") { said.text = room.Said; said.color = room.Trouble ? UiKit.Tired : UiKit.Dim; }
        }

        void OnDestroy()
        {
            if (liveTexture != null) Destroy(liveTexture);
            if (ReferenceEquals(StudioLink.Open, this)) StudioLink.Open = null;
        }

        // ------------------------------------------------------------------ saving

        SavedCharacter Complete()
        {
            var c = room.Character();
            (c.Id, c.Name, c.Purpose, c.Target, c.Enabled, c.Base, c.SpawnWeight, c.Occupations, c.MaySpawn, c.Description) =
                (Editing.Id, (Editing.Name ?? "").Trim(), Editing.Purpose, Editing.Target, Editing.Enabled, Editing.Base, Editing.SpawnWeight, Editing.Occupations.ToList(), Editing.Enabled, Editing.Description ?? "");
            c.Physique = SavedPhysique.Of(room.Who.Definition);
            return c;
        }

        public bool SaveCitizen()
        {
            if (reshapeAt > 0) Reshaped();
            var c = Complete();
            if (c.Name == "") { Say("A citizen needs a name.", true); nameField?.Select(); return false; }
            if (c.Occupations.Count == 0) Say("No role: they are kept, but the city has no place for them yet.", true);
            return Keep(c, $"{c.Name} is saved; the city has their sprites" + (c.Enabled && c.Occupations.Count > 0 ? $" and will show them as {string.Join(", ", c.Occupations.Select(o => Roles.Of(o)?.Title.ToLowerInvariant() ?? o))}." : "."));
        }

        public bool SaveNamed()
        {
            if (reshapeAt > 0) Reshaped();
            var c = Complete();
            c.Purpose = "named";
            c.Occupations.Clear();
            c.Name = Roster.NamedPeople.FirstOrDefault(n => n.id == c.Target).name ?? c.Target;
            return Keep(c, $"{c.Name}'s new look is saved; they are the same person in the story.");
        }

        bool Keep(SavedCharacter c, string done)
        {
            try
            {
                Roster.Files.Keep(c);
                Editing = c;
                room.Take(c, Path.Combine(Roster.Files.Characters, c.Id + ".json"));
                Roster.Reload(true);   // the sprites, drawn now
                Say(done);
                if (Now == Page.Named) Open(Page.Named);
                return true;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                Say("Not saved: " + e.Message, true);
                return false;
            }
        }

        // ------------------------------------------------------------------ named

        public void PickNamed(string id)
        {
            selected = id;
            var had = Roster.Profiles.FirstOrDefault(c => c.Purpose == "named" && c.Target == id);
            var (_, name, woman) = Roster.NamedPeople.First(n => n.id == id);
            if (had != null) Load(had);
            else
            {
                string from = id switch { "danny" => "mercer", "rourke" => "rourke", "bird" => "bird", _ => woman ? "woman" : "man" };
                NewCitizen(CitizenBases.Of(from));
                Editing = new SavedCharacter { Name = name, BasedOn = room.Who.Definition.id, Purpose = "named", Target = id, Enabled = true, Base = from };
                room.Take(Editing, "");
                selected = id;
            }
            Open(Page.Named);
            Say(had != null ? $"{name}, as you made them. Restore the original to have their own picture back." : $"{name}: dress them, then save the look.");
        }

        void RestoreNamed()
        {
            var had = Roster.Profiles.Where(c => c.Purpose == "named" && c.Target == selected).ToList();
            foreach (var c in had) Roster.Files.Delete(c.Id);
            Roster.Reload(true);
            string name = Roster.NamedPeople.First(n => n.id == selected).name;
            PickNamed(selected);
            Say(had.Count > 0 ? $"{name} looks as they always did." : $"{name} already looks as they always did.");
        }

        // ------------------------------------------------------------------ manage

        SavedCharacter Picked() => Roster.Files.AllCharacters().FirstOrDefault(c => c.Id == selected);

        void Load(SavedCharacter c)
        {
            if (!room.LoadCharacter(Path.Combine(Roster.Files.Characters, c.Id + ".json"))) return;
            Editing = room.Notes;
            wanted = SavedPhysique.Of(room.Who.Definition);
        }

        void Edit()
        {
            var c = Picked();
            if (c == null) return;
            if (c.Purpose == "named") { PickNamed(c.Target); return; }
            Load(c);
            selected = "";
            Open(Page.Create);
            Say($"{c.Name}: change them, then save.");
        }

        void Duplicate()
        {
            var c = Picked();
            if (c == null) return;
            if (c.Purpose == "named") { Say("A named character has one look; duplicate a citizen instead.", true); return; }
            c.Id = "";
            c.Name += " (copy)";
            Roster.Files.Keep(c);
            selected = c.Id;
            Roster.Reload(true);
            Open(Page.Manage);
            Say($"Duplicated as \"{c.Name}\".");
        }

        void Delete()
        {
            var c = Picked();
            if (c == null) return;
            if (!reallyDelete) { reallyDelete = true; Say($"Press Delete again to delete \"{c.Name}\" for good.", true); return; }
            Roster.Files.Delete(c.Id);
            selected = "";
            Roster.Reload(true);
            Open(Page.Manage);
            Say($"\"{c.Name}\" is deleted" + (c.Purpose == "named" ? "; they look as they always did." : "; nobody in the city is them any more."));
        }

        void Switch(bool on)
        {
            var c = Picked();
            if (c == null) return;
            c.Enabled = on;
            c.MaySpawn = on;
            Roster.Files.Keep(c);
            Roster.Reload(true);
            Open(Page.Manage);
            Say($"\"{c.Name}\" is switched {(on ? "on" : "off")}.");
        }

        void Export()
        {
            var c = Picked();
            if (c == null) return;
            string path = Roster.Files.Out(c, "character-" + DesignFiles.Id(c.Name));
            GUIUtility.systemCopyBuffer = DesignFiles.Json(c);
            Say("Exported, and copied to the clipboard: " + path);
        }

        void ExportAll()
        {
            var all = new SavedCollection { Characters = Roster.Files.AllCharacters() };
            if (all.Characters.Count == 0) { Say("Nothing has been saved yet.", true); return; }
            string path = Roster.Files.Out(all, "all-characters");
            GUIUtility.systemCopyBuffer = DesignFiles.Json(all);
            Say($"{all.Characters.Count} exported, and copied to the clipboard: {path}");
        }

        void Import()
        {
            var p = ui.Ask("Import characters", 450, 420);
            UiKit.Label(p, "Files put in the Import folder:", 12, UiKit.Dim).At(Vector2.up, new Vector2(16, 36), new Vector2(418, 18));
            var files = DesignFiles.List(Roster.Files.Import);
            var rows = List(p, "Files", out _);
            ((RectTransform)rows.parent.parent).At(Vector2.up, new Vector2(16, 58), new Vector2(418, 316));
            rows.sizeDelta = new Vector2(0, Mathf.Max(1, files.Count) * 22);
            if (files.Count == 0) UiKit.Label(rows, "There is nothing in the Import folder.", 12, UiKit.Dim).At(Vector2.up, new Vector2(8, 4), new Vector2(380, 18));
            for (int i = 0; i < files.Count; i++)
            {
                string path = files[i].path;
                Push(rows, 2, i * 22 + 1, 404, 20, files[i].name, () => { ui.Close(); TakeIn(() => File.ReadAllText(path)); }, null, 12, TextAnchor.MiddleLeft);
            }
            Push(p, 16, 386, 140, 22, "Show the folder", () => Application.OpenURL("file:///" + Roster.Files.Import.Replace('\\', '/').Replace(" ", "%20")));
        }

        void Paste() => TakeIn(() => GUIUtility.systemCopyBuffer ?? "");

        void TakeIn(Func<string> text)
        {
            try
            {
                var (paths, kept) = Roster.Files.TakeIn(text());
                if (paths.Count == 0) throw new FormatException("there is nothing in it");
                Roster.Reload(true);
                Open(Page.Manage);
                Say($"Imported {paths.Count}" + (kept > 0 ? $"; {kept} beside one of the same name that was different" : "") + ".");
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException) { Say("Not imported: " + e.Message, true); }
        }
    }

    static class StudioPresses
    {
        public static Press Chosen(this Press p)
        {
            p.Back.color = Widgets.Chosen;
            p.On = () => true;
            return p;
        }

        public static Press Named(this Press p, Action<Press> how)
        {
            var on = p.On;
            p.On = () => { how(p); return on(); };
            return p;
        }
    }
}
