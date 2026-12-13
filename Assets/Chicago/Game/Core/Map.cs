using UnityEngine;

namespace Chicago
{
    /// <summary>The one place map space (pixels, y south, clockwise) meets Unity space (units, y up).</summary>
    public static class Map
    {
        public const float PerUnit = 32f, Unit = 1f / PerUnit, Storey = 44f;

        public static Vector2 ToUnity(Vector2 p) => new(p.x * Unit, -p.y * Unit);
        public static Vector3 ToUnity(Vector2 p, float z) => new(p.x * Unit, -p.y * Unit, z);
        public static Vector2 FromUnity(Vector2 u) => new(u.x * PerUnit, -u.y * PerUnit);
        public static Quaternion Rotation(float heading) => Quaternion.Euler(0, 0, -heading * Mathf.Rad2Deg);
        public static Rect Grow(Rect r, float by) => new(r.x - by, r.y - by, r.width + 2 * by, r.height + 2 * by);

        /// <summary>The map rectangle in Unity space as xMin, yMin, xMax, yMax.</summary>
        public static Vector4 Bounds(Rect r) => new(r.xMin * Unit, -r.yMax * Unit, r.xMax * Unit, -r.yMin * Unit);
    }

    /// <summary>Draw order, carried over from the original's layers. One layer holds twenty places.</summary>
    public static class Z
    {
        public const int Ground = -100, Detail = -90, Curb = -85, Decal = -80, Shadow = -75, LightPool = -70, Reflection = -65,
            Prop = -10, Actor = 0, Steam = 5, Wall = 10, WallGlow = 11, Raised = 12, RaisedGlow = 13, Roof = 20, Smoke = 40, Mist = 50;

        public static int Order(int z, int sub = 0) => z * 20 + sub;
    }

    public static class PhysicsLayers
    {
        public const int World = 8, Cars = 9, People = 10;
        public const int WorldMask = 1 << World, CarsMask = 1 << Cars, PeopleMask = 1 << People, All = WorldMask | CarsMask | PeopleMask;
    }
}
