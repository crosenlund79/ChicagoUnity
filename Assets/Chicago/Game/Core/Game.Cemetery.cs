using System.Collections.Generic;
using System.Linq;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U008: the people of Greenlawn, and only while Danny is near enough to see them: the groundskeeper going from grave to
    /// grave with his rake by day and locking nothing at dusk; visitors who come in at a gate, stand a while at one stone and
    /// go; now and then a funeral, a few people in black round a new grave by day. A shot fired near sends them all running
    /// for the gates. Nothing here is saved: who is in a cemetery at an hour is the hour's business. The headstones can be
    /// read, each its own.
    /// </summary>
    public partial class Game
    {
        class Mourner
        {
            public Person Body;
            public readonly List<Vector2> Route = new();
            public int Step;
            public float Stay, T;
            public Vector2 Grave;
            public bool Keeper, Leaving, Funeral;
        }

        readonly List<Mourner> mourners = new();
        float cemeteryDue, frightAt = -99f;
        int funeralNight = -1;
        readonly System.Random graveRng = new(1932);

        void MakeCemetery() => gunfire.Shot += (at, _) => { if (Cemetery.Grounds.width > 0 && Map.Grow(Cemetery.Grounds, 260f).Contains(at)) frightAt = Time.time; };

        void BeginCemetery()
        {
            foreach (var m in mourners) m.Body.Destroy();
            mourners.Clear();
            cemeteryDue = 0;
            funeralNight = -1;
        }

        static bool Daytime(float hour) => hour is >= 7.5f and < 19.5f;

        void TickCemetery(float dt, bool playing)
        {
            if (Cemetery.Graves.Length == 0) return;
            bool near = playing && Rooms.Current == null && Map.Grow(Cemetery.Grounds, 700f).Contains(Player.Pos);
            bool afraid = Time.time - frightAt < 20f;
            for (int i = mourners.Count - 1; i >= 0; i--)
            {
                var m = mourners[i];
                if (!near) { m.Body.Destroy(); mourners.RemoveAt(i); continue; }
                if (afraid && !m.Leaving) Leave(m, true);
                if (Walk(m, dt)) { m.Body.Destroy(); mourners.RemoveAt(i); }
            }
            if (!near || afraid || (cemeteryDue -= dt) > 0) return;
            cemeteryDue = 4f;
            float hour = Clock.Hour;
            bool day = Daytime(hour), rain = Weather.RainStrength > .05f;
            // the groundskeeper, by day and into the dusk
            if ((day || hour is >= 19.5f and < 20.5f) && !rain && !mourners.Any(m => m.Keeper)) Arrive(true, false);
            // a funeral, one day in three, late morning to mid-afternoon
            if (day && hour is >= 10f and < 15f && Rackets.Night % 3 == 1 && funeralNight != Rackets.Night && !View.View.Contains(OutsideGate(Cemetery.EastGate)))
            {
                funeralNight = Rackets.Night;
                Funeral();
            }
            // visitors: a few by day, fewer into the evening, hardly anybody at night (and never in the rain at night)
            int most = day ? 3 : hour is >= 19.5f and < 22f ? 1 : 0;
            if (rain) most = Mathf.Min(most, 1);
            if (mourners.Count(m => !m.Keeper && !m.Funeral) < most && graveRng.NextDouble() < (day ? .35 : .12)) Arrive(false, false);
        }

        Vector2 OutsideGate(Vector2 gate)
        {
            if (gate == Cemetery.EastGate) return gate + Vector2.right * 40f;
            return gate + (gate == Cemetery.NorthGate ? Vector2.down : Vector2.up) * 40f;
        }

        Vector2 GateFor(Vector2 grave)
        {
            var gates = new[] { Cemetery.EastGate, Cemetery.NorthGate, Cemetery.SouthGate };
            return gates.OrderBy(g => (g - grave).sqrMagnitude).First();
        }

        float Lane => Cemetery.Centre.x + 26f * (Cemetery.Grounds.width / 669f);

        /// <summary>From a gate (or where they stand) to a grave along the walks, then along the turf between the rows, clear of the stones.</summary>
        void RouteTo(Mourner m, Vector2 from, Vector2 to)
        {
            float lane = Lane;
            m.Route.Clear();
            m.Step = 0;
            if (from == Cemetery.EastGate) { m.Route.Add(from); m.Route.Add(new Vector2(Cemetery.Grounds.xMax - 12f, Cemetery.Centre.y)); m.Route.Add(new Vector2(lane, Cemetery.Centre.y)); }
            else if (from == Cemetery.NorthGate || from == Cemetery.SouthGate) { m.Route.Add(from); m.Route.Add(new Vector2(lane, Mathf.Clamp(from.y, Cemetery.Grounds.yMin + 14f, Cemetery.Grounds.yMax - 14f))); }
            else m.Route.Add(new Vector2(lane, from.y));
            m.Route.Add(new Vector2(lane, to.y));
            m.Route.Add(to);
        }

        void Arrive(bool keeper, bool funeral, Vector2? grave = null, int n = 0, Vector2? through = null)
        {
            var g = grave ?? Cemetery.Graves[graveRng.Next(Cemetery.Graves.Length)];
            var gate = through ?? GateFor(g);
            // the groundskeeper is already somewhere in the grounds; others come in at a gate, out of sight
            Vector2 start = keeper ? Cemetery.Graves[graveRng.Next(Cemetery.Graves.Length)] : OutsideGate(gate) + (OutsideGate(gate) - gate).normalized * (n * 14f);
            if (!keeper && View.View.Contains(start)) return;
            string look = keeper ? "characters/worker" : funeral ? (n % 2 == 0 ? "characters/patron_man" : "characters/lady") : graveRng.Next(3) == 0 ? "characters/patron_man" : graveRng.Next(2) == 0 ? "characters/lady" : "characters/patron_woman";
            int seed = keeper ? 4711 : 7000 + graveRng.Next(5000);
            var body = new Person(worksParent, keeper ? "groundskeeper" : "visitor", look, Appearances.Pick(look, null, seed), seed) { Active = true };
            body.Place(start, 0);
            var m = new Mourner { Body = body, Keeper = keeper, Funeral = funeral, Grave = g, Stay = keeper ? 6f + (float)graveRng.NextDouble() * 6f : funeral ? 40f : 30f + (float)graveRng.NextDouble() * 50f };
            if (keeper) m.Route.Add(start + Vector2.right * 2f);
            else RouteTo(m, gate, g + (funeral ? MapMath.FromAngle(n * 1.3f) * 16f : Vector2.zero));
            mourners.Add(m);
        }

        void Funeral()
        {
            // a grave near the chapel; the people come in from Dearing Street together, under the arch
            var near = Cemetery.Graves.OrderBy(g => (g - Cemetery.ChapelDoor).sqrMagnitude).Skip(graveRng.Next(6)).First();
            for (int n = 0; n < 5; n++) Arrive(false, true, near, n, Cemetery.EastGate);
        }

        void Leave(Mourner m, bool running)
        {
            m.Leaving = true;
            var p = m.Body.Pos;
            var gate = GateFor(p);
            float lane = Lane;
            m.Route.Clear();
            m.Step = 0;
            m.Route.Add(new Vector2(lane, p.y));
            if (gate == Cemetery.EastGate) { m.Route.Add(new Vector2(lane, Cemetery.Centre.y)); m.Route.Add(new Vector2(Cemetery.Grounds.xMax - 12f, Cemetery.Centre.y)); }
            else m.Route.Add(new Vector2(lane, Mathf.Clamp(gate.y, Cemetery.Grounds.yMin + 14f, Cemetery.Grounds.yMax - 14f)));
            m.Route.Add(gate);
            var outside = OutsideGate(gate);
            m.Route.Add(outside + (outside - gate).normalized * 220f);
            m.Body.Running = running;
        }

        /// <summary>One step along: true when they have gone (out of the gate and out of sight).</summary>
        bool Walk(Mourner m, float dt)
        {
            var p = m.Body;
            if (m.Step < m.Route.Count)
            {
                Vector2 to = m.Route[m.Step], d = to - p.Pos;
                if (d.magnitude < 8f) m.Step++;
                else
                {
                    p.Move = d.normalized;
                    p.AimPoint = to;
                    if (!m.Leaving) p.Running = false;
                }
                // somebody standing in the way on the turf: through the next gap
                m.T += dt;
                if (p.Speed < 5f && m.T > 6f) { m.Step++; m.T = 0; }
                else if (p.Speed >= 5f) m.T = 0;
            }
            else if (m.Leaving) return !View.View.Contains(p.Pos) || p.Pos.x > Cemetery.Grounds.xMax + 200f;
            else
            {
                // at the grave: stand facing the stone, a while
                p.Move = Vector2.zero;
                p.Glance(m.Grave + Vector2.down * 18f, 2f);
                if (m.Keeper && p.Gesture == "") p.Act("work", 3f);
                if ((m.Stay -= dt) <= 0)
                {
                    if (m.Keeper)
                    {
                        var next = Cemetery.Graves[graveRng.Next(Cemetery.Graves.Length)];
                        m.Grave = next;
                        m.Stay = 6f + (float)graveRng.NextDouble() * 8f;
                        RouteTo(m, p.Pos, next);
                        if (!Daytime(Clock.Hour) && Clock.Hour >= 20.5f) Leave(m, false);
                    }
                    else Leave(m, false);
                }
            }
            p.Tick(dt);
            return false;
        }

        void DrawCemetery()
        {
            foreach (var m in mourners) m.Body.Draw(city, View, light);
        }

        // ------------------------------------------------------------------ the stones

        void Graveside(Vector2 me)
        {
            if (Cemetery.Graves.Length == 0 || !Map.Grow(Cemetery.Grounds, 10f).Contains(me)) return;
            int best = -1;
            float bestD = 28f;
            for (int i = 0; i < Cemetery.Graves.Length; i++)
            {
                float d = (Cemetery.Graves[i] - me).magnitude;
                if (d < bestD) { best = i; bestD = d; }
            }
            if (best >= 0) Add(TargetKind.Crime, new CrimeAct { Kind = "epitaph", Index = best }, Cemetery.Graves[best] + Vector2.down * 14f, bestD, 28f, .3f, "Read the stone");
            foreach (var m in mourners)
                if ((m.Body.Pos - me).magnitude < 60f) { Add(TargetKind.Crime, new CrimeAct { Kind = "mourner", Index = mourners.IndexOf(m) }, m.Body.Pos, (m.Body.Pos - me).magnitude, 40f, 0, m.Keeper ? "Talk to the groundskeeper" : "Speak to them"); break; }
        }

        bool Graves(CrimeAct a)
        {
            if (a.Kind == "epitaph") { hud.Notice(Epitaph(a.Index)); return true; }
            if (a.Index < 0 || a.Index >= mourners.Count) return false;
            var m = mourners[a.Index];
            m.Body.Glance(Player.Pos, 2.5f);
            string[] lines = m.Keeper
                ? new[] { "Mind the edges, they've just been seeded.", "Gates shut at dark, officially. Nobody's ever stolen a grave yet.", "Forty years I've raked these walks. They're the quietest neighbours in the city." }
                : m.Funeral ? new[] { "Please. Not now.", "He was a good man. Whatever they say.", "Are you from the union? He'd have liked that." }
                : new[] { "Every Sunday, and some days between.", "She'd have been sixty this week.", "It's peaceful. You can't hear the trains in here." };
            hud.Say(m.Body, lines[(a.Index + Rackets.Night + (int)Clock.Minute / 30) % lines.Length]);
            return true;
        }

        static readonly string[] Given = { "Johanna", "Patrick", "Wladyslaw", "Margaret", "Giuseppe", "Anna", "Thomas", "Bridget", "Karl", "Helena", "Michael", "Rosa", "Stanislaw", "Ellen", "Josef", "Catherine", "Anton", "Mary", "Nils", "Theodora", "Frank", "Agnes", "Vaclav", "Honora" };
        static readonly string[] Family = { "Krupa", "Fahey", "Nowak", "Brennan", "Russo", "Lindqvist", "Hruska", "Doyle", "Schultz", "Kowalczyk", "Moran", "Petrakis", "Novak", "Quinn", "Wisniewski", "Daley", "Brandt", "Sobczak", "Kelly", "Esposito", "Dvorak", "Ahern" };
        static readonly string[] Epitaphs =
        {
            "At rest.", "Thy will be done.", "Gone but not forgotten.", "Asleep in Jesus.", "Beloved wife and mother.", "Our darling.", "Lost on the lake, November 1913.",
            "He worked the yards forty years.", "Requiescat in pace.", "Until the day break.", "Loving husband and father.", "Erected by his comrades of Local 21.",
            "The influenza took her in a week.", "Fell at the Argonne.", "Born in Galway.", "Geboren in Hamburg.", "Spoczywaj w pokoju.", "She kept the light in the window."
        };

        /// <summary>What a stone says: always the same for the same stone.</summary>
        static string Epitaph(int i)
        {
            uint h = (uint)(i * 2654435761u + 1932u);
            string name = $"{Given[h % (uint)Given.Length]} {Family[(h >> 8) % (uint)Family.Length]}".ToUpperInvariant();
            int born = 1838 + (int)((h >> 3) % 80u), died = Mathf.Min(1932, born + 1 + (int)((h >> 11) % 78u));
            string words = Epitaphs[(h >> 16) % (uint)Epitaphs.Length];
            return $"{name}\n{born} - {died}\n\"{words}\"";
        }
    }
}
