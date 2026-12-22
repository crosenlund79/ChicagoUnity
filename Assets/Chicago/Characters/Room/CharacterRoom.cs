using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Chicago.Characters.Room
{
    public enum RoomLight { Neutral, NightStreet, WarmRoom }

    /// <summary>
    /// MC001's testing room: the characters of the catalogue, one at a time or side by side, under three lights, to be turned,
    /// looked at from any height and dressed. A scene of its own: it starts nothing of the game and touches no save.
    /// </summary>
    public class CharacterRoom : MonoBehaviour
    {
        public WardrobeCatalog catalog;
        public Camera eye;
        [Tooltip("Who stands in the room, by id, in this order")]
        public string[] cast = { "mercer", "rourke", "man", "woman", "bird" };

        /// <summary>How far the soles are below the figure's own zero (the baker's figures stand a little into the ground).</summary>
        public const float Soles = .046f;

        public readonly List<ModularCharacter> People = new();
        public int Selected { get; private set; }
        public ModularCharacter Who => People[Selected];
        public bool LineUp { get; private set; }
        public RoomLight Light { get; private set; }
        public Movement Movement { get; private set; } = Movement.Idle;
        public float Turn, Zoom = 3.3f, Height = 12;
        public PixelFigure Pixels { get; private set; }
        /// <summary>The part of the screen the figure has, left and right edge (0 to 1).</summary>
        public Vector2 View = new(0, 1);
        /// <summary>How much of its height the controls below have.</summary>
        public float Below;
        public event System.Action Switched;

        readonly List<GameObject> chairs = new();
        Material floor, wood, shadow;
        bool dragging;
        MaterialPropertyBlock through;
        static readonly int Through = Shader.PropertyToID("_Through");
        Vector4 toLight;

        static readonly int KeyDir = Shader.PropertyToID("_CharKeyDir"), Key = Shader.PropertyToID("_CharKey"), FillDir = Shader.PropertyToID("_CharFillDir"), Fill = Shader.PropertyToID("_CharFill"),
            Ambient = Shader.PropertyToID("_CharAmbient"), LampAt = Shader.PropertyToID("_CharLampAt"), Lamp = Shader.PropertyToID("_CharLamp"), Shadow = Shader.PropertyToID("_CharShadow"),
            BaseColour = Shader.PropertyToID("_BaseColor"), Surface = Shader.PropertyToID("_Surface");

        void Awake()
        {
            // the game's noir picture is for the city: no camera here gets it
            RenderPipelineManager.beginCameraRendering += Plain;
            Application.targetFrameRate = 60;
            if (!Art.Ready) Art.Load();   // the game's own pictures: the shipped sheets to compare with (U012: already read when the game opens the studio)
            Pixels = new PixelFigure(catalog);
            floor = Make("2f3034", .95f);
            wood = Make("5a3c24", .6f);
            shadow = new Material(catalog.shadowShader);
            var ground = new GameObject("Floor");
            ground.transform.SetParent(transform, false);
            ground.AddComponent<MeshFilter>().sharedMesh = Solid.Cyl(9, 9, .01f, 120);
            ground.AddComponent<MeshRenderer>().sharedMaterial = floor;
            ground.transform.position = new Vector3(0, -.005f, 0);
            foreach (string id in cast)
            {
                var who = catalog.Character(id);
                if (who == null)
                {
                    Debug.LogError($"[Characters] the room wants \"{id}\", who is not in the catalogue");
                    continue;
                }
                var go = new GameObject(who.Title);
                go.transform.SetParent(transform, false);
                var c = go.AddComponent<ModularCharacter>();
                c.Setup(catalog, who);
                c.Changed += Pixels.Forget;
                go.AddComponent<FigureMotion>();
                People.Add(c);
                chairs.Add(Chair(go.transform, who.height));
            }
            SetLight(RoomLight.Neutral);
            Select(0);
        }

        void Start() => Begin();

        /// <summary>Everybody is there: the controls.</summary>
        protected virtual void Begin()
        {
            gameObject.AddComponent<RoomUi>().Make(this);
            RoomChecks.StartIfAsked<RoomChecks>(this);
        }

        void OnDestroy()
        {
            RenderPipelineManager.beginCameraRendering -= Plain;
            Pixels?.Dispose();
        }

        static void Plain(ScriptableRenderContext _, Camera c) => NoirFeature.Without = c;

        Material Make(string hex, float rough)
        {
            var m = new Material(catalog.characterShader);
            m.SetColor(BaseColour, UiKit.Hex(hex));
            m.SetVector(Surface, new Vector4(rough, 0, 0, 0));
            return m;
        }

        GameObject Chair(Transform of, float size)
        {
            var chair = new GameObject("Chair");
            chair.transform.SetParent(of, false);
            chair.transform.localScale = Vector3.one * size;
            void Piece(Mesh mesh, Vector3 at, float tilt = 0)
            {
                var go = new GameObject("piece");
                go.transform.SetParent(chair.transform, false);
                go.transform.SetLocalPositionAndRotation(at, Quaternion.Euler(tilt, 0, 0));
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = wood;
            }
            const float seat = .4f;
            Piece(Solid.Box(.44f, .035f, .42f), new Vector3(0, seat, .02f));
            foreach (int x in new[] { -1, 1 })
            {
                Piece(Solid.Cyl(.018f, .014f, seat + Soles), new Vector3(.19f * x, (seat - Soles) * .5f, .2f));
                Piece(Solid.Cyl(.018f, .014f, seat + Soles), new Vector3(.19f * x, (seat - Soles) * .5f, -.17f));
                Piece(Solid.Cyl(.015f, .018f, .5f), new Vector3(.19f * x, seat + .25f, -.235f), -8);
            }
            Piece(Solid.Box(.4f, .09f, .02f), new Vector3(0, seat + .43f, -.262f), -8);
            Piece(Solid.Box(.4f, .05f, .02f), new Vector3(0, seat + .26f, -.236f), -8);
            chair.SetActive(false);
            return chair;
        }

        // ------------------------------------------------------------------ what the controls do

        public void Select(int i)
        {
            Selected = Mathf.Clamp(i, 0, People.Count - 1);
            LineUp = false;
            Pixels.Forget();
            Place();
            Switched?.Invoke();
        }

        public void ShowAll(bool on)
        {
            LineUp = on;
            Place();
            Switched?.Invoke();
        }

        void Place()
        {
            for (int i = 0; i < People.Count; i++)
            {
                People[i].gameObject.SetActive(LineUp || i == Selected);
                People[i].transform.position = new Vector3(LineUp ? (People.Count - 1 - 2 * i) * .52f : 0, Soles * People[i].Definition.height, 0);
            }
            Play(Movement);
            Face();
        }

        public void Play(Movement m)
        {
            Movement = m;
            for (int i = 0; i < People.Count; i++)
            {
                if (People[i].TryGetComponent(out FigureMotion f)) f.motion = m;
                chairs[i].SetActive(FigureMotion.UsesChair(m));
            }
            if (m != Movement.Turning) Face();
        }

        public bool Paused
        {
            get => Who.GetComponent<FigureMotion>().paused;
            set { foreach (var p in People) p.GetComponent<FigureMotion>().paused = value; }
        }

        /// <summary>Turns everybody to the angle asked for; 0 looks at the camera.</summary>
        public void Face()
        {
            foreach (var p in People) p.transform.rotation = Quaternion.Euler(0, Turn, 0);
        }

        public void SetLight(RoomLight l)
        {
            Light = l;
            void Set(Vector3 keyDir, Color key, Color fill, Color ambient, Vector3 lampAt, Color lamp, float fall, Vector3 shadeFrom, string ground, string back, float dark)
            {
                Shader.SetGlobalVector(KeyDir, keyDir.normalized);
                Shader.SetGlobalVector(Key, key);
                Shader.SetGlobalVector(FillDir, new Vector3(.8f, .6f, -.9f).normalized);
                Shader.SetGlobalVector(Fill, fill);
                Shader.SetGlobalVector(Ambient, ambient);
                Shader.SetGlobalVector(LampAt, new Vector4(lampAt.x, lampAt.y, lampAt.z, fall));
                Shader.SetGlobalVector(Lamp, lamp);
                toLight = shadeFrom.normalized;
                Shader.SetGlobalVector(Shadow, toLight);
                floor.SetColor(BaseColour, UiKit.Hex(ground));
                shadow.SetColor(BaseColour, UiKit.Hex(ground));
                shadow.SetVector(Surface, floor.GetVector(Surface));
                eye.backgroundColor = UiKit.Hex(back);
                shadow.SetFloat("_Dark", dark);
            }
            switch (l)
            {
                case RoomLight.Neutral:
                    Set(new Vector3(-.55f, 1.1f, .95f), new Color(1.35f, 1.33f, 1.3f), new Color(.22f, .24f, .28f), new Color(.36f, .37f, .4f), default, Color.black, 1,
                        new Vector3(-.5f, 1.5f, .6f), "6a6c70", "7c7f84", .35f);
                    break;
                case RoomLight.NightStreet:
                    // a street lamp up on the left, a blue night round it
                    Set(new Vector3(.5f, 1.2f, -.4f), new Color(.05f, .08f, .16f), new Color(.03f, .04f, .08f), new Color(.035f, .045f, .08f), new Vector3(1.5f, 3.3f, 1.3f), new Color(5.3f, 4.1f, 2.4f), .22f,
                        new Vector3(1.5f, 3.1f, 1.3f), "34353a", "07080d", .6f);
                    break;
                case RoomLight.WarmRoom:
                    Set(new Vector3(-.3f, 1.3f, .8f), new Color(.62f, .44f, .24f), new Color(.2f, .11f, .05f), new Color(.17f, .115f, .07f), new Vector3(-1.1f, 2.1f, 1.2f), new Color(2.1f, 1.35f, .6f), .35f,
                        new Vector3(-.8f, 1.7f, .9f), "5a3a26", "1c120c", .5f);
                    break;
            }
        }

        // ------------------------------------------------------------------ each frame

        protected virtual void Update()
        {
            var mouse = Mouse.current;
            if (mouse != null && EventSystem.current != null)
            {
                bool over = EventSystem.current.IsPointerOverGameObject();
                if (mouse.leftButton.wasPressedThisFrame) dragging = !over;
                if (!mouse.leftButton.isPressed) dragging = false;
                if (dragging)
                {
                    Vector2 d = mouse.delta.ReadValue();
                    Turn = Mathf.Repeat(Turn - d.x * .5f + 180, 360) - 180;
                    Height = Mathf.Clamp(Height - d.y * .3f, -8, 90);
                    Face();
                }
                if (!over) Zoom = Mathf.Clamp(Zoom * Mathf.Pow(.9f, Mathf.Clamp(mouse.scroll.ReadValue().y, -3, 3)), .8f, 9);
            }
            var keys = Keyboard.current;
            var on = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            bool typing = on != null && on.GetComponent<UnityEngine.UI.InputField>() != null;
            if (keys != null && !typing) Keys(keys);
        }

        protected virtual void Keys(Keyboard keys)
        {
            for (int i = 0; i < People.Count && i < 5; i++)
                if (keys[Key0 + i].wasPressedThisFrame) Select(i);
            if (keys.spaceKey.wasPressedThisFrame) Paused = !Paused;
            if (keys.rKey.wasPressedThisFrame) Who.ResetAppearance();
        }

        const UnityEngine.InputSystem.Key Key0 = UnityEngine.InputSystem.Key.Digit1;

        void LateUpdate()
        {
            Aim();
            Shadows();
        }

        /// <summary>How high the camera looks, for somebody one metre eighty: nearer ones look at the face.</summary>
        protected virtual float Middle(float near) => Mathf.Lerp(.93f, 1.5f, near);

        /// <summary>The camera: round the middle of the figure.</summary>
        public void Aim()
        {
            float tall = Who.Definition.height, near = Mathf.InverseLerp(2.6f, 1f, Zoom) * (1 - Mathf.InverseLerp(60, 88, Height));
            var at = new Vector3(0, Middle(near) * tall, 0);
            float far = LineUp ? Zoom * 1.35f : Zoom;
            eye.transform.rotation = Quaternion.Euler(Height, 180, 0);
            eye.transform.position = at - eye.transform.forward * far;
            eye.rect = new Rect(View.x, Below, Mathf.Max(.05f, View.y - View.x), 1 - Below);
        }

        public void Shadows()
        {
            var how = new RenderParams(shadow) { camera = eye, worldBounds = new Bounds(Vector3.up, Vector3.one * 12) };
            foreach (var who in People)
            {
                if (!who.gameObject.activeInHierarchy) continue;
                foreach (var p in who.Visible())
                    if (p.Renderer is MeshRenderer)
                    {
                        // thin cloth throws a thin shadow
                        how.matProps = null;
                        if (p.Cloth.Sheer)
                        {
                            (through ??= new MaterialPropertyBlock()).SetFloat(Through, 1 - p.Cloth.Alpha * (p.Cloth.Texture == "lace" ? .7f : 1));
                            how.matProps = through;
                        }
                        for (int s = 0; s < p.Mesh.subMeshCount; s++) Graphics.RenderMesh(how, p.Mesh, s, p.Renderer.transform.localToWorldMatrix);
                    }
            }
            how.matProps = null;
            for (int i = 0; i < chairs.Count; i++)
                if (chairs[i].activeInHierarchy)
                    foreach (var f in chairs[i].GetComponentsInChildren<MeshFilter>()) Graphics.RenderMesh(how, f.sharedMesh, 0, f.transform.localToWorldMatrix);
        }
    }
}
