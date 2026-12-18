using System.Linq;
using Chicago.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Chicago
{
    /// <summary>
    /// U004: the Copper Owl's back rooms in play (the original's BackRooms) - the card game, Leo's wheel and the three
    /// machines - and Danny's condition screen (C). Owns their state, moves Danny's money for them (once a deal, a round, a
    /// pull), plays their sounds and voices, keeps the regulars in their chairs, and counts what is on the table in the save.
    /// </summary>
    public partial class Game
    {
        public PokerNight Poker { get; } = new();
        RouletteTable wheel;
        Roulette wheelDanny;
        readonly SlotMachine[] machines = SlotRules.Machines.Select(r => new SlotMachine(r)).ToArray();
        readonly GamingRoom gamingRoom = new();
        CardTable cardTable;
        WheelTable wheelTable;
        OneArm oneArm;
        ConditionScreen conditionScreen;
        int sessionStart;
        string sessionGame;
        float railCheck;

        public CardTable CardScreen => cardTable;
        public WheelTable WheelScreen => wheelTable;
        public OneArm SlotScreen => oneArm;
        public RouletteTable Wheel => wheel;
        public SlotMachine[] Machines => machines;
        public bool ConditionOpen => conditionScreen.Open;

        /// <summary>At a table or a machine, or looking himself over: the screens have the keys.</summary>
        public bool AtTable => cardTable.Open || wheelTable.Open || oneArm.Open;
        bool GamingBusy => AtTable || conditionScreen.Open;

        void MakeGaming()
        {
            cardTable = new CardTable(transform) { Money = () => Rackets.Money, Pay = c => Rackets.Money -= c, Receive = c => Rackets.Money += c, Sound = (n, db) => sounds.Play(n, db) };
            cardTable.Remark = (who, line) => Voice(PokerTalk.AudioName(line));
            cardTable.HandOver = () => Save(0);   // every hand's result kept: a save never undoes a loss
            cardTable.Closed = () => EndSession("cards");
            wheelDanny = new Roulette(new RouletteRules());
            wheel = new RouletteTable(wheelDanny.Rules, wheelDanny, System.Environment.TickCount & 0x7fffffff);
            wheelTable = new WheelTable(transform) { Money = () => Rackets.Money, Pay = c => Rackets.Money -= c, Receive = c => Rackets.Money += c, Sound = (n, db) => sounds.Play(n, db) };
            wheelTable.Speak = id => Voice("voice/gaming/" + id);
            wheelTable.Settled = (staked, paid) => { Rackets.Gambling.WheelSpins++; Rackets.Gambling.WheelNet += paid - staked; Rackets.Gambling.BiggestWin = Mathf.Max(Rackets.Gambling.BiggestWin, paid - staked); };
            wheelTable.Closed = () => EndSession("wheel");
            oneArm = new OneArm(transform) { Money = () => Rackets.Money, Pay = c => Rackets.Money -= c, Receive = c => Rackets.Money += c, Sound = (n, db) => sounds.Play(n, db) };
            oneArm.Settled = (stake, paid) => { Rackets.Gambling.SlotPulls++; Rackets.Gambling.SlotNet += paid - stake; Rackets.Gambling.BiggestWin = Mathf.Max(Rackets.Gambling.BiggestWin, paid - stake); };
            oneArm.Closed = () => { Rackets.Gambling.Machines = machines.Select(m => m.Save()).ToList(); EndSession("slots"); };
            conditionScreen = new ConditionScreen(transform);
        }

        /// <summary>A recorded line, if there is one (a missing recording is never an error: the words are on the screen).</summary>
        void Voice(string name)
        {
            if (sounds.Talking || sounds.Clip(name) == null) return;
            sounds.Say(name);
        }

        /// <summary>A night begins or a save is read: the tables as the record has them.</summary>
        void BeginGaming(SaveGame from)
        {
            CloseTables();
            ResetCity();
            ApplyGrudge();
            Rackets.Gambling ??= new Gambling();
            Poker.Record = Rackets.Gambling.Poker ??= new PokerRecord();
            Poker.BeginNight(Rackets.Night);
            cardTable.Talk.NewNight();
            cardTable.Talk.Reseed(Draw.Hash(Rackets.Night, "talk"));
            wheelDanny.History = Rackets.Gambling.WheelHistory ??= new System.Collections.Generic.List<int>();
            wheel.SetPace(Rackets.Gambling.Pace ?? "normal");
            wheel.BeginNight();
            gamingRoom.BeginNight(Rackets.Night);
            for (int i = 0; i < machines.Length; i++)
            {
                machines[i] = new SlotMachine(SlotRules.Machines[i]);
                if (Rackets.Gambling.Machines != null && i < Rackets.Gambling.Machines.Count) machines[i].Restore(Rackets.Gambling.Machines[i]);
            }
        }

        void NewNightGaming()
        {
            CloseTables();
            ResetCity();
            NewNightSpeedster();
            Poker.BeginNight(Rackets.Night);
            cardTable.Talk.NewNight();
            wheel.BeginNight();
            gamingRoom.BeginNight(Rackets.Night);
        }

        /// <summary>Danny gets up from wherever he is sitting (he is knocked down, arrested, the night is over): every chip comes home.</summary>
        void CloseTables()
        {
            if (cardTable == null) return;
            cardTable.Abandon();
            wheelTable.Close();
            oneArm.Close();
            conditionScreen.Hide();
        }

        /// <summary>What a save counts on top of Danny's pocket: his chips at the card table, his chips on the layout, a pull under way.</summary>
        int GamingForSave()
        {
            int held = Poker.StakeForSave() + (wheelTable.Open ? wheelDanny.ForSave() : 0);
            foreach (var m in machines) held += m.ForSave();
            Rackets.Gambling.Machines = machines.Select(m => m.Save()).ToList();
            Rackets.Gambling.Pace = wheel.PaceAsked;
            return held;
        }

        bool UseGaming(SpotData spot)
        {
            if (spot.id == "poker")
            {
                if (Player.GunOut) { hud.Notice("Red looks at the gun, then at you. \"Not at this table.\""); return true; }
                Poker.Closing = BackRoomShut();
                Begin("cards");
                cardTable.Show(Poker);
                return true;
            }
            if (spot.id == "roulette")
            {
                if (Player.GunOut) { hud.Notice("Leo puts a hand flat on the layout. \"Put it away, Mr. Mercer.\""); return true; }
                if (wheel.Phase == RouletteTable.Phases.Closed && !BackRoomShut()) wheel.BeginNight();
                Begin("wheel");
                wheelTable.Show(wheel);
                return true;
            }
            if (spot.id.StartsWith("slot_") && int.TryParse(spot.id.Substring(5), out int i) && i < machines.Length)
            {
                Begin("slots");
                oneArm.Show(machines[i], i);
                return true;
            }
            return false;
        }

        void Begin(string game)
        {
            sessionStart = Rackets.Money;
            sessionGame = game;
            Player.Danny.Gun.Holster();
        }

        /// <summary>He gets up: how he did is noted, and a big night or a bad one gets talked about.</summary>
        void EndSession(string game)
        {
            if (sessionGame != game) return;
            sessionGame = null;
            int net = Rackets.Money - sessionStart;
            if (net == 0) return;
            string where = game == "cards" ? "at the card table" : game == "wheel" ? "at Leo's wheel" : "on the machines";
            hud.Notice(net > 0 ? $"You came away {Rackets.Dollars(net)} up {where}." : $"You left {Rackets.Dollars(-net)} {where}.");
            var g = Rackets.Gambling;
            if (net >= 1500 && g.LastBigNight != Rackets.Night)
            {
                g.LastBigNight = Rackets.Night;
                Rackets.Rumours.Start("cards_won", "augie", Rackets.Night, Rackets.Dollars(net), net);
            }
            else if (net <= -1500 && g.LastBrokeNight != Rackets.Night)
            {
                g.LastBrokeNight = Rackets.Night;
                Rackets.Rumours.Start("cards_lost", "augie", Rackets.Night, Rackets.Dollars(-net), -net);
            }
            Save(0);
        }

        /// <summary>The back rooms keep the Owl's hours: from the evening until four.</summary>
        bool BackRoomShut() => Clock.Hour is >= 4f and < 18f;

        /// <summary>Who sits where: the card players who went home stay home, the late man comes on his night, the regulars keep the room's schedule.</summary>
        bool GamingPresent(string id, float minute)
        {
            switch (id)
            {
                case "irv": case "red": case "pete": return !Poker.Gone.ContainsKey(id);
                case "moe": case "frankie":
                    return Poker.Late.Id == id && !Poker.Gone.ContainsKey(id) && (Poker.LateJoined || GamingRoom.Evening(minute) >= 22.5f * 60);
                case "edna": case "stan": case "bertie": case "dolly": case "mick":
                    return gamingRoom.SpotOf(id, minute) != "";
            }
            return true;
        }

        /// <summary>Every frame while a gaming screen or the condition screen is up: only their keys.</summary>
        bool GamingKeys()
        {
            float dt = Time.unscaledDeltaTime;
            if (conditionScreen.Open)
            {
                conditionScreen.Refresh();
                if (GameInput.Pressed(Act.Status) || GameInput.Pressed(Key.Escape)) { conditionScreen.Hide(); Resume(); }
                return true;
            }
            if (Mode == Modes.Playing && !Talk.Going && !hud.Covered && !fightDial.Going && !AtTable && GameInput.Pressed(Act.Status))
            {
                Mode = Modes.Paused;
                Pause(true);
                conditionScreen.Show(Player.Danny.Condition);
                return true;
            }
            if (!AtTable) return false;
            if (Mode != Modes.Playing || Player.Danny.Down) { CloseTables(); return false; }
            Poker.Closing = BackRoomShut();
            wheel.Closing = BackRoomShut();
            if (cardTable.Open) cardTable.Update(dt);
            if (wheelTable.Open) wheelTable.Update(dt);
            if (oneArm.Open) oneArm.Update(dt);
            return true;
        }

        readonly Draw railTalk = new(1932);

        /// <summary>The ball drops with Danny watching from across the room: winners cheer, losers slump, one says so.</summary>
        void RailReacts(RouletteTable.Event e)
        {
            var room = Rooms.Get("gaming_room");
            foreach (var (id, staked, paid) in e.Others)
                if (room.People.TryGetValue(id, out var p) && p.Active) p.Act(paid > 0 ? "cheer" : "slump", paid > 0 ? 2.5f : 3.5f);
            if (railTalk.Float() > .45f) return;
            var (who, st, pd) = e.Others[railTalk.Range(0, e.Others.Count - 1)];
            if (!room.People.TryGetValue(who, out var body) || !body.Active || !Patrons.Roster.TryGetValue(who, out var r)) return;
            hud.Say(body, railTalk.Pick(pd >= st * 8 ? r.BigWin : pd > 0 ? r.Win : r.Lose));
        }

        /// <summary>The regulars at Leo's rail follow the room's schedule (checked now and then).</summary>
        void TickGaming(float dt)
        {
            // U004: Leo's wheel keeps turning while Danny is in the room and not at it: the rail cheers and groans
            if (!wheelTable.Open && Rooms.Current?.Data.id == "gaming_room" && !BackRoomShut())
            {
                if (wheel.Phase == RouletteTable.Phases.Closed) wheel.BeginNight();
                foreach (var e in wheel.Advance(dt))
                    if (e.Kind == "rest" && e.Others != null) RailReacts(e);
            }
            railCheck -= dt;
            if (railCheck > 0) return;
            railCheck = 2f;
            foreach (var id in Patrons.Roster.Keys.Where(k => Patrons.Roster[k].Game == "wheel"))
            {
                if (gamingRoom.SpotOf(id, Clock.Minute) == "rail") wheel.Seat(id);
                else wheel.Unseat(id);
            }
        }
    }
}
