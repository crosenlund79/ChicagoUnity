using System;
using Chicago.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace Chicago
{
    /// <summary>
    /// Lefty Moran in the street (the original's Rival, M006): a body moved by a RivalBrain on his corner outside Doyle's
    /// Garage. He looks for Danny as the beat cop does, shoots at him once provoked, can be wounded and killed under the
    /// same body rules as everybody else. Shot dead, he stays dead (saved).
    /// </summary>
    public class Lefty
    {
        public const string Name = "Lefty Moran";
        public readonly Person Body;
        public RivalBrain Brain;
        /// <summary>In a talk or a fistfight: he stands his ground facing Danny.</summary>
        public bool Held;
        public event Action<bool> ShotByDanny;
        readonly Vector2[] post;
        readonly Gunfire gunfire;
        readonly Player player;
        float lastDannyShot = -99f;
        bool wounded;

        public Lefty(Transform parent, Gunfire gunfire, Player player)
        {
            this.gunfire = gunfire;
            this.player = player;
            post = Widening.Points(new Vector2(1180, 1392), new Vector2(1330, 1392));
            var rules = CityFiles.Load<GunRules>("pistol");
            rules.spare_rounds = 999;   // he came out with pockets full
            rules.spread_degrees += 3f;   // and he is no marksman
            Body = new Person(parent, "lefty", "characters/rival", Appearances.Pick("characters/rival", "lefty", 1932007), 1932007) { Gun = new Gun(rules) { Spare = 999 } };
            Brain = new RivalBrain(post, 1932006);
            Body.Place(post[0], Mathf.PI * .5f);
            gunfire.Fired += (shooter, at, car) => { if (shooter == player.Danny) lastDannyShot = Time.time; };
            Body.ShotAt += (who, at, dir) =>
            {
                // only Danny's rounds make it personal (a stray police round does not)
                if (Time.time - lastDannyShot > 1.5f) return;
                Brain.Provoke(player.Pos);
                if (!wounded) { wounded = true; ShotByDanny?.Invoke(false); }
            };
            Body.Fell += who => { Brain.Fall(); if (Time.time - lastDannyShot < 3f) ShotByDanny?.Invoke(true); };
        }

        public bool Down => Body.Down;
        public bool Hostile => Brain.Hostile;
        public bool Hurt => Body.Condition.Worst >= BodyCondition.Wounded;
        public Vector2 Corner => post[0];

        public void Tick(float dt, bool indoors)
        {
            var b = Body;
            if (b.Down || b.Knocked > 0) { b.Tick(dt); return; }
            if (Held) { b.Move = Vector2.zero; b.AimPoint = player.Pos; b.Tick(dt); return; }
            if ((b.Pos - player.Pos).magnitude > Police.Lively && !Brain.Hostile) return;
            bool sees = !indoors && (b.Pos - player.Pos).magnitude < RivalBrain.Sight && Police.Clear(b.Pos, player.Pos) && !player.Danny.Down;
            var o = Brain.Update(dt, b.Pos, player.Pos, sees, b.Condition.Worst >= BodyCondition.Critical);
            Vector2 to = o.Goal - b.Pos;
            b.WalkSpeed = Mathf.Max(o.Speed, 1f);
            b.Move = o.Speed > 0 && to.magnitude > 6f ? to.normalized : Vector2.zero;
            b.AimPoint = o.Look;
            if (o.Fire) b.Gun.Trigger();
            if (Brain.Hostile && !b.Gun.IsDrawn) b.Gun.Draw();
            if (!Brain.Hostile && b.Gun.IsDrawn) b.Gun.Holster();
            b.Tick(dt);
            foreach (var e in b.Gun.Step(dt)) if (e == GunEvent.Fired) gunfire.Fire(b, player.Pos);
        }

        /// <summary>A new night: back at his corner. A dead man stays dead.</summary>
        public void Reset(bool dead)
        {
            Held = false;
            wounded = false;
            if (dead) { Brain.Fall(); Body.Revive(); Body.Condition.Damage["torso"] = 100; Body.Place(post[0], 0); Body.Active = false; return; }
            Brain = new RivalBrain(post, 1932006);
            Body.Revive();
            Body.Active = true;
            Body.Gun.Holster();
            Body.Place(post[0], Mathf.PI * .5f);
        }

        public void Draw(CityView city, CityCamera camera, LightField light)
        {
            bool seen = Body.Active && Map.Grow(camera.View, 80f).Contains(Body.Pos);
            Body.Show(seen);
            if (seen) Body.Draw(city, camera, light);
        }
    }

    /// <summary>
    /// The fistfight on screen (the original's Fights and FightDial): the brass dial, the lit zone, the needle; Space or the
    /// left button to throw or block. Bruises on both men when it is done; never lethal.
    /// </summary>
    public class FightDial
    {
        readonly RectTransform root;
        readonly Image zone, needle;
        readonly Text title, tally;
        readonly Sounds sounds;
        FistFight fight;
        Person danny, other;
        Action<bool> done;
        string name;

        public bool Going => fight != null;
        /// <summary>U004: the screen shakes with a blow (by how hard).</summary>
        public Action<float> Shake;
        /// <summary>U004: a fight is going on here: onlookers turn to watch, and react to the blows.</summary>
        public Action<Vector2, string> Commotion;
        string lastPhase = "";
        float telegraph;

        public FightDial(Transform canvas, Sounds sounds)
        {
            this.sounds = sounds;
            root = UiKit.Node(canvas, "Fight");
            root.anchorMin = root.anchorMax = new Vector2(.5f, .5f);
            root.sizeDelta = new Vector2(320, 320);
            root.anchoredPosition = new Vector2(0, 30);
            var back = UiKit.Box(root, new Color(0, 0, 0, .55f));
            back.rectTransform.sizeDelta = new Vector2(250, 250);
            zone = UiKit.Box(root, new Color(.95f, .62f, .28f, .9f));
            zone.sprite = Art.Whole("ui/fight_dial");
            zone.type = Image.Type.Filled;
            zone.fillMethod = Image.FillMethod.Radial360;
            zone.fillOrigin = (int)Image.Origin360.Top;
            zone.fillClockwise = true;
            zone.rectTransform.sizeDelta = new Vector2(210, 210);
            var dial = UiKit.Picture(root, "ui/fight_dial", new Vector2(210, 210));
            dial.color = new Color(1, 1, 1, .85f);
            needle = UiKit.Picture(root, "ui/fight_needle", new Vector2(210, 210));
            title = UiKit.Label(root, "", 20, UiKit.Copper, null, TextAnchor.MiddleCenter).At(new Vector2(.5f, 1), new Vector2(0, 20), new Vector2(500, 30));
            tally = UiKit.Label(root, "", 18, UiKit.Cream, null, TextAnchor.MiddleCenter).At(new Vector2(.5f, 0), new Vector2(0, -10), new Vector2(500, 50));
            root.gameObject.SetActive(false);
        }

        public void Start(Person danny, Person other, string name, float bonus, float pace, Action<bool> done)
        {
            this.danny = danny;
            this.other = other;
            this.name = name;
            this.done = done;
            fight = new FistFight(1932 + (int)(Time.time * 10f), bonus, pace);
            root.gameObject.SetActive(true);
            title.text = "A FIGHT WITH " + name.ToUpperInvariant();
            lastPhase = "";
            Show("");
            Commotion?.Invoke(other.Pos, "start");
        }

        static string Pick(int i, params string[] lines) => lines[i % lines.Length];

        /// <summary>A blow lands: the man it lands on rocks back a step.</summary>
        static void Knock(Person hit, Person from, float by)
        {
            hit.Act("flinch", .5f);
            hit.Place(hit.Pos + (hit.Pos - from.Pos).normalized * by, hit.Facing);
        }

        void Show(string what)
        {
            tally.text = $"{what}{(what != "" ? "\n" : "")}Space when the needle is in the lit arc   ·   {fight.Wins} of {FistFight.WinsNeeded}";
        }

        public void Tick(float dt, bool press)
        {
            if (fight == null) return;
            danny.AimPoint = other.Pos;
            other.AimPoint = danny.Pos;
            string e = press ? fight.Press() : "";
            if (e == "") e = fight.Update(dt);
            // U004: the telegraph - while the needle waits, the other man shows what is coming
            string phase = fight.Phase + ":" + fight.Index;
            if (phase != lastPhase && fight.Phase == FistFight.Phases.LeadIn)
            {
                bool his = !fight.Attacking;
                Show(his ? Pick(fight.Index, "He drops his shoulder - a right hand coming.", "He winds up. Get your guard up.", "He sets his feet. Here it comes.")
                         : Pick(fight.Index, "His guard drops. An opening.", "He's open on the left.", "He's breathing hard. Now."));
                if (his) other.Act("lean", .6f); else danny.Act("lean", .4f);
            }
            lastPhase = phase;
            switch (e)
            {
                case "hit":
                    if (fight.Attacking)
                    {
                        sounds.PlayAt("fight/punch_landed", other.Pos, -2f, 1f, 900f);
                        Show(Pick(fight.Index, "You land one!", "A hook to the jaw - he staggers.", "Right on the button!"));
                        Knock(other, danny, 7f);
                        Shake?.Invoke(2.5f);
                        Commotion?.Invoke(other.Pos, "blow");
                    }
                    else
                    {
                        bool slip = (fight.Index / 2) % 2 == 1;
                        sounds.PlayAt(sounds.Clip("fight/block") != null && !slip ? "fight/block" : "fight/punch_taken", danny.Pos, slip ? -14f : -8f, slip ? 1.5f : 1.25f, 900f);
                        Show(slip ? "You slip it - his fist finds air." : "You block him.");
                        danny.Act(slip ? "flinch" : "lean", .4f);
                        if (slip) danny.Place(danny.Pos + MapMath.FromAngle(MapMath.Angle(danny.Pos - other.Pos) + 1.4f) * 6f, danny.Facing);
                    }
                    break;
                case "miss":
                    sounds.PlayAt("fight/punch_taken", danny.Pos, -2f, 1f, 900f);
                    Show(fight.Attacking ? "He slips it - and hits back." : Pick(fight.Index, "He catches you.", "That one rattles your teeth.", "You stagger back."));
                    Knock(danny, other, 8f);
                    Shake?.Invoke(4f);
                    Commotion?.Invoke(danny.Pos, "blow");
                    break;
                case "over":
                    bool won = fight.Won;
                    FistFight.Bruise(danny.Condition, fight.Results, won, true);
                    FistFight.Bruise(other.Condition, fight.Results, won, false);
                    root.gameObject.SetActive(false);
                    fight = null;
                    // the knockdown: the loser goes down for a moment and gets up unsteady (Person.Tick)
                    var loser = won ? other : danny;
                    if (!loser.Down) { loser.Knocked = won ? 2.6f : 1.8f; sounds.PlayAt(sounds.Clip("fight/fall") != null ? "fight/fall" : "fight/punch_landed", loser.Pos, -4f, .7f, 900f); }
                    (won ? danny : other).Act("cheer", 1.2f);
                    Shake?.Invoke(5f);
                    Commotion?.Invoke(loser.Pos, won ? "won" : "lost");
                    done?.Invoke(won);
                    return;
            }
            float z0 = fight.ZoneStart, w = fight.Zone;
            zone.fillAmount = w / 360f;
            zone.rectTransform.localRotation = Quaternion.Euler(0, 0, -z0);
            zone.enabled = fight.Phase is FistFight.Phases.Running or FistFight.Phases.LeadIn;
            needle.rectTransform.localRotation = Quaternion.Euler(0, 0, -fight.Needle);
        }
    }
}
