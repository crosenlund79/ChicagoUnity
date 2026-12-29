using System.Collections.Generic;
using System.Linq;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U015: the houses that come and go. The ledger (Rackets.Lots) says what stands on each lot; this puts it there, moves it
    /// on when nobody is looking, and gives a building site its men, its noise and its brazier.
    /// </summary>
    public partial class Game
    {
        class Site
        {
            public Properties.Plot Plot;
            public int Index;
            public Transform Solids;
            public LotView View;
            /// <summary>What was last put there: the stage, and how far along.</summary>
            public string Shown = "";
        }

        /// <summary>How far off Danny must be before a house may change, in map pixels: well out of any view he can have.</summary>
        const float LotFar = 1800f;
        readonly List<Site> lotSites = new();
        readonly List<Person> crew = new();
        Person foreman;
        Site crewAt;
        int crewHere;
        float lotsDue, siteNoise, mixerNoise;

        bool IsLot(int building) => lotSites.Exists(s => s.Index == building);

        /// <summary>Which houses may change: known before the first street is drawn.</summary>
        void FindLots()
        {
            foreach (var plot in Properties.Plots)
            {
                var plan = data.rooms.FirstOrDefault(r => r.id == plot.Id)?.plan;   // by its record: the plan's own id is another (bld/...)
                if (plan == null) { Debug.LogWarning($"No house {plot.Id}: that lot stays as it is."); continue; }
                lotSites.Add(new Site { Plot = plot, Index = plan.building });
            }
            city.Reserve(lotSites.Select(s => s.Index));
        }

        Site SiteOf(string id) => lotSites.Find(s => s.Plot.Id == id);
        string StageOf(Site s) => Rackets.Lots.Get(s.Plot.Id)?.Stage ?? Properties.Standing;

        /// <summary>The lot as the ledger has it.</summary>
        void SetLot(Site s)
        {
            var lot = Rackets.Lots.Get(s.Plot.Id);
            if (lot == null) return;
            float k = Rackets.Lots.Progress(lot, Rackets.Night);
            string shown = lot.Stage + (lot.Stage == Properties.Building ? k < .45f ? "1" : k < .8f ? "2" : "3" : "");
            if (shown == s.Shown) return;
            s.Shown = shown;
            s.View = LotView.Make(s.Plot, data.buildings[s.Index], lot.Stage, k);
            city.Change(s.Index, s.View);
            if (s.Solids != null) Destroy(s.Solids.gameObject);
            s.Solids = s.View != null && s.View.Open ? s.View.Solids(city.Root) : null;
            Rooms.Alter(s.Index, lot.Stage == Properties.Standing ? null : Properties.DoorWords(s.Plot, lot.Stage), Properties.Open(lot.Stage));
            if (crewAt == s) SendCrewHome();
            Physics2D.SyncTransforms();
        }

        void BeginLots()
        {
            SendCrewHome();
            Rackets.Lots.Begin(Rackets.Night);
            foreach (var s in lotSites) SetLot(s);
            lotsDue = 5f;
        }

        /// <summary>Nobody can see it change: Danny is far off, or indoors somewhere else; and nothing of his is going on there.</summary>
        bool Unseen(Site s)
        {
            if (Rooms.Current != null && Rooms.Current.Data.building == s.Index) return false;
            if (enc != null && enc.Lot == s || Rackets.Living.Jobs.Exists(j => j.Place == "site:" + s.Plot.Id || j.Place == s.Plot.Id)) return false;
            Vector2 mid = data.buildings[s.Index].rect.center;
            return (mid - Below.Up(Player.Pos)).magnitude > (Rooms.Current != null ? 700f : LotFar);
        }

        bool MoveOn(Site s)
        {
            var lot = Rackets.Lots.Get(s.Plot.Id);
            if (lot == null) return false;
            bool due = Rackets.Lots.Due(lot, Rackets.Night);
            if (due) Rackets.Lots.Advance(lot, Rackets.Night);
            SetLot(s);
            return due;
        }

        /// <summary>He slept: what was due has happened, and the one nearest home is mentioned.</summary>
        void LotsOvernight(List<string> news)
        {
            foreach (var s in lotSites)
            {
                if (Rackets.Living.Jobs.Exists(j => j.Place == "site:" + s.Plot.Id)) continue;
                if (Rooms.Current != null && Rooms.Current.Data.building == s.Index) continue;
                if (MoveOn(s) && news.Count < 2) news.Add(Properties.Words(s.Plot, StageOf(s)));
            }
        }

        void TickLots(float dt, bool playing)
        {
            if ((lotsDue -= dt) <= 0) { lotsDue = 3f; if (playing) foreach (var s in lotSites) if (Unseen(s)) MoveOn(s); }
            TickCrew(dt, playing);
        }

        // ------------------------------------------------------------------ the men on it

        void SendCrewHome()
        {
            foreach (var p in crew) if (!p.Down) p.Active = false;
            if (foreman != null && !foreman.Down) foreman.Active = false;
            crewAt = null;
        }

        void TickCrew(float dt, bool playing)
        {
            Site near = null;
            float best = 1100f;
            if (Rooms.Current == null)
                foreach (var s in lotSites)
                {
                    if (s.View == null || !s.View.Open) continue;
                    float d = (s.View.Yard - Player.Pos).magnitude;
                    if (d < best) { best = d; near = s; }
                }
            if (near != crewAt)
            {
                // they come and go out of sight
                if (crewAt != null && View.View.Contains(crewAt.View.Yard)) return;
                SendCrewHome();
                if (near == null) return;
                crewAt = near;
                Muster(near);
            }
            if (crewAt == null) return;
            bool work = Clock.Hour is >= 7f and < 18f;
            bool dark = enc != null && enc.Lot == crewAt;
            foreach (var p in crew.Take(crewHere))
            {
                if (p.Down) continue;
                if (p.Active != work && !View.View.Contains(p.Pos)) p.Active = work;
                if (!p.Active) continue;
                p.Tick(dt);
                if (p.Gesture == "") p.Act("work", 4f + p.Pos.x % 3);
            }
            if (foreman != null && !foreman.Down)
            {
                bool there = Clock.Hour is >= 7f and < 23f && !dark;
                if (foreman.Active != there && !View.View.Contains(foreman.Pos)) foreman.Active = there;
                if (foreman.Active) { foreman.Tick(dt); if (best < 130f) foreman.Glance(Player.Pos, 1f); }
            }
            if (!playing || !work || !crew.Exists(p => p.Active)) return;
            bool building = StageOf(crewAt) == Properties.Building;
            if ((siteNoise -= dt) <= 0)
            {
                siteNoise = 1.6f + Random.value * 3.2f;
                var at = crew.Find(p => p.Active).Pos;
                sounds.PlayAt(Near(building ? Random.value < .3f ? "site/saw" : "site/hammer" : "site/rubble"), at, -7f, .95f + Random.value * .1f, 900f);
            }
            if (building && (mixerNoise -= dt) <= 0) { mixerNoise = sounds.Has("site/mixer") ? 9.5f : 5.4f; sounds.PlayAt(Near("site/mixer"), crewAt.View.Mixer, -9f, 1f, 800f); }
        }

        void Muster(Site s)
        {
            var v = s.View;
            Vector2[] at = StageOf(s) == Properties.Building
                ? new[] { v.Mixer - (v.Mixer - v.Yard).normalized * 40f, v.Pit + new Vector2(0, 34f), v.Corner }
                : new[] { v.Yard, v.Corner, v.Gate + v.In * 30f };
            crewHere = 0;
            Vector2 post = v.Gate + v.In * 8f + new Vector2(22f, 0);   // the foreman's
            post = v.Stand(post) ?? post;
            var stood = new List<Vector2> { post };
            for (int i = 0, wanted = 0; wanted < 3; wanted++)
            {
                if (v.Stand(at[wanted], stood) is not { } spot) continue;   // a small lot is a small crew
                stood.Add(spot);
                int seed = Draw.Hash("crew", s.Plot.Id, i);
                if (crew.Count <= i) crew.Add(new Person(cityActors, "builder", "characters/worker", Appearances.Of("characters/worker", seed), seed));
                var p = crew[i];
                if (p.Down) { p = crew[i] = new Person(cityActors, "builder", "characters/worker", Appearances.Of("characters/worker", seed), seed); }
                p.Dress("characters/worker", Appearances.Of("characters/worker", seed), seed, false);
                p.Place(spot, MapMath.Angle((wanted == 0 ? v.Mixer : v.Pit) - spot + new Vector2(.1f, .1f)));
                p.Active = Clock.Hour is >= 7f and < 18f;
                i++;
                crewHere = i;
            }
            if (foreman == null || foreman.Down) foreman = new Person(cityActors, "foreman", "characters/foreman", Appearances.Of("characters/foreman", 77), 77);
            foreman.Place(post, MapMath.Angle(-v.In));
            foreman.Active = Clock.Hour is >= 7f and < 23f;
        }

        void DrawLots()
        {
            foreach (var p in crew) if (p.Active) p.Draw(city, View, light);
            if (foreman != null && foreman.Active) foreman.Draw(city, View, light);
            if (Rooms.Level < 0) return;
            foreach (var s in lotSites)
                if (s.View != null)
                    foreach (var piece in s.View.Pieces)
                        if (piece.Light) light.Add(piece.At, 150f, new Color(1f, .58f, .26f), (.8f + .12f * Mathf.Sin(Time.time * 7.3f + piece.At.x)) * sky.Lamps);
        }

        void LotTargets(Vector2 me)
        {
            if (foreman != null && foreman.Active && !foreman.Down) Add(TargetKind.Contact, foreman, foreman.Pos, (foreman.Pos - me).magnitude, 46f, 0, "Talk to the foreman");
            foreach (var s in lotSites)
            {
                if (s.View == null || StageOf(s) == Properties.New) continue;
                Vector2 bill = s.View.Outside - s.View.In * 2f + (s.View.Open ? new Vector2(52f, 0) : new Vector2(26f, 0));
                float d = (bill - me).magnitude;
                if (d < 120f) Add(TargetKind.Living, new LivingAct { What = "bill", Id = s.Plot.Id }, bill, d, 34f, .3f, "Read the bill");
            }
        }

        void ReadBill(string id)
        {
            var s = SiteOf(id);
            var lot = Rackets.Lots.Get(id);
            int left = Mathf.Max(1, Properties.Lasts(s.Plot, lot.Stage) - (Rackets.Night - lot.Since));
            hud.Notice(lot.Stage switch
            {
                Properties.Closed => $"CONDEMNED. Property of {s.Plot.Owner}. To be pulled down.",
                Properties.Rubble => $"DANGER. DEMOLITION. Site cleared for {s.Plot.Owner}.",
                _ => $"COMING SOON: {s.Plot.Becomes.ToUpperInvariant()}. {s.Plot.Owner}. {(left <= 2 ? "OPENING THIS WEEK." : "")}"
            });
        }
    }
}
