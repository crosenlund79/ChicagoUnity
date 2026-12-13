using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// Moves kinematic bodies the way the original did: exactly where the rules say, stopped by what is solid.
    /// Unity's 2D physics does the shape casts; nothing is left to the solver, so driving stays predictable.
    /// </summary>
    public static class Motion
    {
        const float Skin = .004f;
        static readonly RaycastHit2D[] hits = new RaycastHit2D[16];
        static readonly Collider2D[] overlaps = new Collider2D[16];

        public static ContactFilter2D Filter(int mask) => new() { useLayerMask = true, layerMask = mask, useTriggers = false };

        /// <summary>Pushes a body out of whatever it overlaps.</summary>
        public static void Separate(Rigidbody2D body, ContactFilter2D filter, System.Func<Collider2D, bool> ignore = null)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                int n = body.Overlap(filter, overlaps);
                bool moved = false;
                for (int i = 0; i < n; i++)
                {
                    if (ignore != null && ignore(overlaps[i])) continue;
                    var d = body.Distance(overlaps[i]);
                    if (!d.isValid || !d.isOverlapped) continue;
                    Vector2 push = d.pointB - d.pointA;
                    body.position += push + push.normalized * Skin;
                    moved = true;
                }
                if (!moved) return;
            }
        }

        /// <summary>Moves up to the first thing in the way. Returns false when the way was clear.</summary>
        public static bool Cast(Rigidbody2D body, Vector2 motion, ContactFilter2D filter, out RaycastHit2D hit, out Vector2 left, System.Func<Collider2D, bool> ignore = null)
        {
            hit = default;
            left = Vector2.zero;
            float length = motion.magnitude;
            if (length < 1e-6f) return false;
            Vector2 dir = motion / length;
            int n = body.Cast(dir, filter, hits, length + Skin);
            float best = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                if (hits[i].distance >= best || Vector2.Dot(hits[i].normal, dir) > -1e-3f) continue;
                if (ignore != null && ignore(hits[i].collider)) continue;
                best = hits[i].distance;
                hit = hits[i];
            }
            if (best == float.MaxValue)
            {
                body.position += motion;
                return false;
            }
            float go = Mathf.Max(0, best - Skin);
            body.position += dir * go;
            left = dir * Mathf.Max(0, length - go);
            return true;
        }

        /// <summary>Walks and slides along walls; returns the velocity that was left.</summary>
        public static Vector2 Slide(Rigidbody2D body, Vector2 velocity, float dt, ContactFilter2D filter, out bool touched)
        {
            touched = false;
            Vector2 motion = velocity * dt;
            for (int i = 0; i < 4; i++)
            {
                if (!Cast(body, motion, filter, out var hit, out var left)) break;
                touched = true;
                motion = left - hit.normal * Vector2.Dot(left, hit.normal);
                float into = Vector2.Dot(velocity, hit.normal);
                if (into < 0) velocity -= hit.normal * into;
                if (motion.sqrMagnitude < 1e-8f) break;
            }
            return velocity;
        }
    }
}
