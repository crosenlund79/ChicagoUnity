using System.Linq;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>U015: the developer tools for the city's own life: encounters, debts, changing houses and work, all on the real systems.</summary>
    public partial class Game
    {
        internal string DevEncounters() => enc == null ? $"nothing under way; last on night {(Rackets.Seen.Last < 0 ? "-" : Rackets.Seen.Last.ToString())}" : $"{enc.Scene.Title}, {Metres((enc.At - Player.Pos).magnitude)} off{(enc.Seen ? ", seen" : "")}{(enc.Ended ? ", over" : "")}";
        internal string DevEncounter(string id) => Rackets.Seen.Get(id) is { } s ? $"seen {s.Times}, night {s.Night}: {s.Outcome}" : "never seen";
        internal string DevNoEncounter() { EndEncounter(); encounterDue = 60f; return "Nothing is going on."; }
        internal string DevForgetEncounters() { EndEncounter(); Rackets.Seen.Past.Clear(); Rackets.Seen.Last = -99; Rackets.Seen.Secrets.Clear(); return "Danny has seen nothing and knows nothing."; }

        internal string DevStage(string id)
        {
            if (id == "concrete" && !lotSites.Exists(s => StageOf(s) == Properties.Building)) DevLotTo(lotSites[0].Plot.Id, Properties.Building);
            if (id == "finger")
            {
                Rackets.Debts.Book.Where(d => d.Lender == "scalise" && d.AtDoor && !d.Open).ToList().ForEach(d => { d.Owed = d.Lent; d.Mood = "desperate"; });
                if (Clock.Hour is >= 4f and < 18f) DevTime(21);
            }
            if (!StageIt(id, true)) return "!No fitting place for it within reach of here. Try another quarter.";
            var e = enc;
            if (e.Room != null) return DevGo(default, "scalise", "Scalise Dental Supply") is { } went && went[0] == '!' ? went : "It's in the back room, through the partition.";
            for (int k = 0; k < 32; k++)
            {
                Vector2 q = e.At + MapMath.FromAngle(k * Mathf.PI / 8f) * (k < 16 ? 200f : 130f);
                if (!city.IsOpenGround(q, 18f) || !Sees(q, e.At + (q - e.At).normalized * 26f) && k < 16) continue;
                if (DevGo(q, null, e.Scene.Title)[0] != '!') return $"{e.Scene.Title}, {e.Place}. Danny is a few steps off.";
            }
            return "!Nowhere to stand near it.";
        }

        // ------------------------------------------------------------------ houses

        internal string DevLot(string id) { var l = Rackets.Lots.Get(id); int n = Properties.Lasts(Properties.Of(id), l.Stage); return l.Stage + (n > 0 ? $", {Rackets.Night - l.Since} of {n} nights" : "") + (Rackets.Lots.Due(l, Rackets.Night) ? ", due" : ""); }

        internal string DevLotTo(string id, string stage)
        {
            var l = Rackets.Lots.Get(id);
            var s = SiteOf(id);
            if (s == null) return "!There is no such house.";
            if (Rooms.Current != null && Rooms.Current.Data.building == s.Index) return "!Not while Danny is inside it.";
            string to = stage ?? (l.Stage == Properties.New ? Properties.Standing : Properties.After(l.Stage));
            Rackets.Lots.Set(l, to, Rackets.Night);
            SetLot(s);
            if (Rooms.Current == null && data.buildings[s.Index].rect.Contains(Player.Pos) && (s.View == null || !s.View.Open)) DevToLot(id);
            return $"{Properties.Words(s.Plot, to)}";
        }

        /// <summary>The men on a site as they would be put there, and which of them stand in something: for the checks.</summary>
        internal string DevCrewBadly(string id)
        {
            var s = SiteOf(id);
            if (s?.View is not { Open: true } v) return "no site";
            Muster(s);
            crewAt = s;
            Physics2D.SyncTransforms();
            string bad = string.Join(" ", crew.Take(crewHere).Append(foreman).Where(p => Physics2D.OverlapPoint(Map.ToUnity(p.Pos), PhysicsLayers.WorldMask) != null).Select(p => p.Pos.ToString()));
            return bad;
        }

        /// <summary>What stands there to be seen (not what the ledger says): for the checks.</summary>
        internal string DevLotShown(string id) => SiteOf(id) is { } s ? s.View?.Stage ?? Properties.Standing : "no such house";
        internal string DevLots() { foreach (var s in lotSites) DevLotTo(s.Plot.Id, null); return "Every one of them moved on."; }
        internal string DevLotsDue() { int n = lotSites.Count(MoveOn); return $"{n} moved on; the others aren't due."; }

        internal string DevToLot(string id)
        {
            var s = SiteOf(id);
            if (s == null) return "!There is no such house.";
            var d = data.buildings[s.Index];
            Vector2 at = s.View != null ? s.View.Outside : StreetDoorOf(id) ?? d.rect.center;
            return DevGo(at + d.front * 14f, null, $"{s.Plot.Street}, {s.Plot.Becomes}");
        }

        // ------------------------------------------------------------------ work

        internal string DevWork() => Rackets.Living.Jobs.Count == 0 ? $"none; {Rackets.Living.Tonight} done tonight" : string.Join(" / ", Rackets.Living.Jobs.Select(Livelihood.Line));
        internal string DevOffer(string who) { string no = Rackets.Living.Refusal(who, Rackets); var j = Rackets.Living.Offer(who, Rackets); return j != null ? $"has {Livelihood.Title(j.Kind).ToLowerInvariant()}, {Rackets.Dollars(j.Pay)}" : no != "" ? $"nothing ({no})" : "nothing tonight"; }

        internal string DevTake(string who, string kind)
        {
            if (Rackets.Living.Jobs.Count >= Livelihood.InHand) return "!His hands are full: finish or lose something first.";
            var j = Rackets.Living.Offer(who, Rackets, true, kind);
            if (j == null) return "!Nobody owes them anything that could be collected.";
            Rackets.Living.Take(j, Rackets, NowAbs);
            LivingDid("took:" + j.Id);
            return Livelihood.Line(j);
        }

        internal string DevWorkStep()
        {
            var j = Rackets.Living.Jobs.FirstOrDefault();
            if (j == null) return "!There is no work in hand.";
            EndTrouble();
            if (j.Step == "fetch") { j.Step = "go"; objectiveDue = 0; return "He has the parcel."; }
            if (j.Step == "go" && j.Kind is Livelihood.Protection or Livelihood.Collect or Livelihood.Guard or Livelihood.Watch or Livelihood.Dock && j.Step == "go")
            {
                if (j.Kind is Livelihood.Protection or Livelihood.Collect) j.Carried = j.Expected;
                j.Stops.Clear();
                j.Step = "back";
                objectiveDue = 0;
                return Livelihood.Line(j);
            }
            if (j.Kind == Livelihood.Collect) j.Pay = Mathf.RoundToInt(j.Carried * Debts.Of(j.From).Cut);
            objectiveDue = 0;
            return $"Done and paid: {Rackets.Dollars(Rackets.Living.Finish(j, Rackets))}.";
        }

        internal string DevWorkLose()
        {
            var j = Rackets.Living.Jobs.FirstOrDefault();
            if (j == null) return "!There is no work in hand.";
            EndTrouble();
            Rackets.Living.Fail(j, Rackets, "lost by the tools");
            objectiveDue = 0;
            return "Lost.";
        }

        internal string DevWorkRest() { var l = Rackets.Living; l.Wear.Clear(); l.Last.Clear(); l.Owing.Clear(); l.Tonight = 0; return "Everybody may have something again, at the full price."; }

        // ------------------------------------------------------------------ debts

        internal string DevDebt(string id) { var d = Rackets.Debts.Get(id); return $"{(d.Open ? $"{Rackets.Dollars(d.Owed)}, {Rackets.Dollars(d.Each)} due night {d.Due}, {d.Missed} missed, " : "")}{Debts.MoodWords(d)}{(d.Disputes ? ", says it was paid" : "")}{(d.Known ? "" : "; not known to Danny")}"; }
        internal string DevDebtNight() { Rackets.Debts.EndNight(Rackets); return DevDebtNews(); }
        internal string DevDebtNews() => Rackets.Debts.Events.Count == 0 ? "Nothing yet." : string.Join(" ", Rackets.Debts.Events.Skip(Mathf.Max(0, Rackets.Debts.Events.Count - 3)).Select(e => e.Text));

        internal string DevToDebt(string id)
        {
            var d = Rackets.Debts.Get(id);
            d.Known = true;
            if (!d.AtDoor) return DevToPerson(d.Who);
            return PlaceAt(d.Place) is { } at ? DevGo(at, null, d.Name + "'s door") : "!There is no such door.";
        }

        internal string DevDebtSet(string id, string what)
        {
            var d = Rackets.Debts.Get(id);
            d.Known = true;
            if (what != "paid" && !d.Open) { d.Owed = d.Lent; d.Closed = -99; d.Mood = "steady"; }
            switch (what)
            {
                case "due": d.Due = Rackets.Night; d.Asked = -99; break;
                case "behind": d.Missed = 2; d.Due = Rackets.Night; d.Asked = -99; d.Mood = "desperate"; break;
                case "dispute": d.Disputes = true; d.Right = true; break;
                case "paid": d.Owed = 0; d.Missed = 0; d.Mood = "paid"; d.Closed = Rackets.Night; break;
            }
            return Rackets.Debts.Line(d);
        }
    }
}

namespace Chicago
{
    /// <summary>U015: what the checks look at and press.</summary>
    public partial class Game
    {
        internal DistrictData CityMapData => data;
        internal Vector2? LotGate(string id) => SiteOf(id)?.View is { Open: true } v ? v.Gate : null;
        internal string WorkLine => WorkInHand().line;
        internal Vector2? WorkAt => WorkInHand().at;
        internal bool CityOpen(Vector2 at) => city.IsOpenGround(at, 18f);
        internal bool InTrouble => trouble != null;
        internal void DevNoTrouble() => EndTrouble();
        internal void DevDriven(Car c) => lastDriven = c;
        internal bool DevDo(Target t) => Do(t);
        internal void DevSpeakUp() => SpeakUp();
        internal Vector2? OpenNear(Vector2 at, float off)
        {
            for (int k = 0; k < 24; k++) { Vector2 q = at + MapMath.FromAngle(k * Mathf.PI / 12f) * off; if (city.IsOpenGround(q, 16f) && Sees(q, at)) return q; }
            return null;
        }
    }
}
