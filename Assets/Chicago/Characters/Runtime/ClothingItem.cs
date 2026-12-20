using System;
using System.Collections.Generic;
using UnityEngine;

namespace Chicago.Characters
{
    /// <summary>A colour an item can be had in: "cloth", "band", "buttons". Everything the item is made of takes one of these, or a shade of it.</summary>
    [Serializable]
    public class ColourChannel
    {
        public string name = "cloth";
        public Color colour = Color.grey;
        [Range(0, 1)] public float roughness = .85f;
        [Range(0, 1)] public float metal;
        [Tooltip("The pattern drawn on it: one of Weave.Names, or empty")]
        public string pattern = "";
        [Tooltip("How its sheen behaves: one of Fabrics.All by id, or empty")]
        public string fabric = "";
        [Tooltip("The surface of the cloth: one of Grain.Names, or empty for smooth")]
        public string texture = "";
        [Range(0, 1)] public float sheen;
        [Range(0, 1), Tooltip("0: opaque. (Never of a body, a head or hair.)")] public float transparency;
        [Tooltip("Instead of the colour and weave above: any material. Its _BaseColor is what the pixel figure is drawn in.")]
        public Material material;
    }

    public enum PartShape { Box, Cylinder, Ball, HalfBall, Capsule, Ring, Mesh }

    /// <summary>One solid of a garment, put together in the Inspector: no code needed for a badge, a buckle or a whole hat.</summary>
    [Serializable]
    public class PartSpec
    {
        public string name = "part";
        public FigureJoint joint = FigureJoint.Chest;
        public PartShape shape = PartShape.Box;
        [Tooltip("Metres. Box: width, height, depth. Cylinder: top radius, bottom radius, height. Ball, HalfBall and Capsule: radius, height. Ring: inner radius, outer radius.")]
        public Vector3 size = new(.05f, .05f, .05f);
        [Tooltip("For the shape Mesh")]
        public Mesh mesh;
        [Tooltip("From the joint, in metres: x to the figure's right, y up, z forward")]
        public Vector3 position;
        public Vector3 rotation;
        public Vector3 scale = Vector3.one;
        [Tooltip("Which of the item's colours it takes")]
        public string channel = "cloth";
        [Range(0, 1), Tooltip("How much darker than that colour")]
        public float darker;
        [Tooltip("The part of the body it lies on: hidden when something over it covers that")]
        public Region region;
        [Tooltip("Also on the other side (the other arm, or mirrored on the same joint)")]
        public bool mirrored;
    }

    /// <summary>A model made elsewhere (Blender, the Asset Store), hung on a joint.</summary>
    [Serializable]
    public class PrefabSpec
    {
        public GameObject prefab;
        public FigureJoint joint = FigureJoint.Head;
        public Vector3 position, rotation;
        public Vector3 scale = Vector3.one;
        public Region region;
        public bool mirrored;
        [Tooltip("Colour the model with this channel of the item. Empty: keep the model's own materials.")]
        public string channel = "";
        [Tooltip("The model has a SkinnedMeshRenderer whose bones are named as the figure's joints (Hips, Chest, LeftForearm ...): move it with them")]
        public bool followBones;
    }

    public enum Sleeves { Long, Rolled, Short, None }
    public enum Collar { Lapels, TurnedUp, Fur, Plain }

    /// <summary>How a garment is cut, for the cuts that use these.</summary>
    [Serializable]
    public class CutSettings
    {
        [Tooltip("Coats, jackets, skirts and dresses: from the waist down, in metres")]
        public float length = .24f;
        [Tooltip("Skirts and dresses: how far the hem stands out, in metres (0: by the length)")]
        public float flare;
        public Sleeves sleeves = Sleeves.Long;
        public Collar collar = Collar.Lapels;
        public bool doubleBreasted, belt, brassButtons, furCuffs;
        [Tooltip("A trench coat's shoulder straps, storm flap and cuff straps")]
        public bool trench;
        [Tooltip("Camisoles and slips: cut to a V in front, edged with the trimming")]
        public bool vNeck;
        [Tooltip("Brassieres and base layers: how wide the shoulder straps are, in metres (0: none)")]
        public float straps;
        [Tooltip("Fedora and flat cap: 1 is the ordinary size")]
        public float size = 1;
    }

    /// <summary>
    /// Something to wear: which slot it goes in, whom it fits, what it covers and what it is made of. Make one with
    /// Assets > Create > Chicago > Characters > Clothing item; everything here can be changed in the Inspector.
    /// </summary>
    [CreateAssetMenu(menuName = "Chicago/Characters/Clothing item", fileName = "NewItem")]
    public class ClothingItem : ScriptableObject
    {
        [Tooltip("Never change it once something uses it: presets in code and saved appearances go by it")]
        public string id;
        public string title;
        public Slot slot = Slot.Accessories;
        public BodyTypes fits = BodyTypes.Both;

        [Header("What it is made of")]
        [Tooltip("The built-in pattern it is cut to (fitted to every figure's size). None: only the parts and models below.")]
        public Cut cut = Cut.None;
        public CutSettings settings = new();
        public List<ColourChannel> channels = new() { new ColourChannel() };
        public List<PartSpec> parts = new();
        public List<PrefabSpec> prefabs = new();

        [Header("How it goes with the rest")]
        [Tooltip("What under it is not drawn while it is worn")]
        public Region covers;
        [Tooltip("What it lies over and under, if not as its slot does (Slots.Layer): a slip goes over a corset. 0: as its slot")]
        public int layer;
        [Tooltip("What has to come off for it (a dress: shirt, skirt and trousers)")]
        public List<Slot> displaces = new();

        [Tooltip("Not shown while both hands hold something (a crate, the Thompson): a handbag")]
        public bool awayWhenHandsFull;

        public ColourChannel Channel(string name)
        {
            foreach (var c in channels)
                if (c.name == name) return c;
            return null;
        }

        public bool Fits(BodyTypes body) => (fits & body) != 0;
        public string Title => string.IsNullOrEmpty(title) ? name : title;
    }
}
