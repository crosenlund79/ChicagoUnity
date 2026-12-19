using System.Collections.Generic;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>A conversation as it is played: pages on the panel, recordings, answers, and what they do to Danny.</summary>
    public class Talk
    {
        readonly Hud hud;
        readonly Sounds sounds;
        readonly Soundscape scape;
        readonly Player player;
        readonly GameClock clock;
        readonly TalkContext context = new();
        Conversations words;
        Rackets rackets;
        Room room;
        string who, stands;   // U011: stands, as the room has them ("corrigan@morgue"); who, the person
        int pending = -1;
        Page page;

        /// <summary>Who has introduced themselves already.</summary>
        public readonly HashSet<string> Met = new();
        /// <summary>Danny lies down: until when, and the words for it.</summary>
        public System.Action<string, string> Sleeps;
        /// <summary>U003: a page with something for the game to do (its Effects), shown to Danny; and each answer he gives.</summary>
        public event System.Action<string, Page> Did;
        public event System.Action<string, string> Chose;
        /// <summary>U003: fills in what the moment holds (the job, Danny's wounds) before a talk opens.</summary>
        public System.Action<TalkContext> Context;
        public bool Going => page != null;
        public Page Page => page;
        /// <summary>Who Danny is talking to, or null.</summary>
        public string Who => page != null ? who : null;
        bool known;

        public Talk(Hud hud, Sounds sounds, Soundscape scape, Player player, GameClock clock)
        {
            this.hud = hud;
            this.sounds = sounds;
            this.scape = scape;
            this.player = player;
            this.clock = clock;
            hud.Answered += n => pending = n;
        }

        public void Begin(Rackets r, IEnumerable<string> met)
        {
            End();
            rackets = r;
            words = new Conversations(r);
            Met.Clear();
            if (met != null) foreach (var m in met) Met.Add(m);
        }

        public void With(string id, Room where) => With(id, where, null);

        /// <summary>U003: a talk that opens at a given step (after a fight, the game says how it went).</summary>
        public void With(string id, Room where, string step)
        {
            stands = id;
            who = id = Conversations.Self(id);
            room = where;
            pending = -1;
            context.Clock = clock;
            context.GunOut = player.GunOut;
            context.FirstMeeting = Conversations.HasGreeting(id) && !Met.Contains(id);
            context.New = !(known = Met.Contains(id));
            context.Spare = (player.Pistol ?? player.Danny.Gun).Spare;
            context.SetOver = clock.Hour is >= 4f and < 18f;
            context.Interrupted = id == "bird" && scape.SongPlaying && !context.SetOver && !context.GunOut;
            context.DannyWorst = player.Danny.Condition.Worst;
            Context?.Invoke(context);
            if (context.Interrupted)
            {
                scape.StopSong();
                rackets.Memory.Remember("bird", "interrupted", rackets.Night);
            }
            if (!context.GunOut && !id.StartsWith("read/")) Met.Add(id);
            room?.Face(stands, player.Danny.Pos);
            Show(Ordinary(id) ? Say("hello") : step != null ? words.Choose(id, step, context) : words.Open(id, context));
        }

        /// <summary>U011: what the quarter says, and what the whole city is saying this evening.</summary>
        string[] Around(string[] talk)
        {
            var all = new List<string>(talk ?? new string[0]);
            foreach (var s in rackets.Affairs.Tonight(rackets.Night)) if (s.Said != "") { all.Add(s.Said); all.Add(s.Said); }
            return all.ToArray();
        }

        static bool Ordinary(string id) => id.StartsWith("occ/") || id.StartsWith("read/");

        /// <summary>In an ordinary building: what lies about to be read, or a word with whoever is there.</summary>
        Page Say(string step)
        {
            var r = room.Record;
            if (step == "bye") return null;
            if (who.StartsWith("read/")) return Conversations.Reading(r.read_name, r.read);
            var p = r.occupants[int.Parse(who.Substring(who.LastIndexOf('/') + 1))];
            bool away = step == "holster";
            if (away) { context.GunOut = false; step = "hello"; }
            var page = Conversations.Occupant(p.name, p.role, p.hello, r.place, r.ByDay(clock.Minute) ? r.day : r.hours, Around(r.District.local_talk), r.seed, rackets.Night, known, step, context.GunOut);
            page.Holster = away;
            return page;
        }

        /// <summary>Takes the player's answer, from the number keys or the mouse.</summary>
        public void Tick(GameInput input)
        {
            if (page == null) return;
            SayNext();
            int n = input.Slot > 0 ? input.Slot - 1 : pending;
            if (input.Interact && page.Choices.Count == 1) n = 0;
            pending = -1;
            input.Used();
            if (n < 0 || n >= page.Choices.Count) return;
            int money = rackets.Money + rackets.Held, bottles = rackets.Bottles;
            string answer = page.Choices[n].Id;
            if (answer == "holster") Met.Add(who);
            string talking = who;
            context.GunOut = player.GunOut;
            context.DannyWorst = player.Danny.Condition.Worst;
            Context?.Invoke(context);
            var next = Ordinary(who) ? Say(answer) : words.Choose(who, answer, context);
            context.FirstMeeting &= answer == "holster";
            if (rackets.Money + rackets.Held != money) sounds.Play("places/register", -6f);
            if (rackets.Bottles != bottles) sounds.Play("places/bottles", -4f);
            Show(next);
            Chose?.Invoke(talking, answer);
        }

        void Show(Page next)
        {
            sounds.Hush();
            if (next == null) { End(); return; }
            if (next.Holster) player.Holster();
            if (next.Rounds > 0)
            {
                (player.Pistol ?? player.Danny.Gun).AddSpare(next.Rounds);
                context.Spare = (player.Pistol ?? player.Danny.Gun).Spare;
                next.Rounds = 0;
            }
            if (next.Sleep != null) { End(); Sleeps?.Invoke(next.Sleep, next.Text); return; }
            page = next;
            hud.Talk(next);
            queue.Clear();
            if (next.Voice != null) sounds.Say(next.Voice);
            else Voices(next);
            if (next.Effects.Count > 0) Did?.Invoke(who, next);
        }

        /// <summary>
        /// U003: the recordings made for a page (voice/job/&lt;speaker&gt;_&lt;slug&gt;): the whole of it, or else every line of the
        /// job's script it is made of, one after another (Rourke's verdict is several lines run together).
        /// </summary>
        void Voices(Page p)
        {
            if (Ordinary(who)) return;
            string whole = VoiceOf(who, p.Text);
            if (whole != null) { saidUntil = Time.time + sounds.Say(whole) + .25f; return; }
            if (p.Tone == null) return;
            var parts = new List<(int at, string clip)>();
            foreach (var l in JobLines.Lines.Values)
            {
                int at = p.Text.IndexOf(l.text, System.StringComparison.Ordinal);
                if (at < 0 || l.text.Length < 8) continue;
                string v = VoiceOf(who, l.text);
                if (v != null) parts.Add((at, v));
            }
            parts.Sort((a, b) => a.at.CompareTo(b.at));
            foreach (var x in parts) queue.Add(x.clip);
            saidUntil = 0;
        }

        readonly List<string> queue = new();
        float saidUntil;

        /// <summary>The next of the queued lines, when the last has been said.</summary>
        void SayNext()
        {
            if (queue.Count == 0 || Time.time < saidUntil) return;
            saidUntil = Time.time + sounds.Say(queue[0]) + .25f;
            queue.RemoveAt(0);
        }

        /// <summary>U003: a recording made for a line of the job or the law, if one exists: voice/job/&lt;speaker&gt;_&lt;slug&gt;.</summary>
        string VoiceOf(string id, string text)
        {
            string speaker = id.StartsWith("beat:") || id.StartsWith("arrest:") ? "cop" : page?.Speaker == "Lefty Moran" || id == "lefty" ? "lefty" : id;
            string name = $"voice/job/{speaker}_{Slug(text)}";
            return sounds.Clip(name) != null ? name : null;
        }

        /// <summary>The original's VoiceCast.slug: lower case, runs of letters and digits joined by _, at most 48 characters.</summary>
        public static string Slug(string text)
        {
            var b = new System.Text.StringBuilder();
            bool gap = false;
            foreach (char ch in text.ToLowerInvariant())
            {
                if (ch is >= 'a' and <= 'z' or >= '0' and <= '9') { if (gap && b.Length > 0) b.Append('_'); b.Append(ch); gap = false; }
                else gap = true;
            }
            string s = b.ToString();
            return s.Length > 48 ? s.Substring(0, 48).TrimEnd('_') : s;
        }

        public void End()
        {
            if (page != null) { room?.Face(stands, null); player.LockFire(); }
            page = null;
            hud.Talk(null);
            sounds.Hush();
        }
    }
}
