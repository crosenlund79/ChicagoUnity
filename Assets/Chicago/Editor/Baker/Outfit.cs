using System;
using System.Collections.Generic;
using UnityEngine;

namespace Chicago.EditorTools
{
    /// <summary>A joint or a part of a figure. Right-handed space as in the original baker: forward -Z, up +Y, right +X, metres.</summary>
    public class RigJoint
    {
        public Vector3 Pos, Rot, Scale = Vector3.one;   // Rot in degrees, applied Y * X * Z (Godot's default order)
        public bool Visible = true;                     // hidden with everything below it (the guns)
        public Mesh Mesh;
        public Cloth Cloth;
        public readonly List<RigJoint> Children = new();

        public Matrix4x4 Local
        {
            get
            {
                float x = Rot.x * Mathf.Deg2Rad, y = Rot.y * Mathf.Deg2Rad, z = Rot.z * Mathf.Deg2Rad;
                float cx = Mathf.Cos(x), sx = Mathf.Sin(x), cy = Mathf.Cos(y), sy = Mathf.Sin(y), cz = Mathf.Cos(z), sz = Mathf.Sin(z);
                Matrix4x4 ry = Matrix4x4.identity, rx = Matrix4x4.identity, rz = Matrix4x4.identity, s = Matrix4x4.identity, t = Matrix4x4.identity;
                ry.m00 = cy; ry.m02 = sy; ry.m20 = -sy; ry.m22 = cy;
                rx.m11 = cx; rx.m12 = -sx; rx.m21 = sx; rx.m22 = cx;
                rz.m00 = cz; rz.m01 = -sz; rz.m10 = sz; rz.m11 = cz;
                s.m00 = Scale.x; s.m11 = Scale.y; s.m22 = Scale.z;
                t.m03 = Pos.x; t.m13 = Pos.y; t.m23 = Pos.z;
                return t * ry * rx * rz * s;
            }
        }
    }

    /// <summary>What a part is made of. Part names the few things the pixel finisher treats specially: "coat", "hat", "hatshade", "fur".</summary>
    public class Cloth
    {
        public string Hex, Pattern, Part;
        public Color Color;
        public float Rough, Metal;
        public int Number;
    }

    /// <summary>
    /// What somebody wears: the fields of APPEARANCES in the original's bake.gd (DudeThatsMyCar, tools/character_baker), with
    /// bake.gd's defaults. Hat: [kind, colour, band (HatBand; the feather, jewel or shield for some), size (fedora)].
    /// Sequins is the game's own (the Bird's gown), not in bake.gd.
    /// </summary>
    public class Outfit
    {
        public bool Woman, Child, CollarUp, Double, Belt, Brass, Garters, BareArms, FurCuffs, Clasps, WatchChain, Armed, Tommy, Sequins;
        public float Tall = 1, Girth = 1, Length, HatSize = 1;
        public string Skin = "d9a88a", Hair = "2e1f14", HairCut = "short", Hat, HatColor, HatBand, Kind = "suit", Coat = "444444", Pattern = "",
            Shirt = "e8e4d8", Tie, TieColor, Legs = "333333", LegsPattern = "", Shoes = "oxford", ShoeColor = "1a1410", Gloves, Moustache, Apron, Square,
            FurCollar, Carnation, Waistcoat, Bolero;
        public string[][] Extras = Array.Empty<string[]>();

        public bool Has(string extra) => Array.Exists(Extras, e => e[0] == extra);

        static string[][] With(params string[] items) => Array.ConvertAll(items, i => i.Split(':'));

        /// <summary>
        /// The game's figures from U004 on that were made by recolouring baked sheets (Tools/art/recolour_people.py VARIANTS):
        /// name, the figure they are made from, the cloth colour. In the rig: the coat in that colour, and the trousers too where
        /// they were the coat's colour; everything else (hat, shirt, guns ...) as the base.
        /// </summary>
        static readonly (string name, string from, int r, int g, int b)[] Recoloured =
        {
            ("worker_a_navy", "worker_a", 52, 64, 96),
            ("worker_b_brown", "worker_b", 104, 78, 56),
            ("worker_c_olive", "worker_c", 86, 92, 60),
            ("gent_a_brown", "gent_a", 96, 72, 52),
            ("gent_b_grey", "gent_b", 112, 112, 116),
            ("gent_c_navy", "gent_c", 44, 54, 84),
            ("lady_a_wine", "lady_a", 122, 42, 52),
            ("lady_b_teal", "lady_b", 44, 96, 98),
            ("lady_c_plum", "lady_c", 92, 58, 98),
            ("evening_a_emerald", "evening_a", 36, 76, 60),
            ("evening_b_gold", "evening_b", 150, 120, 60),
            ("clerk_b_brown", "clerk_b", 100, 80, 60),
            ("hood_b_pinstripe", "hood_b", 58, 52, 70),
            ("irv", "clerk_a", 110, 92, 64),       // Irv Feldman: tobacco brown
            ("leon", "clerk_a", 70, 80, 86),       // Leon the dispatcher: railway grey-blue
            ("pratt", "clerk_a", 62, 72, 58),      // Pratt: an olive clerk
            ("moe", "gent_c", 120, 108, 86),       // Moe Brandt: a camel coat
            ("frankie", "hood_a", 36, 40, 60),     // Frankie Dunn: midnight blue
            ("red", "worker_a", 122, 56, 40),      // Red Gallagher: a rust-red mackinaw
            ("pete", "gent_a", 78, 96, 70),        // Lucky Pete: loud green
        };

        /// <summary>Every figure the game draws: bake.gd's 28, the Bird, and the 20 recoloured ones.</summary>
        public static readonly Dictionary<string, Outfit> All = Make();

        static Dictionary<string, Outfit> Make()
        {
            var all = new Dictionary<string, Outfit>
            {
                // ---------------------------------------------------------------- bake.gd APPEARANCES, in its order (generated from it)
                ["mercer"] = new()
                {
                    Tall = 1.03f, Girth = .98f, Skin = "d9a88a", Hair = "2e1f14", HairCut = "short", Hat = "fedora", HatColor = "5c3f29", HatBand = "17110c",
                    HatSize = 1.12f, Kind = "overcoat", Coat = "3f4d66", Length = .62f, Belt = true, Double = true, CollarUp = true, Pattern = "herringbone",
                    Shirt = "ebe6d6", Tie = "tie", TieColor = "9e1f19", Legs = "28282f", Shoes = "oxford", ShoeColor = "1a120c", Extras = With("scarf:d8cfb4"),
                    Armed = true, Tommy = true
                },
                ["cop"] = new()
                {
                    Tall = 1.05f, Girth = 1.06f, Skin = "e0ad8c", Hair = "3f2e1f", HairCut = "short", Moustache = "3f2e1f", Hat = "police", HatColor = "1a213f",
                    Kind = "greatcoat", Coat = "1f2a52", Length = .6f, Double = true, Brass = true, Shirt = "8a93a8", Legs = "171d38", Shoes = "boot",
                    ShoeColor = "0f0d0c", Extras = With("star", "sam_browne", "nightstick", "holster"), Armed = true
                },
                ["lefty"] = new()
                {
                    Tall = 1.06f, Girth = .9f, Skin = "d6a080", Hair = "15100c", HairCut = "slick", Hat = "fedora", HatColor = "cfc6b1", HatBand = "1a1410",
                    HatSize = 1f, Kind = "suit", Coat = "4a3527", Length = .24f, Double = true, Pattern = "chalk", Square = "e8e2d0", Shirt = "e8dcc0",
                    Tie = "tie", TieColor = "c89b28", Legs = "4a3527", LegsPattern = "chalk", Shoes = "spectator", ShoeColor = "2a1a10", Armed = true
                },
                ["hood_a"] = new()
                {
                    Tall = 1f, Girth = 1.14f, Skin = "cf9b7e", Hair = "1a1612", HairCut = "short", Hat = "fedora", HatColor = "1c1b1d", HatBand = "0b0b0c",
                    HatSize = 1f, Kind = "overcoat", Coat = "2c2b31", Length = .58f, Double = false, Pattern = "herringbone", Shirt = "e6e2d8", Tie = "tie",
                    TieColor = "2a2a33", Legs = "1f1f24", Shoes = "oxford", ShoeColor = "0c0b0b", Extras = With("scarf:efece4"), Armed = true
                },
                ["hood_b"] = new()
                {
                    Tall = 1f, Girth = .98f, Skin = "e0b090", Hair = "3a2618", HairCut = "slick", Hat = "fedora", HatColor = "6b6c70", HatBand = "1c1c20",
                    HatSize = .98f, Kind = "suit", Coat = "37383f", Length = .24f, Double = false, Pattern = "pinstripe", Square = "b2231c", Shirt = "dcdde4",
                    Tie = "tie", TieColor = "a3241d", Legs = "37383f", LegsPattern = "pinstripe", Shoes = "oxford", ShoeColor = "0d0c0c", Armed = true
                },
                ["worker_a"] = new()
                {
                    Tall = .98f, Girth = 1.02f, Skin = "d4a184", Hair = "4d3320", HairCut = "short", Hat = "flat_cap", HatColor = "4f4b42", Kind = "jacket",
                    Coat = "6b5138", Length = .18f, Pattern = "tweed", Shirt = "c9c0a6", Legs = "5e5e62", Shoes = "boot", ShoeColor = "33221a",
                    Extras = With("scarf:8a3426")
                },
                ["worker_b"] = new()
                {
                    Tall = 1f, Girth = 1.16f, Skin = "c58d6e", Hair = "2a2018", HairCut = "short", Hat = "watch_cap", HatColor = "2d3346", Kind = "peacoat",
                    Coat = "2e374e", Length = .2f, Double = true, Shirt = "8b7f6c", Legs = "2a2c33", Shoes = "boot", ShoeColor = "1f1712"
                },
                ["worker_c"] = new()
                {
                    Tall = .96f, Girth = 1.2f, Skin = "d8a68c", Hair = "8a8680", HairCut = "short", Moustache = "7d7770", Hat = "newsboy", HatColor = "5a5040",
                    Kind = "jacket", Coat = "7a5a33", Length = .2f, Pattern = "knit", Waistcoat = "3c3229", Shirt = "d7cfb8", Legs = "4b463e", Shoes = "boot",
                    ShoeColor = "2b1d14"
                },
                ["gent_a"] = new()
                {
                    Tall = 1.02f, Girth = .96f, Skin = "e2b394", Hair = "5a3b22", HairCut = "slick", Hat = "fedora", HatColor = "74787d", HatBand = "222226",
                    HatSize = .95f, Kind = "suit", Coat = "6c7078", Length = .24f, Square = "f0ece0", Shirt = "eae8e0", Tie = "tie", TieColor = "2f4a7a",
                    Legs = "6c7078", Shoes = "oxford", ShoeColor = "17110d"
                },
                ["gent_b"] = new()
                {
                    Tall = .98f, Girth = 1.2f, Skin = "e6b39a", Hair = "a09a92", HairCut = "short", Moustache = "8f877f", Hat = "homburg", HatColor = "4a3424",
                    HatBand = "1a120d", Kind = "overcoat", Coat = "a8875c", Length = .6f, Double = false, FurCollar = "4d3726", Shirt = "ece6d6", Tie = "tie",
                    TieColor = "5a2a3a", Legs = "3c3a3a", Shoes = "oxford", ShoeColor = "2b1a10"
                },
                ["gent_c"] = new()
                {
                    Tall = 1f, Girth = 1.04f, Skin = "dcaa8c", Hair = "241a12", HairCut = "short", Hat = "bowler", HatColor = "17161a", Kind = "suit",
                    Coat = "2d3758", Length = .25f, Double = true, Square = "eae4d2", Shirt = "e3e3ea", Tie = "bow", TieColor = "7a1d1d", Legs = "2d3758",
                    Shoes = "oxford", ShoeColor = "0f0c0b"
                },
                ["clerk_a"] = new()
                {
                    Tall = 1f, Girth = .94f, Skin = "e6b89c", Hair = "3b2a1c", HairCut = "slick", Kind = "waistcoat", Coat = "4f4a42", Garters = true,
                    Shirt = "ece8da", Tie = "bow", TieColor = "263a5e", Legs = "45433f", Shoes = "oxford", ShoeColor = "1b130e"
                },
                ["clerk_b"] = new()
                {
                    Tall = .97f, Girth = 1.08f, Skin = "e0b09a", Hair = "9a948c", HairCut = "bald", Moustache = "7f7870", Kind = "cardigan", Coat = "6f6a60",
                    Pattern = "knit", Shirt = "e4dfd0", Tie = "tie", TieColor = "5c3b22", Legs = "403d3a", Shoes = "oxford", ShoeColor = "22160f"
                },
                ["lady_a"] = new()
                {
                    Woman = true, Tall = 1f, Girth = 1f, Skin = "eab9a0", Hair = "73311a", HairCut = "bob", Hat = "small_hat", HatColor = "1a1416",
                    HatBand = "d6ab4c", Kind = "coatdress", Coat = "7e1f26", Length = .6f, Belt = true, Legs = "b18c78", Shoes = "heel", ShoeColor = "2a0f0f",
                    Gloves = "1f1919", Extras = With("stole:e2d8c4", "handbag:1f1919")
                },
                ["lady_b"] = new()
                {
                    Woman = true, Tall = 1.01f, Girth = .94f, Skin = "f0c7ae", Hair = "b88a4e", HairCut = "waves", Hat = "cloche", HatColor = "2f3a2c",
                    HatBand = "8a6c3a", Kind = "coatdress", Coat = "2f4a36", Length = .62f, FurCollar = "5a4532", FurCuffs = true, Legs = "c49e88",
                    Shoes = "heel", ShoeColor = "1b1512", Gloves = "5a4532", Extras = With("handbag:3a2a1c")
                },
                ["lady_c"] = new()
                {
                    Woman = true, Tall = .97f, Girth = 1.16f, Skin = "e8b9a2", Hair = "8d8781", HairCut = "bun", Hat = "beret", HatColor = "6a2433",
                    Kind = "coatdress", Coat = "283042", Length = .64f, Double = true, Legs = "9c8070", Shoes = "heel", ShoeColor = "171313", Gloves = "2a2a2e",
                    Extras = With("handbag:2a1c14")
                },
                ["evening_a"] = new()
                {
                    Woman = true, Tall = 1.02f, Girth = .92f, Skin = "f2cdb8", Hair = "1d1614", HairCut = "waves", Kind = "gown", Coat = "a6a7b2", Length = .9f,
                    BareArms = true, Legs = "a6a7b2", Shoes = "heel", ShoeColor = "a6a7b2", Gloves = "e8e4dc", Extras = With("wrap:2a2433", "pearls")
                },
                ["evening_b"] = new()
                {
                    Woman = true, Tall = .99f, Girth = .98f, Skin = "e2b096", Hair = "3d2216", HairCut = "bob", Hat = "headband", HatColor = "1a1a1a",
                    HatBand = "d8c07a", Kind = "gown", Coat = "1f6b55", Length = .66f, Bolero = "18171a", Legs = "b58f7b", Shoes = "heel", ShoeColor = "1a1a1a",
                    Gloves = "18171a", Extras = With("pearls")
                },
                ["bartender"] = new()
                {
                    Tall = 1f, Girth = 1.08f, Skin = "dcaa8c", Hair = "1f1712", HairCut = "slick", Moustache = "1f1712", Kind = "waistcoat", Coat = "1c1b1f",
                    Garters = true, Apron = "eeeae0", Shirt = "f1ede2", Tie = "bow", TieColor = "15141a", Legs = "1c1b1f", Shoes = "oxford",
                    ShoeColor = "0d0b0b"
                },
                ["boss"] = new()
                {
                    Tall = 1.02f, Girth = 1.3f, Skin = "e2a88c", Hair = "7a7470", HairCut = "short", Hat = "homburg", HatColor = "1d1c20", HatBand = "0d0d0f",
                    Kind = "suit", Coat = "3d3e46", Length = .27f, Double = false, Pattern = "chalk", Square = "a3201a", Waistcoat = "3d3e46", WatchChain = true,
                    Shirt = "ece8dc", Tie = "tie", TieColor = "5a1a1a", Legs = "3d3e46", LegsPattern = "chalk", Shoes = "oxford", ShoeColor = "0d0b0b"
                },
                ["whitecoat"] = new()
                {
                    Tall = 1f, Girth = 1.02f, Skin = "e4b296", Hair = "5c4430", HairCut = "short", Moustache = "5c4430", Kind = "whitecoat", Coat = "e6e3da",
                    Length = .42f, Shirt = "e6e3da", Tie = "tie", TieColor = "2f3b52", Legs = "3d3b3a", Shoes = "oxford", ShoeColor = "1d1410"
                },
                ["grocer"] = new()
                {
                    Tall = .98f, Girth = 1.14f, Skin = "d9a487", Hair = "5a4636", HairCut = "short", Moustache = "4a3828", Hat = "flat_cap", HatColor = "4a4036",
                    Kind = "cardigan", Coat = "5c5446", Pattern = "knit", Apron = "8c6a44", Shirt = "d6ceb8", Legs = "4a4540", Shoes = "boot",
                    ShoeColor = "2a1c13"
                },
                ["croupier"] = new()
                {
                    Tall = 1f, Girth = .96f, Skin = "e2b292", Hair = "2a1e15", HairCut = "slick", Hat = "eyeshade", HatColor = "2f6b4a", Kind = "waistcoat",
                    Coat = "5e1d24", Garters = true, Shirt = "efeadd", Tie = "bow", TieColor = "141318", Legs = "1e1d22", Shoes = "oxford", ShoeColor = "0d0b0b"
                },
                ["politician"] = new()
                {
                    Tall = 1f, Girth = 1.12f, Skin = "e6b49c", Hair = "b4aea6", HairCut = "short", Hat = "homburg", HatColor = "141416", HatBand = "0a0a0b",
                    Kind = "overcoat", Coat = "28282f", Length = .6f, Double = false, FurCollar = "0f0f12", Carnation = "c8202a", Shirt = "efece4", Tie = "tie",
                    TieColor = "3a2c5a", Legs = "26262b", LegsPattern = "pinstripe", Shoes = "oxford", ShoeColor = "0c0b0b"
                },
                ["fireman"] = new()
                {
                    Tall = 1.03f, Girth = 1.1f, Skin = "d8a284", Hair = "3a2a1c", HairCut = "short", Hat = "fire_helmet", HatColor = "1b1a1a",
                    HatBand = "c9a24a", Kind = "rubbercoat", Coat = "2e2c29", Length = .55f, Clasps = true, Shirt = "3a3a3a", Legs = "2e2c29", Shoes = "boot",
                    ShoeColor = "0e0d0d"
                },
                ["boy_a"] = new()
                {
                    Child = true, Tall = .66f, Girth = .95f, Skin = "e0ae8e", Hair = "5a3a20", HairCut = "short", Hat = "newsboy", HatColor = "6a6150",
                    Kind = "jacket", Coat = "5d5a52", Length = .16f, Pattern = "tweed", Shirt = "cfc6ae", Legs = "4a4640", Shoes = "boot", ShoeColor = "2a1c14",
                    Extras = With("scarf:7a3a2a")
                },
                ["boy_b"] = new()
                {
                    Child = true, Tall = .62f, Girth = 1f, Skin = "c99474", Hair = "1e1610", HairCut = "short", Hat = "flat_cap", HatColor = "3c3a36",
                    Kind = "cardigan", Coat = "6a4232", Pattern = "knit", Shirt = "d8cfb4", Legs = "3a3a40", Shoes = "boot", ShoeColor = "1f1712"
                },
                ["girl_a"] = new()
                {
                    Child = true, Woman = true, Tall = .63f, Girth = .92f, Skin = "eebda4", Hair = "7a4a24", HairCut = "bob", Hat = "beret", HatColor = "2f4a6a",
                    Kind = "coatdress", Coat = "8a3a2c", Length = .5f, Double = true, Legs = "d2b8a6", Shoes = "oxford", ShoeColor = "2a1a12"
                },
                // ---------------------------------------------------------------- the game's own
                // the Bird, the nightclub singer: hair worn up, a deep emerald sequinned gown to the floor, bare arms, white gloves, pearls
                ["bird"] = new()
                {
                    Woman = true, Tall = 1.01f, Girth = .94f, Skin = "f0c8b0", Hair = "6a2f1a", HairCut = "bun", Kind = "gown", Coat = "1f5a3c", Length = .9f,
                    BareArms = true, Sequins = true, Legs = "1f5a3c", Shoes = "heel", ShoeColor = "1f5a3c", Gloves = "ece8e0", Extras = With("pearls")
                },
            };
            foreach (var (name, from, r, g, b) in Recoloured)
            {
                var o = (Outfit)all[from].MemberwiseClone();
                string hex = $"{r:x2}{g:x2}{b:x2}";
                if (o.Legs == o.Coat) o.Legs = hex;
                o.Coat = hex;
                all[name] = o;
            }
            return all;
        }
    }
}