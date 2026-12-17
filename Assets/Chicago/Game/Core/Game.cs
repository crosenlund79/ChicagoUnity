using System.Collections.Generic;
using System.Linq;
using Chicago.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Chicago
{
    /// <summary>
    /// The one object in the scene. It builds the city from its data, runs the parts in a fixed order
    /// (rules 60 times a second, pictures every frame) and starts, saves and loads a night.
    /// </summary>
    public partial class Game : MonoBehaviour, Menus.IHost
    {
        public enum Modes { Title, Opening, Playing, Paused, Map }

        /// <summary>How far the picture is between the last two steps of the simulation, 0 to 1.</summary>
        public static float Between { get; private set; }

        public Modes Mode { get; private set; }
        public Options Options { get; private set; }
        public Player Player { get; private set; }
        public Rooms Rooms { get; private set; }
        public Talk Talk { get; private set; }
        public StreetLife Life { get; private set; }
        public Rackets Rackets { get; private set; }
        /// <summary>U002.5: the night's violence on record, and the armed crews out driving.</summary>
        public Incidents Incidents { get; } = new();
        public DriveBys Crews { get; private set; }
        public CityCamera View { get; private set; }
        public List<Car> Parked { get; } = new();
        public GameClock Clock { get; } = new();
        public Weather Weather { get; } = new();
        public GameInput Controls { get; } = new();
        /// <summary>Something else holds the controls (the smoke run).</summary>
        public bool Scripted;
        public CityMap Sheet { get; private set; }
        /// <summary>U005: the way to the place picked on the map, or to the followed case.</summary>
        public Guide Guide { get; private set; }
        /// <summary>The streets as they stand round Danny (the benchmark asks how they come and go).</summary>
        public CityView Streets => city;

        City whole;
        DistrictData data;
        CityView city;
        ElTrain train;
        Contacts contacts;
        LightField light;
        SkyView sky;
        Blood blood;
        Gunfire gunfire;
        Dictionary<string, VehicleData> vehicles;
        float answer = -1f, answered = -999f;
        Sounds sounds;
        public Sounds Sounds => sounds;
        Soundscape scape;
        CarAudio carAudio;
        Signposts signs;
        Hud hud;
        Menus menus;
        Opening opening;
        DynamicQuads lamps, glare;
        readonly List<(float due, bool near)> thunder = new();
        readonly List<(float due, Person who)> carriedOff = new();
        readonly List<Engine> engines = new();
        float titleTime;
        InteriorData club;
        int warned = -1;

        void Awake()
        {
            float began = Time.realtimeSinceStartup;
            Application.targetFrameRate = -1;
            QualitySettings.vSyncCount = 1;
            Time.fixedDeltaTime = MapMath.Step;
            Time.maximumDeltaTime = .1f;
            Physics2D.simulationMode = SimulationMode2D.Script;   // bodies are moved by Motion alone
            Art.Load();
            whole = City.Load();
            data = whole.All;
            var vehicles = CityFiles.Load<Dictionary<string, VehicleData>>("vehicles");
            Widening.Scale(vehicles);
            TrafficDriver.Size = Widening.Cars;
            TrafficDriver.Pace = Widening.Speed;
            TrafficDriver.Overtake = Widening.On ? 100f : 56f;
            if (Widening.On) { CrowdPlan.Wide = true; CrowdPlan.KeepRight = 18f; CrowdPlan.ToWall = 44f; }
            city = new CityView(whole, transform);
            Physics2D.SyncTransforms();
            View = new CityCamera(Camera.main, data.bounds);
            light = new LightField();
            sky = new SkyView(city, Clock, Weather, transform);
            sounds = new Sounds(transform, this);
            blood = new Blood(transform);
            gunfire = new Gunfire(transform, sounds);
            Rooms = new Rooms(city, transform);
            club = Rooms.PlaceOf("copper_owl").Plan;
            scape = new Soundscape(sounds, data, Rooms);
            carAudio = new CarAudio(sounds);

            var actors = new GameObject("Actors").transform;
            actors.SetParent(transform, false);
            var danny = new Person(actors, "danny", "characters/danny", Appearances.Pick("characters/danny", "danny", 1), 1932);
            foreach (var c in data.cars) Parked.Add(new Car(actors, vehicles[c.type], c.paint, c.pos, c.rot, c.owner, DetailedSedan(c)));
            Ground.Build(data.bounds, city.Root, data.buildings);
            Player = new Player(danny, city, gunfire) { Cars = Parked, Interact = Interact };
            Life = new StreetLife(whole, actors, vehicles, Parked, danny);
            this.vehicles = vehicles;
            Car.Fx = new CarFx(actors);
            Crews = new DriveBys(data, actors, vehicles, gunfire, Life, () => View.View);
            contacts = new Contacts(actors);
            MakeLaw(actors);
            train = new ElTrain(actors, data.el_line, sounds);
            lamps = new DynamicQuads(actors, "Car lamps", Art.World("fx/glow", Lit.Unlit, additive: true), Z.Order(Z.Raised, -1));   // under the El and the railroad bridge
            glare = new DynamicQuads(actors, "Wet glare", Art.World("fx/reflection", Lit.Unlit, additive: true), Z.Order(Z.Reflection, 2));

            UiKit.Events(transform);
            hud = new Hud(transform, whole);
            Guide = new Guide(Crews.Roads);
            Guide.Arrived += t => hud.Notice(t.Id == "spot" ? "This is the spot you marked." : $"Here it is: {t.Name}.");
            Sheet = new CityMap(transform, whole, Rooms, Guide);
            signs = new Signposts(Rooms, data, transform);
            Talk = new Talk(hud, sounds, scape, Player, Clock) { Sleeps = Sleep };
            menus = new Menus(transform, this);
            opening = new Opening(sounds, hud, View, whole.Riverside, Room.Outside(club, club.doors[0], 0));
            Wire();
            MakeGaming();
            MakeCity(actors);

            Options = Options.Load();
            Options.Apply(sounds, sky);
            Physics2D.SyncTransforms();
            StartCoroutine(Art.Warm(data));
            ToTitle();
            Meter.AwakeMs = (Time.realtimeSinceStartup - began) * 1000f;
        }

        /// <summary>Danny's own sedan and the Owl customer's are the detailed ones.</summary>
        static string DetailedSedan(ParkedData c) => c.owner == "danny" ? "cars/sedan_maroon" : c.owner == "a Copper Owl customer" ? "cars/sedan_black" : null;

        void Wire()
        {
            Nightlife.Minute = () => Clock.Minute;
            Nightlife.Say = (who, line) => Aloud(who, line);
            sounds.Walled = p => Rooms.At(p) != Rooms.Current;
            Player.Notice += hud.Notice;
            Player.Entered += c => sounds.Play("vehicles/door", -4f);
            Player.Left += c => sounds.Play("vehicles/door", -4f);
            Player.GunDid += e => { if (e is GunEvent.Reload) sounds.Play("weapons/pistol_reload", -4f); };
            Life.Said += hud.Say;
            Life.Delivered += p => sounds.PlayAt("places/crate_down", p, -10f, 1f, 700f);
            gunfire.Shot += (at, reach) => { Life.HearGunshot(at); Rooms.At(at)?.Life?.Startle(); Onlookers(at, "shot"); View.Shake(Mathf.Lerp(3f, .5f, Mathf.Clamp01(((at - Player.Pos).magnitude - 200f) / 600f))); };
            // the record: who fired, what was hit, who saw it, what came of it
            Incidents.Clock = () => Clock.Minute;
            Incidents.DistrictAt = p => whole.At(p).name;
            Incidents.Watchers = (p, r) => { int n = 0; foreach (var w in Life.Everyone()) if (w.Body.Active && !w.Body.Down && (w.Body.Pos - p).sqrMagnitude < r * r) n++; return n; };
            Incidents.Name(Player.Danny, "Danny");
            gunfire.Fired += Incidents.Fired;
            gunfire.Struck += Incidents.Struck;
            gunfire.Struck += (shooter, what, at) =>
            {
                // Danny kills somebody in the street: before long their friends come for him in a car (once in a while, not every time)
                if (shooter == Player.Danny && what is Person p && p.Down && p != Player.Danny && Rooms.Current == null && answer < 0 && Time.time - answered > 240f) answer = Time.time + 45f;
            };
            Life.Wrecked += c => { Incidents.Wrecked(c, c.Occupant); Onlookers(c.Pos, "crash"); };
            Crews.Did += (c, what) =>
            {
                Debug.Log($"[crew] {c.Name}: {what}");
                if (what.StartsWith("sent")) { Incidents.Name(c.Gunner, c.Name + "'s gunman"); Incidents.Name(c.Driver, c.Name + "'s driver"); }
                if (what.StartsWith("opens fire") && c.Target.Person == Player.Danny) hud.Notice("A car! They are shooting at you.");
            };
            foreach (var c in Parked.Concat(Life.Cars())) Hear(c);
            Life.Flow.Made = Hear;
            void Hear(Car c)
            {
                c.HitWall += impact => { carAudio.Knock(c, impact, false); if (c == Player.Car) View.Shake(Mathf.Min(impact * .03f, 9f)); };
                c.HitCar += impact => { carAudio.Knock(c, impact, true); if (c == Player.Car) View.Shake(Mathf.Min(impact * .03f, 9f)); };
                c.Struck += (p, impact) => { carAudio.Struck(p); View.Shake(Mathf.Min(impact * .03f, 8f)); if (p.Down || impact > 150f) Incidents.RunDown(c, p); };
                c.Hurt += (car, zone, heavy) => { if (heavy) sounds.PlayAt("vehicles/impact_car", car.Pos, 2f, .6f, 900f); };
            }
            foreach (var p in contacts.People) p.Fell += CarryOff;
            Rooms.Made = r =>
            {
                foreach (var p in r.People.Values) p.Fell += CarryOff;
                Present(r);
            };
            void CarryOff(Person who) => carriedOff.Add((Time.time + 4f, who));
            WireLaw();
        }

        /// <summary>Who keeps hours of their own is in the room only then; nobody comes or goes before Danny's eyes.</summary>
        void Present(Room r)
        {
            if (r.Record != null || r.Alpha > 0) return;
            foreach (var p in r.People.Values) if (!p.Down) p.Active = !Rooms.Away.Contains(p.Id) && Conversations.InRoom(p.Id, Clock.Minute, out _) && GamingPresent(p.Id, Clock.Minute);
        }

        // ------------------------------------------------------------------ a night begins

        /// <summary>The front page, over the living street.</summary>
        public void ToTitle()
        {
            Begin(Rackets.New(), GameClock.StartMinute + 70f);
            Player.Danny.Active = false;
            Mode = Modes.Title;
            titleTime = 0;
            hud.Visible = false;
            menus.ShowTitle();
            Pause(false);
        }

        void Begin(Rackets rackets, float minute, SaveGame from = null)
        {
            Rackets = rackets;
            Clock.Minute = minute;
            Clock.Awake = 0;
            Weather.BeginNight(rackets.Night, minute);
            Weather.Snap();
            Talk.Begin(rackets, from?.Met);
            blood.Clear();
            gunfire.Clear();
            Crews.Clear();
            Car.Fx.Clear();
            Incidents.Restore(from?.Incidents);
            answer = -1f;
            thunder.Clear();
            carriedOff.Clear();
            Sheet.Hide();
            Rooms.Begin(from?.Away, from?.Dark);
            contacts.Reset(Rooms.Away);
            if (Player.Car != null) Player.StepOut(data.spawn, data.spawn_facing);
            for (int i = 0; i < Parked.Count; i++) { Parked[i].Place(data.cars[i].pos, data.cars[i].rot); Parked[i].Repair(); }
            Player.Danny.Revive();
            Player.Danny.Active = true;
            Player.Danny.Gun = new Gun(CityFiles.Load<GunRules>("pistol"));
            BeginLaw(from);
            BeginGaming(from);
            Put(data.spawn, data.spawn_facing);
            Life.View = View.View;
            Life.Reset(minute, Weather.Rain);
            Guide.Restore(from?.Destination);
            Controls.Clear();
            Player.LockFire();
        }

        /// <summary>A fresh night already under way, with Danny here (the smoke run).</summary>
        public void Stage(Vector2 at, float minute, string weather)
        {
            Begin(Rackets.New(), minute);
            Weather.Force(weather);
            menus.Close();
            hud.Film(false);
            hud.Visible = true;
            Pause(false);
            Mode = Modes.Playing;
            Put(at, Mathf.PI * .5f);
            Life.View = View.View;
            Life.Reset(minute, Weather.Rain);
        }

        void Put(Vector2 p, float facing)
        {
            Player.Danny.Place(p, facing);
            Rooms.Follow(p, true, true);
            View.Snap(p);
        }

        public void NewGame()
        {
            Begin(Rackets.New(), GameClock.StartMinute);
            menus.Close();
            hud.Visible = true;
            Pause(false);
            Mode = opening.Start() ? Modes.Opening : Modes.Playing;
            if (Mode == Modes.Playing) hud.ShowHelp(14f);
        }

        public void Load(SaveGame s)
        {
            Begin(s.Rackets, s.Minute, s);
            if (s.Rain != null) Weather.Rain = s.Rain.Value;
            if (s.Fog != null) Weather.Fog = s.Fog.Value;
            Clock.Awake = s.Awake;
            for (int i = 0; i < Mathf.Min(s.Cars.Count, Parked.Count); i++)
            {
                Parked[i].Place(new Vector2(s.Cars[i].X, s.Cars[i].Y), s.Cars[i].Heading);
                if (s.Cars[i].Damage != null) Parked[i].SetDamage(s.Cars[i].Damage);
            }
            var danny = Player.Danny;
            Player.Pistol.Ammo = s.Ammo;
            Player.Pistol.Spare = s.Spare;
            if (s.Hurt != null) foreach (var h in s.Hurt) danny.Condition.Damage[h.Key] = h.Value;
            danny.Condition.Untreated = s.Untreated;
            danny.Condition.Dressed = s.Dressed;
            if (s.Room != null && Rooms.PlaceOf(s.Room) is { Upstairs: true }) Rooms.Floor(s.Room, true);
            Put(new Vector2(s.X, s.Y), s.Facing);
            Standable();
            Life.View = View.View;
            Life.Reset(s.Minute, Weather.Rain);
            Life.Lose(s.Fallen);
            foreach (var w in s.Wrecks ?? new List<SaveGame.WreckState>())
                if (w.Type != null && vehicles.TryGetValue(w.Type, out var type)) Life.Restore(type, w.Paint, new Vector2(w.X, w.Y), w.Heading, w.Damage);
            if (s.Driving >= 0 && s.Driving < Parked.Count) Player.Enter(Parked[s.Driving]);
            Rooms.Follow(Player.Pos, Player.OnFoot, true);
            sounds.Hush();
            hud.Film(false);
            hud.Visible = true;
            menus.Close();
            Pause(false);
            Mode = Modes.Playing;
            hud.Notice($"{Clock.Weekday(Rackets.Night)} {Clock.Period.ToUpperInvariant()}, {Clock.Text}");
        }

        /// <summary>U005: a save from before a room was set out again may have Danny inside a table or a wall: he stands by its door, or its stairs.</summary>
        void Standable()
        {
            var room = Rooms.Current;
            if (room == null || Physics2D.OverlapCircle(Map.ToUnity(Player.Pos), Person.Radius * .8f * Map.Unit, PhysicsLayers.WorldMask) == null) return;
            if (room.Data.id == "bohemia_upstairs") Put(room.Data.room.position + Refit.Landing, 0);
            else if (room.Data.doors.Length > 0) Put(room.InsideOf(room.Data.doors[0], 18f), Player.Danny.Facing);
        }

        public bool Save(int slot)
        {
            var d = Player.Danny;
            var s = new SaveGame
            {
                Rackets = Rackets, Minute = Clock.Minute, Awake = Clock.Awake, X = Player.Pos.x, Y = Player.Pos.y, Facing = d.Facing,
                Ammo = d.Gun.Ammo, Spare = d.Gun.Spare, Hurt = new Dictionary<string, int>(d.Condition.Damage), Driving = Player.Car == null ? -1 : Parked.IndexOf(Player.Car),
                Met = Talk.Met.ToList(), Away = Rooms.Away.Concat(carriedOff.Select(c => c.who.Id)).Distinct().ToList(),
                District = whole.At(Player.Pos).id, Room = Rooms.Current?.Data.id, Rain = Weather.Rain, Fog = Weather.Fog, Dark = Rooms.Dark.ToList(), Fallen = Life.Fallen().ToList()
            };
            foreach (var c in Parked) s.Cars.Add(new SaveGame.CarState { X = c.Pos.x, Y = c.Pos.y, Heading = c.Heading, Damage = c.Damage.Save() });
            foreach (var c in Life.Wrecks) s.Wrecks.Add(new SaveGame.WreckState { Type = c.Type.id, Paint = c.Paint, X = c.Pos.x, Y = c.Pos.y, Heading = c.Heading, Damage = c.Damage.Save() });
            s.Incidents = Incidents.Log.ToList();
            s.Untreated = d.Condition.Untreated;
            s.Dressed = d.Condition.Dressed;
            SaveLaw(s);
            s.Destination = Guide.Chosen;
            // U004: what is on a table counts as Danny's (a hand under way as folded), only in the file
            int held = GamingForSave();
            Rackets.Money += held;
            try { return s.Write(slot); }
            finally { Rackets.Money -= held; }
        }

        // ------------------------------------------------------------------ the menu's wishes

        public void Resume()
        {
            menus.Close();
            Pause(false);
            Mode = Modes.Playing;
        }

        public void SkipOpening() => opening.Skip();

        public void OpenPause()
        {
            Mode = Modes.Paused;
            Pause(true);
            menus.ShowPause();
        }

        public void OpenMap()
        {
            Mode = Modes.Map;
            Pause(true);
            Sheet.Show(Player.Pos, Player.Car?.Heading ?? Player.Danny.Facing, Parked.Find(c => c.Owner == "danny"), Clock.Minute, Cases(), journal.Followed);
        }

        public void CloseMap() { Sheet.Hide(); Resume(); }

        void Pause(bool on)
        {
            Time.timeScale = on ? 0 : 1;
            AudioListener.pause = on;
            Controls.Clear();
            Player.LockFire();
        }

        public void Quit()
        {
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        public void OptionsChanged()
        {
            Options.Apply(sounds, sky);
            Options.ApplyScreen();
            Options.Save();
        }

        // ------------------------------------------------------------------ what E does

        SpotData Spot()
        {
            var room = Rooms.Current;
            var spot = room?.SpotAt(Player.Danny.Pos);
            return spot != null && room.People.TryGetValue(spot.id, out var p) && (p.Down || !p.Active) ? null : spot;
        }

        bool Interact()
        {
            var spot = Spot();
            if (spot != null) { Use(spot, Rooms.Current); return true; }
            var contact = Rooms.Current == null ? contacts.Near(Player.Danny.Pos) : null;
            if (contact != null) { Talk.With(contact.Id, null); return true; }
            if (CityInteract()) return true;
            if (LawInteract()) return true;
            if (Rooms.DoorAt(Player.Danny.Pos) == null && FurnitureInteract()) return true;
            var door = Rooms.DoorAt(Player.Danny.Pos);
            if (door == null) return false;
            var d = door.Value;
            if (d.Room == null) { hud.Notice(d.Closed); sounds.Play("places/door", -12f); return true; }
            Vector2 to = d.Outside ? d.Room.InsideOf(d.Data, 16f) : d.Room.Outside(d.Data, 18f);
            Player.Danny.Place(to, MapMath.Angle(d.Outside ? -d.Data.side : d.Data.side));
            sounds.Play("places/door", -4f);
            if (d.Outside && d.Room.Data.id is "barber_shop" or "grocery" or "hardware") sounds.Play("places/shop_bell", -6f);
            return true;
        }

        /// <summary>Something in a room: most of it is talk, some of it is a switch or a flight of stairs.</summary>
        void Use(SpotData spot, Room room)
        {
            if (spot.id.StartsWith("lights/")) { Rooms.Switch(room); sounds.Play("cues/light_switch", -6f); return; }
            if (UseGaming(spot)) return;
            switch (spot.id)
            {
                case "bohemia_up":
                    Stairs(true, Refit.Landing, 0);
                    if (warned != Rackets.Night) hud.Notice("Gus watches you go up. He doesn't stop you - but Madame will hear of it.");
                    warned = Rackets.Night;
                    return;
                case "bohemia_down": Stairs(false, Refit.Foot, 0); return;
                case Refit.RopedStairs: hud.Notice("A rope across the bottom step. Whoever lives up there isn't expecting you."); return;
            }
            if (!spot.id.StartsWith("bohemia_room_")) { Talk.With(spot.id, room); return; }
            int n = spot.id[^1] - '0';
            sounds.Play("places/door", -12f);
            hud.Notice(n == 6 ? "Madame Lavigne's own rooms. Locked, and Gus has the only other key."
                : (n + Rackets.Night) % 2 == 0 ? $"Room {n}. Locked - nobody in it just now." : $"Room {n}. Somebody's in there - the door's locked, and you leave it be.");
        }

        void Stairs(bool up, Vector2 at, float facing)
        {
            Rooms.Floor("bohemia_upstairs", up);
            Player.Danny.Place(Rooms.PlaceOf(up ? "bohemia_upstairs" : "bohemia").Plan.room.position + at, facing);
            Rooms.Follow(Player.Danny.Pos, true);
            sounds.Play("house/footsteps", -8f);
        }

        string Prompt(out Vector2? ring, out Room atDoor)
        {
            ring = null;
            atDoor = null;
            if (Mode != Modes.Playing || Talk.Going || !Player.OnFoot || Player.Danny.Down || GamingBusy) return "";
            var spot = Spot();
            if (spot != null) { ring = Rooms.Current.People.TryGetValue(spot.id, out var p) ? p.Pos : spot.pos; return Rooms.Say("E   ", Rooms.Current.Dark && spot.id.StartsWith("lights/") ? "Switch the lights on" : spot.prompt); }
            var contact = Rooms.Current == null ? contacts.Near(Player.Danny.Pos) : null;
            if (contact != null) { ring = contact.Pos; return contact.Id == "dutch" ? "E   Talk to Dutch" : "E   Talk to Mr. Feeney"; }
            string streetPrompt = CityPrompt(out var streetRing);
            if (streetPrompt != "") { ring = streetRing; return streetPrompt; }
            string law = LawPrompt(out var lawRing);
            if (law != "") { ring = lawRing; return law; }
            var door = Rooms.DoorAt(Player.Danny.Pos);
            if (door != null) { atDoor = door.Value.Outside ? door.Value.Room : null; return Rooms.Say("E   ", door.Value.Prompt); }
            string seat = FurniturePrompt(out var seatRing);
            if (seat != "") { ring = seatRing; return seat; }
            var car = Player.EnterableCar();
            if (car == null) return "";
            return car.Owner == "danny" ? "E   Get in your car" : Rooms.Say("E   Take the ", car.Type.id is "coupe" or "sedan" ? car.Type.id : car.Type.id == "police" ? "police car" : "car");
        }

        // ------------------------------------------------------------------ time

        void Sleep(string until, string words)
        {
            float wake = Conversations.WakeMinute(Clock.Minute, until), minutes = wake - Clock.Minute;
            Rackets.Advance(minutes);
            if (Clock.Advance(minutes)) TurnOver();
            Clock.Awake = 0;
            foreach (var c in carriedOff) Rooms.Away.Add(c.who.Id);
            carriedOff.Clear();
            if (until == "evening") Rooms.ResetPeople();
            contacts.Reset(Rooms.Away);
            blood.Clear();
            var worse = Player.Danny.Condition.Rest();   // U004, the original's rest: grazes heal, wounds wait for the Doc
            Weather.BeginNight(Rackets.Night, Clock.Minute);
            Weather.Snap();
            Life.Reset(Clock.Minute, Weather.Rain);
            string news = until == "evening" ? "The street lamps are coming on." : "The city's been up for hours.";
            if (worse.Count > 0) news += $"\n\nYour {BodyCondition.Names[worse[0]].ToLowerInvariant()} throbs. It wants a doctor.";
            else if (Player.Danny.Condition.Worst >= BodyCondition.Wounded) news += "\n\nThe wounds are still there. Doc Pettibone's on Pruitt Street.";
            hud.BlackCard($"{words}\n\n{Clock.Weekday(Rackets.Night)} {Clock.Period.ToUpperInvariant()}\n{Clock.Text}\n\n{news}", 4.5f);
            Save(0);
        }

        void TurnOver()
        {
            Rackets.EndNight();
            Clock.TurnOver();
            Weather.BeginNight(Rackets.Night, Clock.Minute, true);
            NewNightLaw();
            NewNightGaming();
        }

        void PassTime(float dt)
        {
            float before = Clock.Minute;
            Rackets.Advance(dt);
            if (Clock.Advance(dt)) { TurnOver(); hud.Notice("Another night in Chicago."); Save(0); before = Clock.Minute; }
            Weather.Advance(Clock.Minute);
            foreach (var t in Weather.ThunderBetween(before, Clock.Minute))
            {
                sky.Lightning(t.Near);
                thunder.Add((Time.time + (t.Near ? .5f : 2.4f), t.Near));
            }
            for (int i = thunder.Count - 1; i >= 0; i--)
            {
                if (Time.time < thunder[i].due) continue;
                sounds.Play(thunder[i].near ? "weather/thunder_near" : "weather/thunder_far", Rooms.Current != null ? -14f : thunder[i].near ? -4f : -8f, 1f, Bus.Street);
                thunder.RemoveAt(i);
            }
            for (int i = carriedOff.Count - 1; i >= 0; i--)
            {
                if (Time.time < carriedOff[i].due) continue;
                var who = carriedOff[i].who;
                Rooms.Away.Add(who.Id);
                if (who.Root != null) who.Active = false;   // else the room has been cleared away already
                carriedOff.RemoveAt(i);
            }
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            Car.Step++;
            Meter.Step.Begin();
            bool playing = Mode == Modes.Playing;
            if (playing) PassTime(dt);
            Vector2 aim = View.ScreenToMap(Controls.Mouse);
            if (playing)
            {
                bool busy = Talk.Going || hud.Covered || LawBusy || GamingBusy;
                if (Talk.Going) Talk.Tick(Controls);
                Player.Tick(Controls, aim, busy || Talk.Going, dt);
            }
            else Controls.Used();
            Life.View = View.View;
            if (playing && answer > 0 && Time.time > answer)
            {
                answer = -1f;
                answered = Time.time;
                Crews.Send(DriveBys.Of(Player.Danny, "Danny"), "the dead man's friends");
            }
            Crews.Tick(dt, Player.Pos);
            TickLaw(dt, playing);
            if (playing) { TickGaming(dt); TickSpeedster(dt); TickFurniture(dt); }
            if (playing)
            {
                if (Rooms.Current != null && Guide.Chosen?.Id == Rooms.Current.Data.id) Guide.Clear();   // he is in it
                Guide.Tick(Player.Pos, !Player.OnFoot, dt);
            }
            TickCity(dt, playing);
            Meter.Life.Begin();
            Life.Tick(dt, Clock, Weather.Rain, Player.GunOut, Player.Car);
            Meter.Life.End();
            foreach (var c in Parked) c.Tick(dt);
            Meter.Rooms.Begin();
            Rooms.Attend(playing ? Player.Pos : View.Eye, Clock.Minute);
            foreach (var r in Rooms.All) if (r.Built) Present(r);
            Meter.Rooms.End();
            Rooms.Tick(dt);
            contacts.Tick(dt, Player.Pos, Talk.Who);
            train.Tick(dt, Player.Pos, Rooms.Current != null);
            gunfire.Tick(dt);
            if (Rooms.Follow(Player.Pos, Player.OnFoot && Mode != Modes.Title && Mode != Modes.Opening) && Rooms.Current != null && playing)
                foreach (var p in Rooms.Current.Data.people)
                    if (Rooms.Current.Record == null && !Conversations.InRoom(p.id, Clock.Minute, out string words) && words != "") { hud.Notice(words); break; }
            Meter.Step.End();
        }

        // ------------------------------------------------------------------ pictures

        void Update()
        {
            if (!Scripted) Controls.Sample();
            LawKeys();
            if (GamingKeys()) { Controls.Clear(); return; }
            if (JournalKeys()) { Controls.Clear(); return; }
            if (Mode == Modes.Map)
            {
                var mouse = UnityEngine.InputSystem.Mouse.current;
                if (GameInput.Pressed(Key.Escape) || GameInput.Pressed(Key.M)) CloseMap();
                else if (GameInput.Pressed(Key.R)) Sheet.Recentre();
                else if (GameInput.Pressed(Key.C)) Sheet.ShowCity();
                else if (GameInput.Pressed(Key.X)) Sheet.ClearGoal();
                else if (mouse != null && !Scripted) Sheet.Update(Controls.Mouse, mouse.leftButton.isPressed, mouse.rightButton.isPressed, mouse.scroll.ReadValue().y);
                return;
            }
            if (Mode == Modes.Opening && (Controls.Interact || GameInput.Pressed(Key.Escape))) { opening.Skip(); Controls.Clear(); }
            else if (GameInput.Pressed(Key.Escape))
            {
                if (Mode == Modes.Playing) { if (Talk.Going) Talk.End(); else OpenPause(); }
                else menus.Escape();
            }
            if (Mode == Modes.Playing && GameInput.Pressed(Key.F1)) hud.ToggleHelp();
            if (Mode == Modes.Playing && !Talk.Going && !hud.Covered && GameInput.Pressed(Key.M)) OpenMap();
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            Meter.Late.Begin();
            Between = Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime);
            Look(dt);
            Meter.Stream.Begin();
            city.Stream(View.View, Player.Car != null && Mode == Modes.Playing ? Player.Velocity : Vector2.zero);
            Meter.Stream.End();
            var room = Rooms.Current;
            sky.Indoors = room?.Data.room;
            sky.Update(View, dt);
            light.Begin(View.View);
            Meter.Draw.Begin();
            Life.Draw(city, View, light);
            DrawCity();
            Crews.Draw(city, View, light);
            DrawLaw();
            Meter.Draw.End();
            Player.Danny.Indoors = room != null;
            Under(dt);
            if (Mode != Modes.Title && Mode != Modes.Opening) Player.Danny.Draw(city, View, light);
            else Player.Danny.Show(false);
            contacts.Draw(city, View, light);
            train.Draw(View, sky.Lamps, sky.Ambient);
            foreach (var c in Parked) c.Draw(View, light, lamps, glare, sky.Lamps, Weather.Rain, c.Driven);
            foreach (var c in Life.Cars()) c.Draw(View, light, lamps, glare, sky.Lamps, Weather.Rain, c.Driven);
            foreach (var c in Parked) Car.Fx.Emit(c, dt, light);
            foreach (var c in Life.Cars()) Car.Fx.Emit(c, dt, light);
            Car.Fx.Draw(light, dt);
            lamps.Flush();
            glare.Flush();
            Rooms.Draw(city, View, light, Player.Danny, dt);
            blood.Draw(light, dt);
            gunfire.Draw(light, dt);
            foreach (var cell in city.Standing) foreach (var l in cell.Lights) light.Add(l.Pos, l.Radius, l.Color, l.Energy * (l.Night ? sky.Lamps : 1f));
            if (Player.OnFoot && room == null && Mode == Modes.Playing) light.Add(Player.DrawnPos, 90f, new Color(.95f, .88f, .75f), .55f * sky.Lamps);

            string prompt = Prompt(out var ring, out var atDoor);
            signs.Update(View, light, Player.DrawnPos, room, atDoor, ring, Clock.Minute, dt);
            light.Render(sky.Ambient, View.Camera.pixelWidth, View.Camera.pixelHeight);
            if (Mode is Modes.Playing or Modes.Paused)
                hud.Refresh(whole.At(Player.Pos), Player, Rackets, Clock, room != null ? room.Data.name : city.PlaceName(Player.Pos), prompt, Controls.Mouse, View, Guide, WayOut(room), dt);
            RefreshLaw();
            Cursor.visible = Mode != Modes.Playing || Talk.Going || !Player.OnFoot || GamingBusy;

            Vector2 ear = Mode is Modes.Title or Modes.Opening ? View.Eye : Player.DrawnPos;
            sounds.Listen(ear);
            scape.Update(ear, room, !Player.OnFoot, Clock, Weather, dt);
            engines.Clear();
            Life.Flow.Engines(ear, CarAudio.Reach, engines);
            carAudio.Update(Player.Car, engines, dt);
            Meter.Late.End();
        }

        /// <summary>Indoors the way to anywhere begins at the door (or the stairs down).</summary>
        static Vector2? WayOut(Room room)
        {
            if (room == null) return null;
            foreach (var d in room.Data.doors) if (!d.inner) return Room.Outside(room.Data, d, 0);
            foreach (var d in room.Data.doors) return Room.Outside(room.Data, d, 0);
            foreach (var s in room.Data.spots) if (s.id == "bohemia_down") return s.pos;
            return null;
        }

        static readonly int UnderId = Shader.PropertyToID("_ChUnder");
        float under;

        /// <summary>
        /// U005: under the El, the railroad bridge, an awning or a tree, what hangs over Danny thins out round him (and round
        /// his car) for as long as he is there; everything else up there stays as solid as it is.
        /// </summary>
        void Under(float dt)
        {
            bool playing = Mode is Modes.Playing or Modes.Paused && Rooms.Current == null;
            under = Mathf.MoveTowards(under, playing && city.Covered(Player.DrawnPos, View, Player.Car != null ? 46f : 4f) ? 1f : 0f, dt * 4f);
            Vector2 at = Map.ToUnity(Player.Car != null ? Player.DrawnPos : Player.DrawnPos + new Vector2(0, -7f));
            Shader.SetGlobalVector(UnderId, new Vector4(at.x, at.y, (Player.Car != null ? 132f : 62f) * Map.Unit, under * .74f));
        }

        void Look(float dt)
        {
            switch (Mode)
            {
                case Modes.Title:
                    titleTime += Time.unscaledDeltaTime;
                    View.Film(Room.Outside(club, club.doors[0], 70f) + new Vector2(-190f + 120f * Mathf.Sin(titleTime * .035f), 20f), 1.05f);
                    break;
                case Modes.Opening:
                    opening.Update(dt);
                    if (opening.Running) break;
                    Mode = Modes.Playing;
                    Put(Player.Danny.Pos, Player.Danny.Facing);
                    hud.ShowHelp(14f);
                    break;
                default:
                    float? ratio = Player.Car == null ? null : Player.Car.Speed / Player.Car.Type.@params.max_speed;
                    if (dt > 0) View.Track(Player.DrawnPos, Player.Velocity, ratio, dt);
                    break;
            }
        }

        void OnDestroy()
        {
            light?.Dispose();
            Life?.Dispose();
            Time.timeScale = 1;
            AudioListener.pause = false;
        }
    }
}
