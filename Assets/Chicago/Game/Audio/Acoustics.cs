using System;
using System.Collections.Generic;
using UnityEngine;

namespace Chicago
{
    /// <summary>
    /// U014: the city as sound has it. The game is drawn flat, a map seen from above; sound needs a world with walls, floors and
    /// heights in metres. So everything that is heard has a second place, here: map east is x, up is y, map north is z (the ear
    /// faces the top of the screen, so what is on the left of the picture is heard on the left). Out of it Steam Audio makes what
    /// is in the way (a building, a partition, a floor), what comes through it, and the reverb of the place round the ear.
    ///
    /// Buildings are closed boxes of brick as high as they stand; every room is a box of its own inside, on its floor, open where
    /// its inner doors and arches are; the rooms under the street lie where the game keeps them (Below.Offset). All of it is one
    /// static mesh of a few thousand triangles, made once.
    /// </summary>
    public static class Acoustics
    {
        /// <summary>A quarter of a foot to a map pixel; a floor to every storey.</summary>
        public const float Metre = .0762f, Storey = 3.35f;

        /// <summary>What walls are made of: how much they swallow and how much they let through, low, middle and high.</summary>
        enum Of { Brick, Street, Plaster, Boards, Carpet, Tile, Stone, Shed }

        // What comes through is more than a real wall lets through: it stands for what bends round corners and through windows,
        // which costs too much to trace for every sound.
        // Plaster swallows more than plaster does: it stands for the furniture, curtains and people of the room as well.
        static readonly SteamAudio.Material[] Materials =
        {
            Made(.04f, .05f, .07f, .35f, .24f, .085f, .03f), Made(.04f, .05f, .07f, .15f, .1f, .03f, .01f), Made(.24f, .3f, .34f, .3f, .3f, .14f, .06f), Made(.28f, .2f, .16f, .2f, .3f, .14f, .06f),
            Made(.2f, .42f, .6f, .1f, .25f, .1f, .04f), Made(.02f, .03f, .04f, .08f, .22f, .08f, .03f), Made(.03f, .04f, .06f, .25f, .14f, .04f, .015f), Made(.09f, .08f, .08f, .3f, .3f, .14f, .06f)
        };

        static SteamAudio.Material Made(float low, float mid, float high, float scatter, float throughLow, float throughMid, float throughHigh) => new()
        {
            absorptionLow = low, absorptionMid = mid, absorptionHigh = high, scattering = scatter, transmissionLow = throughLow, transmissionMid = throughMid, transmissionHigh = throughHigh
        };

        public static Vector3 At(Vector2 p, float height) => new(p.x * Metre, height, -p.y * Metre);
        public static Vector2 Back(Vector3 v) => new(v.x / Metre, -v.z / Metre);

        /// <summary>Steam Audio is running (its libraries loaded); without it the game plays on in plain stereo.</summary>
        public static bool Running
        {
            get { try { return SteamAudio.SteamAudioManager.Simulator != null; } catch (Exception) { return false; } }
        }

        /// <summary>Triangles in the mesh, or 0 while there is none.</summary>
        public static int Triangles { get; private set; }

        static SteamAudio.StaticMesh mesh;

        class Builder
        {
            public readonly List<SteamAudio.Vector3> Points = new();
            public readonly List<SteamAudio.Triangle> Faces = new();
            public readonly List<int> Kinds = new();

            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Of of)
            {
                int n = Points.Count;
                foreach (var v in new[] { a, b, c, d }) Points.Add(new SteamAudio.Vector3 { x = v.x, y = v.y, z = -v.z });   // its z runs the other way
                Faces.Add(new SteamAudio.Triangle { index0 = n, index1 = n + 1, index2 = n + 2 });
                Faces.Add(new SteamAudio.Triangle { index0 = n, index1 = n + 2, index2 = n + 3 });
                Kinds.Add((int)of);
                Kinds.Add((int)of);
            }

            public void Flat(Rect r, float y, Of of) => Quad(At(r.min, y), At(new Vector2(r.xMax, r.yMin), y), At(r.max, y), At(new Vector2(r.xMin, r.yMax), y), of);
            public void Wall(Vector2 a, Vector2 b, float from, float to, Of of) { if ((a - b).sqrMagnitude > 1f) Quad(At(a, from), At(b, from), At(b, to), At(a, to), of); }

            /// <summary>One side of a room, with gaps where one walks through.</summary>
            public void Side(InteriorData room, Rect r, Vector2 side, float from, float to, Of of)
            {
                bool flat = side.y != 0;   // the wall runs along x
                float at = flat ? (side.y > 0 ? r.yMax : r.yMin) : side.x > 0 ? r.xMax : r.xMin, lo = flat ? r.xMin : r.yMin, hi = flat ? r.xMax : r.yMax;
                var gaps = new List<Vector2>();
                foreach (var d in room.doors ?? Array.Empty<DoorData>())
                    if ((d.inner || d.arch) && Vector2.Dot(d.side, side) > .5f) gaps.Add(new Vector2(d.at - d.width * .5f, d.at + d.width * .5f));
                gaps.Sort((x, y) => x.x.CompareTo(y.x));
                foreach (var g in gaps) { if (g.x > lo) Piece(lo, Mathf.Min(g.x, hi)); lo = Mathf.Max(lo, g.y); }
                if (lo < hi) Piece(lo, hi);
                void Piece(float a, float b) => Wall(flat ? new Vector2(a, at) : new Vector2(at, a), flat ? new Vector2(b, at) : new Vector2(at, b), from, to, of);
            }
        }

        static (Of floor, Of walls) Finish(InteriorData r)
        {
            string floor = r.floor ?? "", bed = r.sound ?? "";
            if (Below.Is(r.building) || bed is "sewer" or "tunnel" or "vault") return (Of.Stone, bed is "platform" or "mezzanine" ? Of.Tile : Of.Stone);
            if (bed is "warehouse" or "press") return (Of.Stone, Of.Shed);
            if (r.level < 0) return (Of.Stone, Of.Stone);
            return (floor.Contains("carpet") || floor.Contains("gaming") ? Of.Carpet : floor.Contains("tile") || floor.Contains("marble") ? Of.Tile : floor.Contains("concrete") || floor.Contains("brick") ? Of.Stone : Of.Boards, Of.Plaster);
        }

        /// <summary>
        /// How much louder the place answers than it is traced to, in dB: seen from above, a tunnel or a station must be told from a flat by ear.
        /// </summary>
        public static float Echo(InteriorData r) => r == null ? 0 : (r.sound ?? "") switch
        {
            "tunnel" or "sewer" => 9f, "platform" or "mezzanine" or "vault" => 8f, "warehouse" or "press" or "chapel" => 6f, _ => Below.Is(r.building) ? 7f : r.level < 0 ? 4f : 0
        };

        /// <summary>How high the ceiling is over a floor: halls and stations are higher than flats.</summary>
        static float High(InteriorData r) => (r.sound ?? "") switch { "warehouse" => 6.5f, "press" => 6f, "platform" or "mezzanine" => 5f, "chapel" => 7f, _ => Storey - .1f };

        public static bool Build(IEnumerable<BuildingData> buildings, IEnumerable<InteriorData> rooms, Rect ground)
        {
            if (!Running || SteamAudio.SteamAudioManager.CurrentScene == null) return false;
            var b = new Builder();
            b.Flat(Map.Grow(ground, 2000f), 0, Of.Street);
            foreach (var h in buildings)
            {
                float top = Mathf.Max(1, h.storeys) * Storey + .8f;
                Box(h.rect, 0, top, Of.Brick);
                b.Flat(h.rect, top, Of.Brick);
            }
            foreach (var r in rooms)
            {
                var (floor, walls) = Finish(r);
                float low = r.level * Storey + .04f, high = low + High(r);
                var inside = Map.Grow(r.room, -1f);
                b.Flat(inside, low, floor);
                b.Flat(inside, high, walls);
                foreach (var side in new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right }) b.Side(r, inside, side, low, high, walls);
                foreach (var p in r.partitions ?? Array.Empty<PartitionData>())
                {
                    bool flat = Mathf.Abs(p.a.y - p.b.y) < Mathf.Abs(p.a.x - p.b.x);
                    if (p.door_at is not { } door) { b.Wall(p.a, p.b, low, high, Of.Plaster); continue; }
                    bool forth = flat ? p.a.x < p.b.x : p.a.y < p.b.y;
                    Vector2 a = forth ? p.a : p.b, z = forth ? p.b : p.a;
                    float half = p.door_width * .5f;
                    b.Wall(a, flat ? new Vector2(door - half, a.y) : new Vector2(a.x, door - half), low, high, Of.Plaster);
                    b.Wall(flat ? new Vector2(door + half, z.y) : new Vector2(z.x, door + half), z, low, high, Of.Plaster);
                }
            }
            var scene = SteamAudio.SteamAudioManager.CurrentScene;
            mesh = new SteamAudio.StaticMesh(SteamAudio.SteamAudioManager.Context, scene, b.Points.ToArray(), b.Faces.ToArray(), b.Kinds.ToArray(), Materials);
            mesh.AddToScene(scene);
            SteamAudio.SteamAudioManager.ScheduleCommitScene();
            Triangles = b.Faces.Count;
            return true;

            void Box(Rect r, float from, float to, Of of)
            {
                b.Wall(r.min, new Vector2(r.xMax, r.yMin), from, to, of);
                b.Wall(new Vector2(r.xMin, r.yMax), r.max, from, to, of);
                b.Wall(r.min, new Vector2(r.xMin, r.yMax), from, to, of);
                b.Wall(new Vector2(r.xMax, r.yMin), r.max, from, to, of);
            }
        }
    }
}
