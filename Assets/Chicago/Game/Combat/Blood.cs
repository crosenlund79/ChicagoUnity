using System.Collections.Generic;
using Chicago.Simulation;
using UnityEngine;

namespace Chicago
{
    /// <summary>Marks on the ground; the noir grade lets their red through.</summary>
    public class Blood
    {
        class Mark { public SpriteRenderer Sprite; public Vector2 Pos, Size; public float Grow, Alpha; }

        const int Most = 60;
        public static Blood Instance { get; private set; }
        readonly Transform root;
        readonly List<Mark> marks = new();
        readonly System.Random rng = new(1932019);

        public Blood(Transform parent)
        {
            root = new GameObject("Blood").transform;
            root.SetParent(parent, false);
            Instance = this;
        }

        float R(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());

        public void Shot(Vector2 at, Vector2 direction)
        {
            Vector2 d = direction.normalized;
            Add(rng.Next(5), at + d * R(10, 22), MapMath.Angle(d), new Vector2(46, 30) * R(.8f, 1.25f), .95f);
            if (R(0, 1) < .6f)
                Add(rng.Next(5), at + d * R(26, 44) + MapMath.Orthogonal(d) * R(-8, 8), MapMath.Angle(d) + R(-.5f, .5f), new Vector2(18, 12) * R(.8f, 1.3f), .85f);
        }

        public void RunDown(Vector2 at, Vector2 along) => Add(rng.Next(5), at + along.normalized * 8f, MapMath.Angle(along), new Vector2(60, 22), .85f);

        /// <summary>U012: a pool spreading from the middle of a lying body's torso (Person.TorsoOf), not from its feet.</summary>
        public void Pool(Vector2 torso, float facing)
        {
            LastPool = torso;
            Add(5 + rng.Next(3), torso, facing + Mathf.PI * .5f, new Vector2(24, 17), .92f).Grow = 8f;
        }

        /// <summary>U012: where the last pool was put (for the smoke checks).</summary>
        public Vector2 LastPool { get; private set; }

        Mark Add(int kind, Vector2 at, float rot, Vector2 size, float alpha)
        {
            var s = Art.MakeSprite(root, "Mark", Art.Whole("splat" + kind, Art.Splat(kind)), size, Z.Order(Z.Decal + 3));
            s.transform.localPosition = Map.ToUnity(at, 0);
            s.transform.localRotation = Map.Rotation(rot);
            s.color = new Color(1, 1, 1, alpha);
            var m = new Mark { Sprite = s, Pos = at, Size = size, Alpha = alpha };
            marks.Add(m);
            if (marks.Count > Most) { Object.Destroy(marks[0].Sprite.gameObject); marks.RemoveAt(0); }
            return m;
        }

        public void Draw(LightField light, float dt)
        {
            foreach (var m in marks)
            {
                if (m.Grow > 0)
                {
                    m.Grow = Mathf.Max(0, m.Grow - dt);
                    m.Size = new Vector2(24, 17) * (1f + Mathf.Sin((1f - m.Grow / 8f) * Mathf.PI * .5f));
                    Art.Scale(m.Sprite, m.Size);
                }
                light.KeepRed(m.Pos, Mathf.Max(m.Size.x, m.Size.y) * .8f, m.Alpha);
            }
        }

        public void Clear()
        {
            foreach (var m in marks) Object.Destroy(m.Sprite.gameObject);
            marks.Clear();
        }
    }
}
