using System.Linq;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U010.5: Danny at a telephone: a booth in the street, one on a wall, or one on a desk. A nickel for the public ones; with
    /// no nickel the operator will still put him through to Doyle's, who pays for the call. Who he can ring is whoever he
    /// has met and who has a telephone, and those who work with him; what he can ring about is his open work.
    /// </summary>
    public partial class Game
    {
        const int Nickel = 5;

        /// <summary>One telephone: what E is on (the thing itself, so it stays the same from frame to frame).</summary>
        static string PhoneWords(string kind) => kind == Phones.Desk ? "Use the telephone" : "Use the telephone (5 cents)";

        void PhoneTargets(Vector2 me)
        {
            for (int i = 0; i < Phones.Booths.Count; i++)
            {
                var (pos, side) = Phones.Booths[i];
                if ((pos - me).sqrMagnitude > 170f * 170f) continue;
                Vector2 at = pos + side * 16f;
                Add(TargetKind.Phone, BoothOf(i), at, (at - me).magnitude, 30f, 0, PhoneWords(Phones.Booth));
            }
        }

        string[] boothNames;
        string BoothOf(int i) => (boothNames ??= Enumerable.Range(0, Phones.Booths.Count).Select(n => "booth/" + n).ToArray())[i];

        void RoomPhones(Room room, Vector2 me)
        {
            foreach (var f in room.Data.furniture)
            {
                if (f.kind != Phones.Wall && f.kind != Phones.Desk) continue;
                float d = (f.pos - me).magnitude;
                if (d > 170f || Walled(room, me, f.pos)) continue;
                Add(TargetKind.Phone, f, f.pos, d, 34f, .1f, PhoneWords(f.kind));
            }
        }

        /// <summary>U014: the telephone he is speaking on; the receiver goes back when the talk is over.</summary>
        Vector2? ringing;
        void HangUp()
        {
            if (ringing is not { } at || Talk.Going) return;
            ringing = null;
            sounds.PlayAt("phone/hang", at, -8f, 1f, 420f);
        }

        bool UsePhone(object what)
        {
            Vector2 at = what is FurnitureData f ? f.pos : Phones.Booths[int.Parse(((string)what).Substring(6))].pos;
            bool pays = !(what is FurnitureData { kind: Phones.Desk });
            Player.Danny.AimPoint = at;
            Player.Holster();
            sounds.PlayAt("phone/lift", at, -8f, 1f, 420f);
            ringing = at;
            if (pays && Rackets.Money < Nickel) { Talk.With("phone", Rooms.Current, "collect"); return true; }
            if (pays) { Rackets.Money -= Nickel; sounds.PlayAt("phone/coin", at, -8f, 1f, 420f); }
            Talk.With("phone", Rooms.Current);
            return true;
        }

        /// <summary>Who he can ring and what about, when a talk opens.</summary>
        void Rings(TalkContext x)
        {
            x.Callees.Clear();
            x.Matters.Clear();
            foreach (string id in Conversations.OnThePhone)
            {
                if (!Talk.Met.Contains(id)) continue;
                var place = Rooms.Places.Find(p => p.Plan.people.Any(o => o.id == id) || p.Plan.spots.Any(s => s.id == id));
                if (place == null) continue;
                bool there = Conversations.InRoom(id, Clock.Minute, out string words) && !Rooms.Away.Contains(id);
                x.Callees.Add(new Callee { Id = id, Name = NameOf(id, place), Place = place.Plan.name, There = there, Away = words });
            }
            foreach (var a in Rackets.Mercer.People.Where(a => a.With))
                x.Callees.Add(new Callee { Id = a.Id, Name = a.Name, Place = "the place he boards", There = true, With = true });
            foreach (var c in Cases().Where(c => c.Open && c.Giver != "" && c.State != CaseEntry.States.Hunch).Take(8))
                x.Matters.Add(new Matter { Id = c.Id, Title = c.Title, Giver = c.Giver, Objective = c.Objective, Hint = c.Unknown.FirstOrDefault() ?? "", Where = c.WhereName, HasPlace = c.Where != null });
        }

        static string NameOf(string id, Rooms.Place place) => place.Plan.people.FirstOrDefault(o => o.id == id)?.name is { Length: > 0 } n ? n : char.ToUpperInvariant(id[0]) + id.Substring(1);

        void PhoneDoes(Page page)
        {
            if (page.Effects.TryGetValue("phone_follow", out var matter))
            {
                var c = Cases().FirstOrDefault(o => o.Id == matter);
                if (c?.Where is { } at) Guide.Choose(c.Id, c.WhereName, at);
            }
            if (page.Effects.TryGetValue("phone_meet", out var who) && WhereIs(who) is { } where)
            {
                var p = Rooms.Places.Find(q => q.Plan.people.Any(o => o.id == who) || q.Plan.spots.Any(s => s.id == who));
                Guide.Choose(p?.Plan.id ?? who, p?.Plan.name ?? "the place you were told", p != null && DoorOf(p.Plan.id) is { } door ? Below.Up(door) : where);
            }
            if (page.Effects.TryGetValue("phone_with", out var hand)) handed = hand;
        }

        /// <summary>An associate who said "go ahead": the talk he would have had face to face opens when this page is answered.</summary>
        string handed;

        void TickPhones()
        {
            HangUp();
            if (handed == null || Talk.Going) return;
            string id = handed;
            handed = null;
            Talk.With(id, null);
        }
    }
}
