using System.Collections.Generic;
using System.Linq;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U004: the city going on around Danny - the newsboys at the stands calling the evening paper's headline, the paper
    /// itself (Newspaper.Today, from what really happened), and the small street scenes (StreetScenes) that play out near him
    /// and end by themselves.
    /// </summary>
    public partial class Game
    {
        class Stand { public Vector2 Pos; public Person Boy; public float Call; }
        readonly List<Stand> stands = new();

        class Playing
        {
            public StreetScenes.Scene Scene;
            public Dictionary<string, Person> Cast = new();
            public Dictionary<Person, (Vector2 to, bool run, bool leave)> Going = new();
            public Vector2 At, Away;
            public float T;
            public int Next;
        }
        Playing scene;
        float sceneIn = 45f;
        Transform cityActors;
        readonly Stack<Person> sceneSpare = new();
        Newspaper.Edition paper;
        int paperFor = -1;
        float paperAt;

        public string SceneNow => scene?.Scene.Id;
        public Vector2 SceneAt => scene?.At ?? Vector2.zero;
        public Newspaper.Edition TodaysPaper => Paper();

        void MakeCity(Transform actors)
        {
            cityActors = actors;
            foreach (var p in city.Data.props.Where(p => p.kind == "props/newsstand"))
            {
                var at = p.pos + new Vector2(30, 6);
                var boy = new Person(actors, "newsboy", "characters/boy", Appearances.Of("characters/boy", (int)p.pos.x), (int)p.pos.x) { OnPavement = true };
                boy.Place(at, -Mathf.PI * .5f);
                stands.Add(new Stand { Pos = p.pos, Boy = boy, Call = 4f });
            }
            Talk.Context += x =>
            {
                x.Paper = Paper();
                x.Scene = SceneNow ?? "";
            };
            Talk.Did += (who, page) =>
            {
                foreach (var e in page.Effects)
                    if (e.Key == "scene" && scene != null)
                    {
                        if (!Rackets.Scenes.TryGetValue(scene.Scene.Id, out var rec)) Rackets.Scenes[scene.Scene.Id] = rec = new Rackets.SceneRecord();
                        rec.Outcome = e.Value;
                        rec.Night = Rackets.Night;
                        // helped, the scene winds up: the people go their way
                        scene.T = Mathf.Max(scene.T, scene.Scene.Script.Where(b => b.What == "leave").Select(b => b.T).DefaultIfEmpty(scene.T).Min() - .5f);
                        scene.Next = System.Array.FindIndex(scene.Scene.Script, b => b.T >= scene.T);
                        if (scene.Next < 0) scene.Next = scene.Scene.Script.Length;
                    }
            };
        }

        /// <summary>Tonight's paper (made once an evening, and again if something big happened since).</summary>
        Newspaper.Edition Paper()
        {
            if (paper != null && paperFor == Rackets.Night && Time.time - paperAt < 60f) return paper;
            var happened = Incidents.Log.Where(i => Clock.Minute - i.Minute < 24 * 60).Select(i => new Newspaper.Happening
            {
                Kind = i.Kind switch { "drive-by" => "drive_by", "run down" => "ran_down", "wreck" => "crash", _ => i.Kind },
                District = i.District, Night = Rackets.Night, Shots = i.Shots, Hits = i.Hits, Victim = i.Victim
            }).ToList();
            paper = Newspaper.Today(Rackets, happened, Weather.Rain > .3f ? "rain" : Weather.Fog > .3f ? "fog" : "clear");
            paperFor = Rackets.Night;
            paperAt = Time.time;
            return paper;
        }

        // ------------------------------------------------------------------ every step

        void TickCity(float dt, bool playing)
        {
            bool outside = Rooms.Current == null;
            foreach (var s in stands)
            {
                bool open = Clock.Hour is >= 6f and < 22f;
                s.Boy.Active = open;
                if (!open) continue;
                s.Boy.Tick(dt);
                if (!playing || !outside) continue;
                float far = (Player.Pos - s.Pos).magnitude;
                if (far > 420f) continue;
                if (far < 300f) s.Boy.Glance(Player.Pos, 1f);
                if ((s.Call -= dt) > 0) continue;
                s.Call = 11f + (s.Pos.x % 5);
                string call = Paper().Call;
                hud.Say(s.Boy, call);
                s.Boy.Act("talk", 1.5f);
                string v = "voice/news/" + Talk.Slug(call);
                if (sounds.Clip(v) != null) sounds.PlayAt(v, s.Boy.Pos, -6f, 1f, 700f, Bus.Voice);
            }
            TickScene(dt, playing && outside);
        }

        void TickScene(float dt, bool outside)
        {
            if (scene == null)
            {
                if (!outside || Player.Car != null || Police.Wanted > 0 || Talk.Going) return;
                if ((sceneIn -= dt) > 0) return;
                sceneIn = 70f + Random.value * 60f;
                StartScene();
                return;
            }
            scene.T += dt;
            foreach (var p in scene.Cast.Values) p.Tick(dt);
            if (!Talk.Going || !Talk.Who.StartsWith("scene:"))
                while (scene.Next < scene.Scene.Script.Length && scene.Scene.Script[scene.Next].T <= scene.T) Beat(scene.Scene.Script[scene.Next++]);
            foreach (var kv in scene.Going.ToList())
            {
                var (to, run, leave) = kv.Value;
                var p = kv.Key;
                Vector2 d = to - p.Pos;
                if (d.magnitude < 8f) { p.Move = Vector2.zero; scene.Going.Remove(p); if (leave) p.Active = false; continue; }
                p.Move = d.normalized * (run ? 1f : .6f);
                p.Running = run;
                p.AimPoint = to;
            }
            // done: everyone gone, or Danny long gone
            bool over = scene.Next >= scene.Scene.Script.Length && scene.Going.Count == 0 || (Player.Pos - scene.At).magnitude > 1600f;
            if (over) EndScene();
        }

        void Beat(StreetScenes.Beat b)
        {
            if (!scene.Cast.TryGetValue(b.Who, out var p) || !p.Active || p.Down) return;
            switch (b.What)
            {
                case "say":
                    string text = b.Text == "@talk" ? StreetScenes.StreetTalk(Rackets) : b.Text;
                    if ((p.Pos - Player.Pos).magnitude < 700f) hud.Say(p, text);
                    string v = "voice/street/" + Talk.Slug(text);
                    if (sounds.Clip(v) != null) sounds.PlayAt(v, p.Pos, -5f, 1f, 650f, Bus.Voice);
                    break;
                case "greet":
                    if ((p.Pos - Player.Pos).magnitude < 220f) { p.Glance(Player.Pos, 2f); hud.Say(p, b.Text); }
                    break;
                case "act": p.Act(b.Text, b.Text == "dance" ? 12f : b.Text == "talk" ? 6f : 2.5f); break;
                case "glance": p.Glance(scene.At + new Vector2(200, 0), 3f); break;
                case "walk": scene.Going[p] = (scene.At + new Vector2(b.X, b.Y), false, false); break;
                case "run": scene.Going[p] = (scene.Away + (scene.Away - scene.At).normalized * 300f, true, true); break;
                case "leave": scene.Going[p] = (scene.Away, false, true); break;
            }
        }

        /// <summary>A scene that suits the hour, the weather and the night, on the pavement ahead of Danny but not on top of him.</summary>
        /// <summary>For the smoke run: this scene, now.</summary>
        public bool PlayScene(string id) { EndScene(); StartScene(id); return scene != null; }

        void StartScene(string only = null)
        {
            float minute = Mathf.Repeat(Clock.Minute, 24 * 60);
            bool InHours(StreetScenes.Scene s) => s.To > 24 * 60 ? minute >= s.From || minute < s.To - 24 * 60 : minute >= s.From && minute < s.To;
            var fit = StreetScenes.All.Where(s => only != null ? s.Id == only : InHours(s) && (!s.Dry || Weather.Rain < .3f)
                && (!Rackets.Scenes.TryGetValue(s.Id, out var rec) || Rackets.Night - rec.Night >= s.Every)).ToList();
            if (fit.Count == 0) return;
            var pick = fit[Random.Range(0, fit.Count)];
            // a point on a walking route 260-480 px off, and somewhere further along it to leave by
            Vector2 best = Vector2.zero, away = Vector2.zero;
            float bestScore = float.MaxValue;
            // in sight: inside the view, clear of its edges (and of the minimap in the lower left)
            var view = View.View;
            var sight = Rect.MinMaxRect(view.xMin + view.width * .22f, view.yMin + view.height * .15f, view.xMax - view.width * .12f, view.yMax - view.height * .2f);
            foreach (var route in city.Data.walk_routes)
                for (int i = 0; i + 1 < route.Length; i++)
                {
                    // along each stretch of pavement, every 40 px
                    Vector2 a = route[i], b = route[i + 1];
                    int steps = Mathf.Max(1, Mathf.CeilToInt((b - a).magnitude / 40f));
                    for (int k = 0; k < steps; k++)
                    {
                        Vector2 q = Vector2.Lerp(a, b, k / (float)steps);
                        float d = (q - Player.Pos).magnitude;
                        if (d < 200f || d > 520f || !Map.Grow(view, -50f).Contains(q)) continue;
                        float score = Mathf.Abs(d - 340f) + Random.value * 120f + (sight.Contains(q) ? 0 : 400f);
                        if (score < bestScore && Rooms.At(q) == null)
                        {
                            bestScore = score;
                            best = q;
                            away = route[(i + 1 + route.Length / 4) % route.Length];
                        }
                    }
                }
            if (bestScore == float.MaxValue) return;
            if ((away - best).magnitude < 200f) away = best + (best - Player.Pos).normalized * 500f;
            scene = new Playing { Scene = pick, At = best, Away = away };
            int seed = Draw.Hash(pick.Id, Rackets.Night, (int)Clock.Minute);
            foreach (var (role, look, x, y) in pick.Cast)
            {
                Person p;
                string fig = Appearances.Of(look, seed + role.GetHashCode());
                if (sceneSpare.Count > 0) { p = sceneSpare.Pop(); p.Dress(look, fig, seed, false); }
                else p = new Person(cityActors, "scene", look, fig, seed);
                p.OnPavement = true;
                p.Place(best + new Vector2(x, y), 0);
                scene.Cast[role] = p;
            }
            // they face each other, or the street
            foreach (var p in scene.Cast.Values)
            {
                var other = scene.Cast.Values.FirstOrDefault(o => o != p);
                p.AimPoint = other != null ? other.Pos : Player.Pos;
            }
            if (!Rackets.Scenes.TryGetValue(pick.Id, out var r)) Rackets.Scenes[pick.Id] = r = new Rackets.SceneRecord();
            r.Night = Rackets.Night;
            r.Times++;
            Debug.Log($"[scene] {pick.Title} at {best} (view {View.View})");
        }

        void EndScene()
        {
            if (scene == null) return;
            foreach (var p in scene.Cast.Values) { p.Move = Vector2.zero; p.Active = false; sceneSpare.Push(p); }
            scene = null;
        }

        /// <summary>The one in a scene Danny may speak to, when he is close.</summary>
        Person SceneTalker(out string prompt)
        {
            prompt = "";
            if (scene == null || scene.Scene.Talker == "" || !scene.Cast.TryGetValue(scene.Scene.Talker, out var p) || !p.Active || p.Down || scene.Going.ContainsKey(p)) return null;
            if ((p.Pos - Player.Pos).magnitude > 46f) return null;
            prompt = "E   " + scene.Scene.Prompt;
            return p;
        }

        bool CityInteract()
        {
            if (Rooms.Current != null) return false;
            var talker = SceneTalker(out _);
            if (talker != null) { talker.AimPoint = Player.Pos; Talk.With("scene:" + scene.Scene.Id, null); return true; }
            if (NearStand() != null) { Talk.With("newsstand", null); return true; }
            return false;
        }

        string CityPrompt(out Vector2? ring)
        {
            ring = null;
            if (Rooms.Current != null) return "";
            var talker = SceneTalker(out var prompt);
            if (talker != null) { ring = talker.Pos; return prompt; }
            var s = NearStand();
            if (s != null) { ring = s.Pos; return Rackets.PaperNight == Rackets.Night ? "E   Read the Ledger again" : "E   Look at the evening paper"; }
            return "";
        }

        static readonly Dictionary<string, string[]> Shouts = new()
        {
            ["start"] = new[] { "Fight! Fight!", "Hey! Somebody get a cop!", "Go on, give it to him!" },
            ["blow"] = new[] { "Ooh!", "Right in the kisser!", "Hit him back!" },
            ["won"] = new[] { "That's the stuff!", "Out cold. Somebody get him some water.", "Show's over, folks." },
            ["lost"] = new[] { "Down he goes!", "He's had it.", "Somebody get a doctor." },
            ["shot"] = new[] { "Get down!", "Somebody's shooting!", "Get inside!" },
            ["crash"] = new[] { "Did you see that?", "Somebody call an ambulance!", "Lord, look at that car." },
            ["arrest"] = new[] { "They got him!", "What'd he do?", "Serves him right, I bet." },
        };
        float shoutedAt;

        /// <summary>U004: something happens in the street: those near turn to look; now and then one of them says so.</summary>
        void Onlookers(Vector2 at, string what)
        {
            Person shouter = null;
            float best = float.MaxValue;
            foreach (var p in Life.Everyone())
            {
                var b = p.Body;
                if (!b.Active || b.Down) continue;
                float d = (b.Pos - at).magnitude;
                if (d > 460f) continue;
                b.Glance(at, what == "start" ? 8f : 4f);
                if (what is "won" or "lost" && (b.Seed() & 3) == 0) b.Act(what == "won" ? "cheer" : "slump", 1.5f);
                else if (what is "blow" or "shot" or "crash" && d < 260f) b.Act("flinch", .4f);
                if (d > 60f && d < best) { best = d; shouter = b; }
            }
            if (shouter == null || Time.time - shoutedAt < 2.5f || !Shouts.TryGetValue(what, out var lines)) return;
            shoutedAt = Time.time;
            Aloud(shouter, lines[Random.Range(0, lines.Length)]);
        }

        /// <summary>U004: words over somebody's head, and their recording if there is one (voice/street/&lt;slug&gt;).</summary>
        void Aloud(Person who, string text)
        {
            hud.Say(who, text);
            string v = "voice/street/" + Talk.Slug(text);
            if (sounds.Clip(v) != null) sounds.PlayAt(v, who.Pos, -4f, 1f, 650f, Bus.Voice);
        }

        Stand NearStand() => stands.FirstOrDefault(s => (s.Pos - Player.Pos).magnitude < 52f);

        void DrawCity()
        {
            foreach (var s in stands) if (s.Boy.Active) s.Boy.Draw(city, View, light);
            if (scene != null) foreach (var p in scene.Cast.Values) if (p.Active) p.Draw(city, View, light);
        }

        void ResetCity()
        {
            EndScene();
            sceneIn = 40f;
            paper = null;
        }
    }
}
