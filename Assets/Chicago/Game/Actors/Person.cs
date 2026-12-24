using System;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// Anyone on two legs: where they are, how they are hurt, and their figure, drawn from the 3D-baked sheets
    /// (16 directions, 10 degrees from overhead, 90 % size). What they want to do comes from outside.
    /// </summary>
    public class Person
    {
        public const float Radius = 9f, Size = .9f;
        const float Texel = 91f / 128f * Size, Cycle = 96f;
        static readonly ContactFilter2D Blocks = Motion.Filter(PhysicsLayers.WorldMask | PhysicsLayers.CarsMask);

        public readonly string Id;
        public string Look { get; private set; }
        public string Appearance { get; private set; }
        /// <summary>U012: the Character Studio profile this person is (a citizen made by the player), or "".</summary>
        public string Profile { get; set; } = "";
        /// <summary>How many people this body has been.</summary>
        public int Worn { get; private set; }
        public readonly GameObject Root;
        public readonly BodyCondition Condition = new();
        public System.Random Rng { get; private set; }
        public Gun Gun;
        public Vector2 Pos, Velocity, Move, AimPoint;
        public float Facing, WalkSpeed = 108f, RunSpeed = 190f, Knocked, Alpha = 1f;
        public bool Running, Down, Seated, Touched;
        /// <summary>
        /// U005: in a furnished room. A figure there is drawn in two layers, as a body beside a table is: the legs (and all
        /// that swings out from the body) under the table tops, the trunk and the head above them.
        /// </summary>
        public bool Indoors;
        /// <summary>U006: on a flight of stairs, how much nearer the viewer (or further) than the floor he is shown on: a little larger or smaller.</summary>
        public float Rise;
        /// <summary>
        /// U004: what the body is doing besides walking, drawn over the baked frames (the baker that would make new frames
        /// needs Godot): "talk", "drink", "lean", "cheer", "slump", "flinch", "recover", "" - for GestureFor seconds, or
        /// for as long as it is set when GestureFor is below zero.
        /// </summary>
        public string Gesture = "";
        public float GestureFor;
        /// <summary>U004: a smoker lights up now and then while standing about (some people do; it is in their seed).</summary>
        public bool Smoker;
        /// <summary>Whether this one smokes, if where they are allows it (from the seed).</summary>
        public bool MightSmoke { get; private set; }
        Vector2 glanceAt;
        float glanceFor, gestureTime, build = 1f, tone = 1f, smokeIn = -1f, puff = -1f;
        SpriteRenderer ember, smoke;
        /// <summary>Out on the street: Ground knows where there is nothing to walk into.</summary>
        public bool OnPavement;
        /// <summary>Hit by a round: where, and which way it flew.</summary>
        public event Action<Person, Vector2, Vector2> ShotAt;
        public event Action<Person> Fell;
        /// <summary>U012: anybody at all has died: the city's record of bodies keeps them from here on.</summary>
        public static event Action<Person> Died;
        /// <summary>U014: what a body does that can be heard, and how hard (0 to 1).</summary>
        public enum Noise { Step, Pain, Dying, Collapse }
        public static event Action<Person, Noise, float> Heard;
        /// <summary>U012: the body lies in the city's record of the dead, which draws it; this figure stays out of sight.</summary>
        public bool Corpsed;
        /// <summary>U012: lying figures are drawn this much smaller than the sheet (the playtest found them too large).</summary>
        public const float DownScale = .85f;
        /// <summary>U012: from where a lying body's feet are (Pos) to the middle of its torso, in map pixels, against its facing.</summary>
        public const float TorsoBack = 5f + 8f * Visuals.ArtPixel * DownScale;
        /// <summary>U012: the middle of a lying body's torso, where its blood gathers and where hands go to search it.</summary>
        public static Vector2 TorsoOf(Vector2 feet, float facing) => feet - MapMath.FromAngle(facing) * TorsoBack;
        // U012: thrown off his feet: backwards along `tumbleDir`, falling, then rolling over, then lying a moment
        Vector2 tumbleDir;
        float tumbleT = -1f, tumbleFor, tumbleDist;
        public bool Tumbling => tumbleT >= 0;

        readonly Rigidbody2D body;
        readonly CircleCollider2D shape;
        readonly Transform view;
        readonly SpriteRenderer figure, shadow;
        SpriteRenderer crate, trunk;
        bool painted;
        Vector2 previous;
        float walked = -1f, stride, flash;
        int shown = int.MinValue;
        string sheet = "";
        bool active = true, solid = true;

        /// <summary>
        /// Where a figure is drawn. The street, from the ground up: what lies in it, then cars, then people on their feet.
        /// In a room: people's legs, the table tops (Room.Tops), their upper bodies.
        /// </summary>
        static readonly int LyingShade = Z.Order(Z.Actor, -3), Lying = Z.Order(Z.Actor, -2), Shade = Z.Order(Z.Actor + 1), Standing = Z.Order(Z.Actor + 1, 2),
            OverTables = Z.Order(Z.Actor + 1, 14), BeforeFront = Z.Order(Z.WallGlow, 19);
        public static readonly int TableTop = Z.Order(Z.Actor + 1, 6);

        public Person(Transform parent, string id, string look, string appearance, int seed, bool withCrate = false)
        {
            Id = id;
            Look = look;
            Appearance = appearance;
            painted = string.IsNullOrEmpty(appearance);
            Profile = Roster.ProfileOf(appearance);
            Rng = new System.Random(seed);
            Root = new GameObject(id) { layer = PhysicsLayers.People };
            Root.transform.SetParent(parent, false);
            body = Root.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            shape = Root.AddComponent<CircleCollider2D>();
            shape.radius = Radius * Map.Unit;
            Root.AddComponent<ActorLink>().Owner = this;
            view = new GameObject(id + " (view)").transform;
            view.SetParent(parent, false);
            shadow = Art.MakeSprite(view, "Shadow", Art.Whole("soft_shadow", Art.SoftShadow), new Vector2(42, 28) * Size, Shade);
            shadow.transform.localPosition = Map.ToUnity(CityView.ShadowDirection * 6f * Size, 0);
            shadow.transform.localRotation = Map.Rotation(MapMath.Angle(CityView.ShadowDirection));
            figure = Art.MakeSprite(view, "Figure", painted ? Art.Frame(look, 5, 1, 0) : Art.Frame(SheetName(""), 10, 16, 0), Vector2.one * 44f, Standing);
            if (withCrate) MakeCrate();
            Vary(seed);
            Roster.Track(this);
        }

        /// <summary>U012: the same person in another figure (the player changed how a named character looks).</summary>
        public void Restyle(string appearance)
        {
            Appearance = appearance;
            painted = string.IsNullOrEmpty(appearance);
            Profile = Roster.ProfileOf(appearance);
            shown = int.MinValue;
            sheet = "";
        }

        /// <summary>The same figure is not the same man: a little taller or shorter, a little paler or ruddier, a smoker or not, always the same for the seed.</summary>
        void Vary(int seed)
        {
            var r = new System.Random(seed ^ 0x5f3759d);
            build = .95f + (float)r.NextDouble() * .1f;
            tone = .92f + (float)r.NextDouble() * .12f;
            MightSmoke = r.NextDouble() < .3;
            Smoker = false;
            smokeIn = (float)r.NextDouble() * 20f + 4f;
            Gesture = "";
            GestureFor = glanceFor = 0;
            if (ember != null) ember.enabled = smoke.enabled = false;
        }

        /// <summary>Turns the head toward something heard or seen (only while standing still: walkers look where they go).</summary>
        public void Glance(Vector2 at, float seconds = 2.5f) { glanceAt = at; glanceFor = seconds; }

        /// <summary>A number of this body's own, for little choices about it (stable while it is worn).</summary>
        public int Seed() => Rng.GetHashCode() ^ Worn;

        public void Act(string gesture, float seconds) { Gesture = gesture; GestureFor = seconds; gestureTime = 0; }

        void MakeCrate() => crate = Art.MakeSprite(view, "Crate", Art.Whole("props/crate"), Vector2.one * 15f, Z.Order(Z.Actor + 1, 3));

        /// <summary>The same body for somebody else, unhurt.</summary>
        public void Dress(string look, string appearance, int seed, bool withCrate)
        {
            Worn++;
            Look = look;
            Appearance = appearance;
            painted = string.IsNullOrEmpty(appearance);
            Profile = Roster.ProfileOf(appearance);
            Rng = new System.Random(seed);
            shown = int.MinValue;
            sheet = "";
            Running = Seated = Indoors = false;
            figure.transform.localRotation = Quaternion.identity;
            if (withCrate && crate == null) MakeCrate();
            ShowCrate = withCrate;
            Vary(seed);
            Revive();
            Active = true;
            Roster.Track(this);
        }

        /// <summary>Nobody's for now: out of the way, and nobody listens to it any more.</summary>
        public void Undress()
        {
            Active = false;
            ShotAt = null;
            Fell = null;
        }

        public bool Active
        {
            get => active;
            set
            {
                if (active == value) return;
                active = value;
                Velocity = Move = Vector2.zero;
                view.gameObject.SetActive(value);
                SetShape();
            }
        }

        public bool Solid { set { solid = value; SetShape(); } }
        void SetShape() => shape.enabled = active && solid && !Down;

        public bool ShowCrate { set { if (crate != null) crate.enabled = value; } }
        /// <summary>U007: a crate in his arms (made the first time).</summary>
        public void Carry(bool on) { if (on && crate == null) MakeCrate(); ShowCrate = on; }
        public Vector2 DrawnPos => Vector2.Lerp(previous, Pos, Game.Between);
        public float Speed => Velocity.magnitude;

        public void Place(Vector2 p, float facing)
        {
            Pos = previous = p;
            Facing = facing;
            AimPoint = p + MapMath.FromAngle(facing) * 50f;
            Velocity = Move = Vector2.zero;
            walked = -1;
            body.position = Map.ToUnity(p);   // the Transform stays where it was made: only the body moves, and nothing reads the other
        }

        public void Tick(float dt)
        {
            previous = Pos;
            if (!active || Down) return;
            if (tumbleT >= 0) { Tumbled(dt); return; }
            if (Knocked > 0)
            {
                Knocked -= dt;
                Velocity = Vector2.zero;
                if (Knocked <= 0) Act("recover", 2.5f);   // U004: up again, unsteady for a moment
                return;
            }
            if ((AimPoint - Pos).sqrMagnitude > 4f) Facing = MapMath.Angle(AimPoint - Pos);
            if (glanceFor > 0)
            {
                glanceFor -= dt;
                if (Speed < 8f && Move == Vector2.zero && (glanceAt - Pos).sqrMagnitude > 4f) Facing = MapMath.Angle(glanceAt - Pos);
            }
            Gesturing(dt);
            Vector2 target = Vector2.ClampMagnitude(Move * Condition.SpeedFactor, 1f) * (Running ? RunSpeed : WalkSpeed);
            Velocity = Vector2.MoveTowards(Velocity, target, (target != Vector2.zero ? 900f : 1300f) * dt);
            Touched = false;
            if (solid && Velocity != Vector2.zero)
            {
                Vector2 stride = Velocity * dt;
                if (OnPavement && Ground.IsClear(Pos, stride))
                {
                    Pos += stride;
                    body.position = Map.ToUnity(Pos);
                }
                else Walk(dt);
            }
            Stride();
        }

        /// <summary>
        /// U012: pulled out and thrown: he falls back the way `away` points (his feet toward where he was pulled from), rolls over
        /// once along the ground, lies a moment and gets up (Knocked, then "recover").
        /// </summary>
        public void Tumble(Vector2 away, float distance = 34f, float seconds = 1.05f)
        {
            if (Down) return;
            tumbleDir = away.sqrMagnitude > 0 ? away.normalized : -MapMath.FromAngle(Facing);
            tumbleT = 0;
            tumbleFor = seconds;
            tumbleDist = distance;
            Facing = MapMath.Angle(-tumbleDir);
            AimPoint = Pos - tumbleDir * 50f;
            Velocity = Move = Vector2.zero;
            Running = false;
            Gesture = "";
            Heard?.Invoke(this, Noise.Pain, .6f);
            Heard?.Invoke(this, Noise.Collapse, .7f);
        }

        void Tumbled(float dt)
        {
            float was = tumbleT;
            tumbleT += dt;
            // fast at first, slowing as he rolls to a stop
            float Along(float t) { float k = Mathf.Clamp01(t / tumbleFor); return 1 - (1 - k) * (1 - k); }
            Vector2 step = tumbleDir * (tumbleDist * (Along(tumbleT) - Along(was)));
            if (step.sqrMagnitude > 0)
            {
                Motion.Cast(body, Map.ToUnity(step), Motion.Filter(PhysicsLayers.WorldMask | PhysicsLayers.CarsMask), out _, out _);
                Pos = Map.FromUnity(body.position);
            }
            Velocity = Vector2.zero;
            if (tumbleT >= tumbleFor) { tumbleT = -1f; Knocked = .8f; }
        }

        /// <summary>0 standing, to 1 when he has gone over backwards; the roll after that (radians turned about the long axis).</summary>
        internal float TumbleFall => tumbleT < 0 ? 0 : Mathf.Clamp01(tumbleT / .22f);
        internal float TumbleRoll => tumbleT < .22f ? 0 : Mathf.Clamp01((tumbleT - .22f) / (tumbleFor * .62f)) * Mathf.PI * 2f;

        void Gesturing(float dt)
        {
            if (Gesture == "") return;
            gestureTime += dt;
            if (GestureFor >= 0 && (GestureFor -= dt) <= 0) Gesture = "";
        }

        /// <summary>U006: somebody on a round that is laid out for them goes where it says (no walls to feel for).</summary>
        public void Guide(Vector2 to, float facing, float dt)
        {
            previous = Pos;
            if (!active || Down) return;
            Gesturing(dt);
            Pos = to;
            Velocity = (Pos - previous) / dt;
            Facing += Mathf.Clamp(MapMath.AngleDifference(Facing, facing), -9f * dt, 9f * dt);
            AimPoint = Pos + MapMath.FromAngle(Facing) * 50f;
            body.position = Map.ToUnity(Pos);
            Stride();
        }

        void Stride()
        {
            float step = (Pos - previous).magnitude;
            walked = Speed > 8f ? Mathf.Max(walked, 0) + step : -1f;
            if (walked >= 0 && Mathf.FloorToInt((walked + Cycle * .25f) / (Cycle * .5f)) != Mathf.FloorToInt((walked - step + Cycle * .25f) / (Cycle * .5f))) Heard?.Invoke(this, Noise.Step, Running ? 1f : Mathf.Clamp01(Speed / 160f));
            // U005: backing away from what he aims at, his feet go backwards too
            stride = walked < 0 ? 0 : stride + (Vector2.Dot(Velocity, MapMath.FromAngle(Facing)) < -.3f * Speed ? -step : step);
        }

        /// <summary>Something solid is near: out of it, then along it.</summary>
        void Walk(float dt)
        {
            Motion.Separate(body, Blocks);
            Velocity = Map.FromUnity(Motion.Slide(body, Map.ToUnity(Velocity), dt, Blocks, out Touched));
            Pos = Map.FromUnity(body.position);
        }

        /// <summary>A car has passed over or come to rest against them: step out of it.</summary>
        public void Unstick()
        {
            if (!active || Down || !solid || Knocked > 0) return;
            Motion.Separate(body, Blocks);
            Pos = Map.FromUnity(body.position);
        }

        // ------------------------------------------------------------------ harm

        public void HitByBullet(Vector2 at, Vector2 direction)
        {
            if (Down) return;
            ShotAt?.Invoke(this, at, direction);
            float side = Vector2.Dot(at - Pos, MapMath.FromAngle(Facing + Mathf.PI * .5f));
            Condition.Shoot(BodyCondition.RegionFor(side, (float)Rng.NextDouble()), (float)Rng.NextDouble());
            flash = 1f;
            Blood.Instance?.Shot(at, direction);
            if (Condition.IsFatal) Fall(); else Heard?.Invoke(this, Noise.Pain, 1f);
        }

        public void HitByCar(Vector2 velocity, float impact, Vector2 car)
        {
            if (Down) return;
            Vector2 across = MapMath.Orthogonal(velocity).normalized;
            float side = Vector2.Dot(across, Pos - car) >= 0 ? 1f : -1f;
            bool right = Vector2.Dot(MapMath.FromAngle(Facing + Mathf.PI * .5f), car - Pos) > 0;
            Condition.StruckByCar(impact, right);
            Velocity = Move = Vector2.zero;
            Vector2 thrown = across * (side * (22f + impact * .08f)) + velocity.normalized * Mathf.Min(impact * .14f, 46f);
            Motion.Cast(body, Map.ToUnity(thrown), Motion.Filter(PhysicsLayers.WorldMask), out _, out _);
            Pos = Map.FromUnity(body.position);
            Facing = MapMath.Angle(-velocity);
            flash = 1f;
            if (impact >= 150f) Blood.Instance?.RunDown(Pos, velocity);
            if (Condition.IsFatal) { Fall(); return; }
            Knocked = impact < 150f ? 1.3f : 3.2f;
            Heard?.Invoke(this, Noise.Pain, .9f);
            Heard?.Invoke(this, Noise.Collapse, Mathf.Clamp01(.55f + impact / 500f));
        }

        /// <summary>U012: a car came on too slowly to run him down: knocked aside, a bruise, a stagger.</summary>
        public void Bumped(Vector2 velocity, float impact, Vector2 car)
        {
            if (Down || tumbleT >= 0) return;
            Vector2 across = MapMath.Orthogonal(velocity).normalized;
            float side = Vector2.Dot(across, Pos - car) >= 0 ? 1f : -1f;
            Condition.Hurt(Vector2.Dot(MapMath.FromAngle(Facing + Mathf.PI * .5f), car - Pos) > 0 ? "right_leg" : "left_leg", 3 + impact * .1f);
            Motion.Cast(body, Map.ToUnity(across * side * 14f + velocity.normalized * 6f), Motion.Filter(PhysicsLayers.WorldMask), out _, out _);
            Pos = Map.FromUnity(body.position);
            Velocity = Move = Vector2.zero;
            flash = .5f;
            Knocked = Mathf.Max(Knocked, .35f + impact * .006f);
            Act("flinch", .5f);
            Heard?.Invoke(this, Noise.Pain, .45f);
        }

        /// <summary>U014: struck by a fist or a club: he says so.</summary>
        public void CryOut(float strength) => Heard?.Invoke(this, Noise.Pain, strength);
        /// <summary>U014: he goes down without dying (a knockdown).</summary>
        public void GoDown(float seconds) { Knocked = seconds; Heard?.Invoke(this, Noise.Collapse, .85f); }

        void Fall()
        {
            Down = true;
            tumbleT = -1f;
            Velocity = Move = Vector2.zero;
            SetShape();
            Blood.Instance?.Pool(TorsoOf(Pos, Facing), Facing);   // U012: under the torso
            Heard?.Invoke(this, Noise.Dying, 1f);
            Heard?.Invoke(this, Noise.Collapse, 1f);
            Fell?.Invoke(this);
            Died?.Invoke(this);
        }

        public void Revive()
        {
            Condition.HealAll();
            Knocked = flash = 0;
            tumbleT = -1f;
            Corpsed = false;
            Down = false;
            SetShape();
        }

        // ------------------------------------------------------------------ looks

        /// <summary>Draws the figure between two steps of the simulation.</summary>
        public void Draw(CityView city, CityCamera camera, LightField light)
        {
            if (!active) return;
            Vector2 p = DrawnPos;
            bool seen = Map.Grow(camera.View, 80f).Contains(p) && !(Down && Corpsed);
            if (view.gameObject.activeSelf != seen) view.gameObject.SetActive(seen);
            if (!seen) return;
            view.position = Map.ToUnity(p, -p.y * 1e-5f);   // nearer the viewer the further south they stand
            bool lying = Down || Knocked > 0 || TumbleFall >= 1f;
            if (painted) Painted();
            else Baked(lying);
            flash = Mathf.Max(0, flash - Time.deltaTime / .3f);
            Color rest = Down ? new Color(.6f, .56f, .54f) : new Color(tone, tone * .99f, tone * .97f), c = Color.Lerp(rest, new Color(1.7f, .55f, .5f), flash);
            view.localScale = Vector3.one * (build * (1f + Rise));
            if (!painted && !lying) Gestures(c);
            else if (ember != null) ember.enabled = smoke.enabled = false;
            c.a = Alpha;
            figure.color = c;
            bool aiming = sheet is "_aim" or "_tommy", apart = Indoors && !lying && !painted && !aiming;
            if (apart && trunk == null) trunk = Art.MakeSprite(view, "Trunk", figure.sprite, Vector2.one, OverTables);
            if (trunk != null) trunk.enabled = apart;
            if (apart)
            {
                if (Px)
                {
                    // U008.5: seen straight down the trunk and head are round the feet
                    var cell = Visuals.People("main");
                    trunk.sprite = Art.Trunk(SheetName(""), cell.cols, cell.rows, shown, cell.w, cell.h * .5f - cell.cy, cell.w * .19f);
                }
                else trunk.sprite = Art.Trunk("people/" + Appearance, 10, 16, shown, 80f, 2.1f, 15f);
                if (trunk.sharedMaterial != figure.sharedMaterial) trunk.sharedMaterial = figure.sharedMaterial;
                trunk.transform.SetLocalPositionAndRotation(figure.transform.localPosition, figure.transform.localRotation);
                trunk.transform.localScale = figure.transform.localScale;
                trunk.color = c;
            }
            shadow.color = new Color(1, 1, 1, .85f * Alpha);
            if (crate != null)
            {
                crate.transform.localPosition = Map.ToUnity(MapMath.FromAngle(Facing) * 9f, 0);
                crate.transform.localRotation = Map.Rotation(Facing);
            }
            bool lift = !lying && BeforeAFront(city, camera, p);
            int order = lying ? Lying : lift ? BeforeFront : Indoors && aiming ? OverTables : Standing;
            if (figure.sortingOrder != order)
            {
                figure.sortingOrder = order;
                shadow.sortingOrder = lying ? LyingShade : Shade;
            }
            light.Keep(p + new Vector2(0, lying ? 0 : -16f * Size), new Vector2(36, 50) * Size, 0, .38f * Alpha);
        }

        /// <summary>U004: gestures and smoking over the baked frames - a sway, a tilt, a hop, a slump; an ember and its smoke.</summary>
        void Gestures(Color c)
        {
            float t = gestureTime, tilt = 0, lift = 0, scale = build * (1f + Rise);
            switch (Gesture)
            {
                case "talk": tilt = Mathf.Sin(t * 5.3f) * 3.5f + Mathf.Sin(t * 1.7f) * 2f; lift = Mathf.Abs(Mathf.Sin(t * 3.1f)) * .8f; break;
                case "drink": tilt = Mathf.Sin(t * 1.2f) > .55f ? -9f : 0; break;
                case "lean": tilt = 7f; break;
                // U006: at a typewriter, at a machine, with a broom, at the keys
                case "type": tilt = Mathf.Sin(t * 13f) * 1.2f; lift = Mathf.Sin(t * 1.1f) > -.5f ? Mathf.Abs(Mathf.Sin(t * 17f)) * .6f : 0; break;
                case "work": tilt = Mathf.Sin(t * 2.3f) * 7f; lift = Mathf.Abs(Mathf.Sin(t * 2.3f)) * 1.2f; break;
                case "sweep": tilt = Mathf.Sin(t * 3f) * 9f; break;
                case "play": tilt = Mathf.Sin(t * 1.9f) * 5f; lift = Mathf.Abs(Mathf.Sin(t * 3.8f)) * .5f; break;
                // U010.5: a band at work
                case "keys": tilt = Mathf.Sin(t * 2.2f) * 3.5f + Mathf.Sin(t * 8.8f) * 1.5f; lift = Mathf.Abs(Mathf.Sin(t * 8.8f)) * .7f; break;
                case "drum": tilt = Mathf.Sin(t * 8.8f) * 6f; lift = Mathf.Abs(Mathf.Sin(t * 8.8f)) * 1.1f; break;
                case "pluck": tilt = Mathf.Sin(t * 4.4f) * 4.5f; lift = Mathf.Abs(Mathf.Sin(t * 4.4f)) * .6f; break;
                case "blow": tilt = Mathf.Sin(t * 2.2f) * 4f; lift = Mathf.Abs(Mathf.Sin(t * 4.4f)) * .5f; break;
                case "solo": tilt = Mathf.Sin(t * 2.2f) * 9f; lift = 1.5f + Mathf.Abs(Mathf.Sin(t * 4.4f)) * 1.6f; scale *= 1.03f; break;
                case "sing": tilt = Mathf.Sin(t * 1.1f) * 6f; lift = Mathf.Abs(Mathf.Sin(t * 2.2f)) * .8f; break;
                case "dance": tilt = Mathf.Sin(t * 4.2f) * 6f; lift = Mathf.Abs(Mathf.Sin(t * 4.2f)) * 1.6f; break;
                case "cheer": lift = Mathf.Abs(Mathf.Sin(t * 9f)) * 3.5f * Mathf.Clamp01(1.5f - t * .5f); scale *= 1.03f; break;
                case "slump": tilt = -4f; scale *= .96f; break;
                case "flinch": tilt = Mathf.Sin(t * 40f) * 6f * Mathf.Clamp01(1 - t * 2.5f); break;
                case "recover": tilt = Mathf.Sin(t * 2f) * 5f * Mathf.Clamp01(1 - t * .4f); scale *= .97f + .03f * Mathf.Clamp01(t * .5f); break;
            }
            view.localScale = new Vector3(scale, scale, scale);
            if (tilt != 0 || lift != 0)
            {
                figure.transform.localRotation = Quaternion.Euler(0, 0, tilt);
                figure.transform.localPosition += Map.ToUnity(new Vector2(0, -lift), 0);
            }
            // a cigarette: standing about, now and then, a smoker lights up; the ember glows on the draw, the smoke drifts off
            if (!Smoker) return;
            bool still = Speed < 8f && !Running && (Gun == null || !Gun.IsDrawn);
            if (still) smokeIn -= Time.deltaTime; else smokeIn = Mathf.Max(smokeIn, 3f);
            if (smokeIn <= 0 && puff < 0) { puff = 0; smokeIn = 14f + (float)Rng.NextDouble() * 16f; }
            if (ember == null)
            {
                ember = Art.MakeSprite(view, "Ember", Art.Whole("soft_dot", Art.SoftDot), new Vector2(3.4f, 3.4f), Z.Order(Z.Actor + 1, 15));
                smoke = Art.MakeSprite(view, "Smoke", Art.Whole("soft_dot", Art.SoftDot), new Vector2(10, 10), Z.Order(Z.Actor + 1, 16));
            }
            bool on = puff >= 0 && still;
            ember.enabled = smoke.enabled = on;
            if (!on) { if (!still) puff = -1f; return; }
            puff += Time.deltaTime;
            Vector2 hand = MapMath.FromAngle(Facing) * 7f + MapMath.FromAngle(Facing + 1.4f) * 5f + new Vector2(0, -12f);
            float draw = Mathf.Clamp01(Mathf.Sin(puff * 1.3f) * 2f - .8f);
            ember.transform.localPosition = Map.ToUnity(hand, 0);
            ember.color = new Color(1f, .45f + draw * .3f, .15f, (.55f + draw * .45f) * c.a);
            float drift = (puff * .55f) % 1f;
            smoke.transform.localPosition = Map.ToUnity(hand + new Vector2(drift * 6f, -drift * 16f), 0);
            smoke.transform.localScale = Vector3.one * (.6f + drift * 1.4f);
            smoke.color = new Color(.82f, .82f, .86f, .32f * (1 - drift) * c.a);
            if (puff > 9f) puff = -1f;
        }

        void Painted()
        {
            int frame = walked >= 0 ? 1 + (int)(walked / 24f) % 4 : 0;
            if (frame != shown) { figure.sprite = Art.Frame(Look, 5, 1, shown = frame); figure.sharedMaterial = Art.SpriteMaterial(figure.sprite); }
            figure.transform.localRotation = Map.Rotation(Facing);
        }

        /// <summary>U008.5: drawn from the lab's pixel sheets (seen straight down), where this figure has them; else the painted ones.</summary>
        bool Px => Visuals.Pixel && Art.HasFigure(Appearance);
        string SheetName(string want) => (Px ? "px/people/" : "people/") + Appearance + want;
        bool HasSheet(string want) => Px ? Art.HasFigure(Appearance, want.Substring(1)) : Art.Has("people/" + Appearance + want);

        void Baked(bool lying)
        {
            string want = lying ? "_down" : Gun != null && Gun.IsDrawn && Gun.Rules.automatic && HasSheet("_tommy") ? "_tommy"
                : Gun != null && Gun.IsDrawn && HasSheet("_aim") ? "_aim" : "";
            bool aiming = want is "_aim" or "_tommy";
            int cols = want == "_down" ? 1 : aiming ? 9 : 10, frame = 0;
            if (!lying)
            {
                int col = walked >= 0 ? 1 + (Mathf.FloorToInt(stride / (Cycle * (Running ? 1.45f : 1f)) * 8f) % 8 + 8) % 8 : Seated && want == "" ? 9 : 0;
                int d = ((Mathf.RoundToInt(Facing / (Mathf.PI / 8f)) % 16) + 16) % 16;
                frame = d * cols + col;
            }
            bool px = Px;
            var cell = px ? Visuals.People(want == "" ? "main" : want.Substring(1)) : null;
            if (frame != shown || want != sheet)
            {
                bool anew = want != sheet || shown == int.MinValue;
                figure.sprite = px ? Art.Frame(SheetName(want), cell.cols, cell.rows, frame) : Art.Frame("people/" + Appearance + want, cols, lying ? 1 : 16, frame);
                if (anew)
                {
                    figure.sharedMaterial = Art.SpriteMaterial(figure.sprite);
                    Art.Scale(figure, (px ? new Vector2(cell.w, cell.h) * Visuals.ArtPixel : Vector2.one * ((want == "" ? 80f : aiming ? 96f : 128f) * Texel)) * (lying ? DownScale : 1f));
                }
                shown = frame;
                sheet = want;
            }
            figure.transform.localRotation = lying ? Map.Rotation(Facing - Mathf.PI * .5f) : Quaternion.identity;
            if (!lying && tumbleT >= 0)
            {
                // U012: going over backwards: the standing figure tips away from his feet and shortens as it falls
                float k = TumbleFall;
                figure.transform.localRotation = Quaternion.Euler(0, 0, Vector2.SignedAngle(Vector2.up, Map.ToUnity(-tumbleDir)) * k * .35f);
            }
            if (lying && tumbleT >= 0 && px)
            {
                // U012: a roll is the body seen turning over about its length: narrower, then its other side
                float roll = Mathf.Cos(TumbleRoll);
                Art.Scale(figure, new Vector2(cell.w, cell.h) * Visuals.ArtPixel * DownScale);
                var sc = figure.transform.localScale;
                figure.transform.localScale = new Vector3(sc.x * (roll < 0 ? -1 : 1) * Mathf.Max(.3f, Mathf.Abs(roll)), sc.y, sc.z);
            }
            Vector2 at;
            if (px)
            {
                // the sheet puts the feet (lying: the body's middle) at cx, cy of the cell; the sprite turns about the cell's middle
                Vector2 off = new Vector2(cell.w * .5f - cell.cx, cell.h * .5f - cell.cy) * Visuals.ArtPixel * (lying ? DownScale : 1f);
                at = lying ? MapMath.Rotate(off, Facing - Mathf.PI * .5f) + MapMath.FromAngle(Facing) * -5f : off;
            }
            else
            {
                float up = want == "" ? -6.92f : aiming ? -17.92f : 0;
                at = lying ? MapMath.FromAngle(Facing) * -5f : new Vector2(0, up * Texel);
            }
            figure.transform.localPosition = Map.ToUnity(at, 0);
        }

        /// <summary>Close under a wall that faces the viewer, the head would vanish behind it: draw them before it.</summary>
        static bool BeforeAFront(CityView city, CityCamera camera, Vector2 feet)
        {
            if (feet.y > camera.Eye.y || !Ground.ByAFront(feet)) return false;
            foreach (var b in city.Data.buildings)
            {
                float gap = feet.y - b.rect.yMax;
                if (gap >= -1f && gap < 26f && feet.x > b.rect.xMin - 14f && feet.x < b.rect.xMax + 14f) return true;
            }
            return false;
        }

        /// <summary>People in a room nobody looks into are there, but not drawn.</summary>
        public void Show(bool on) { if (!on && view.gameObject.activeSelf) view.gameObject.SetActive(false); }

        public void Destroy()
        {
            UnityEngine.Object.Destroy(Root);
            UnityEngine.Object.Destroy(view.gameObject);
        }
    }
}
