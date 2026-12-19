using System.Collections.Generic;
using System.Linq;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U011: the new places in the running game: their doors by the clock, their people by the clock and by what has happened,
    /// how Danny comes to know of them, what a talk in them does to him, and the casebook's sheets of the city's stories.
    /// </summary>
    public partial class Game
    {
        float affairsDue;
        readonly Dictionary<string, Vector2> venueDoors = new();

        void WireAffairs()
        {
            Conversations.OutNow = (who, minute) => Rackets != null && Venues.Out(who, minute, Rackets);
            MapPlaces.Knows = p => p.Found is not ("sign" or "word") || Rackets == null || Rackets.Affairs.Known.Contains(p.Id);
            Talk.Did += (who, page) => { if (page.Effects.TryGetValue("affair", out var what)) AffairDoes(what); };
            foreach (var v in Venues.All)
            {
                if (Rooms.PlaceOf(v.Id) is not { } p) continue;
                venueDoors[v.Id] = Room.Outside(p.Plan, p.Plan.doors[0], 20f);
                p.Says = v.Shut != "" ? v.Shut : "Shut.";
            }
        }

        /// <summary>The doors by the clock, and what Danny comes past.</summary>
        void TickAffairs(float dt)
        {
            if ((affairsDue -= dt) > 0) return;
            affairsDue = .5f;
            var a = Rackets.Affairs;
            string inside = Rooms.Current?.Data.id;
            foreach (var v in Venues.All)
            {
                if (Rooms.PlaceOf(v.Id) is not { } p) continue;
                Rooms.Lock(p, inside != v.Id && (!v.Open(Clock.Hour) || v.Id == "safeflat" && !a.Known.Contains("safeflat")));
                if (inside == v.Id)
                {
                    if (!a.Visited.Contains(v.Id)) { a.Visited.Add(v.Id); if (a.Know(v.Id)) hud.Notice($"{v.Name}. It's on your map now."); }
                }
                else if (inside == null && v.Found == "sign" && !a.Known.Contains(v.Id) && (venueDoors[v.Id] - Player.Pos).sqrMagnitude < 170f * 170f && a.Know(v.Id)) hud.Notice($"A sign: {v.Name}. It's on your map now.");
            }
        }

        /// <summary>What a page asked of the game itself (Affairs.Do hands back what it can't do on the ledgers).</summary>
        void AffairDoes(string what)
        {
            objectiveDue = 0;
            foreach (var part in what.Split(';'))
            {
                string p = part.Trim();
                int space = p.IndexOf(' ');
                string verb = space < 0 ? p : p.Substring(0, space), rest = space < 0 ? "" : p.Substring(space + 1);
                switch (verb)
                {
                    case "told": if (Venues.Of(rest) is { } v) hud.Notice($"{v.Name}: it's on your map now."); break;
                    case "pass": PassHours(float.Parse(rest, System.Globalization.CultureInfo.InvariantCulture)); break;
                    case "heal": Player.Danny.Condition.Treat(); sounds.Play("places/cup", -10f); hud.Notice("Stitched up. It's better work than the man."); break;
                    case "dress": if (Player.Danny.Condition.IsHurt) { Player.Danny.Condition.TreatWorst(); hud.Notice("The worst of it is seen to."); } break;
                    case "drink": CourageNight = drinksNight = Rackets.Night; drinksHad = Drinks + 1; Player.Danny.Act("drink", 2.5f); sounds.Play("gaming/glass", -8f); break;
                    case "checks":
                        if (rest == "road") { foreach (var o in Rackets.Intel.Tonight) if (o.Kind is "checkpoint" or "roadblock") o.Known = true; hud.Notice("You know where they're stopping cars tonight. It's in the casebook."); }
                        else hud.Notice("Whoever they're looking for, it isn't a man in this.");
                        break;
                }
            }
        }

        /// <summary>The stories Danny has come into, as the casebook has them.</summary>
        void AffairSheets(List<CaseEntry> into)
        {
            var a = Rackets.Affairs;
            foreach (var sheet in Affairs.Script.Sheets.Values)
            {
                if (a.Step(sheet.Id) == 0) continue;
                var s = a.Of(sheet.Id);
                var c = new CaseEntry { Id = "affair_" + sheet.Id, Title = sheet.Title, Giver = sheet.Giver, Kind = CaseEntry.Kinds.Lead, State = s.Done ? CaseEntry.States.Done : CaseEntry.States.Active };
                var so = sheet.Steps.Where(t => t.At <= (s.Done ? int.MaxValue : s.Step)).ToList();
                // ended by itself or by a short cut: only what he had got to know
                foreach (var t in so) if (!s.Done || s.Way != "alone") c.Known.Add(t.Known);
                if (s.Done) c.Known.Add($"Night {s.Night}: {s.Outcome}");
                else if (so.Count > 0)
                {
                    c.Objective = so[^1].Objective;
                    if (Venues.Of(so[^1].Place) is { } v) { c.Places.Add(v.Name); CaseMark(c, DoorOf(v.Id), v.Name); }
                }
                into.Add(c);
            }
        }

        /// <summary>The casebook's page of places: what each he has been in is.</summary>
        IEnumerable<string> PlaceLines()
        {
            var a = Rackets.Affairs;
            yield return $"PLACES   ({a.Visited.Count} of the city's corners looked into, {Venues.All.Count(v => v.Found == "map" || a.Known.Contains(v.Id))} known of)";
            foreach (string id in a.Visited.AsEnumerable().Reverse().Take(8)) if (Venues.Of(id) is { } v) yield return $"  {v.Name}: {v.About}";
        }

        // ------------------------------------------------------------------ the developer tools

        IEnumerable<DevJob> DevAffairs()
        {
            foreach (var sheet in Affairs.Script.Sheets.Values)
            {
                string id = sheet.Id;
                var a = Rackets.Affairs;
                var s = a.Of(id);
                var d = new DevJob
                {
                    Id = "affair_" + id, Title = sheet.Title, State = s.Done ? $"done ({s.Way}): {s.Outcome}" : s.Step == 0 ? "not begun" : $"step {s.Step} since night {s.Night}{(s.Way != "" ? ", " + s.Way : "")}",
                    Needs = s.Done ? "Nothing more." : sheet.Steps.LastOrDefault(t => t.At <= s.Step)?.Objective ?? $"{sheet.Giver} starts it."
                };
                if (!s.Done)
                    foreach (var t in sheet.Steps.Where(t => t.At != s.Step)) d.Can("Step " + t.At, () => { Affairs.Do($"{id}={t.At}", Rackets); return Moved($"\"{sheet.Title}\" stands at step {t.At}."); });
                if (!s.Done && sheet.Steps.LastOrDefault(t => t.At <= Mathf.Max(1, s.Step))?.Place is { Length: > 0 } at) d.Can("Go there", () => DevGo(default, at, Venues.Of(at)?.Name ?? at));
                if (s.Step > 0) d.Can("Reset", () => { a.Stories.Remove(id); return Moved($"\"{sheet.Title}\" has not begun. What people remember of it, and what it paid, stays."); }, true);
                yield return d;
            }
        }

        internal CaseEntry DevSheet(string id) => Cases().Find(c => c.Id == id);
        internal string DevKnowPlaces() { int n = Venues.All.Count(v => Rackets.Affairs.Know(v.Id)); return $"{n} more places on the map."; }
        internal string DevForgetPlaces() { Rackets.Affairs.Known.Clear(); Rackets.Affairs.Visited.Clear(); return "Danny knows only the places on every map."; }
    }
}
