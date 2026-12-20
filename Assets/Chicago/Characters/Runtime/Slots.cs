using System;

namespace Chicago.Characters
{
    /// <summary>Where something is worn. One item in each, but for Accessories, which takes any number.</summary>
    public enum Slot
    {
        Base, Head, Hair, FacialHair,                      // who somebody is: an outfit never touches these
        Underlayers, Legwear, Shirt, Trousers, Skirt, Dress, Neckwear, Waistcoat, Jacket, Coat, Shoes, Gloves, Hat, Eyewear, Accessories,
        Drawers, Garters, Bust, Foundation, BaseLayer      // added later: the assets keep the number, so new ones go at the end
    }

    /// <summary>The parts of the body a garment can cover. What lies under a covered part is not drawn, so layers never show through.</summary>
    [Flags]
    public enum Region
    {
        None = 0,
        Torso = 1 << 0, Shoulders = 1 << 1, UpperArms = 1 << 2, Forearms = 1 << 3,
        Cuffs = 1 << 4,        // the shirt's cuffs, showing below a sleeve
        Hands = 1 << 5,
        Front = 1 << 6,        // shirt front and tie, in the opening of a collar
        Lapels = 1 << 7,
        Waist = 1 << 8,        // a waistcoat's front and watch chain, in a jacket's opening
        Belt = 1 << 9, Seat = 1 << 10, Thighs = 1 << 11, Shins = 1 << 12, Ankles = 1 << 13, Feet = 1 << 14,
        Skirts = 1 << 15,      // whatever hangs from the waist
        HairTop = 1 << 16,
        Braces = 1 << 17,      // and a slip's straps
        JacketSkirt = 1 << 18  // a jacket below the waist
    }

    /// <summary>Whom something fits.</summary>
    [Flags]
    public enum BodyTypes { None = 0, Man = 1, Woman = 2, Both = 3 }

    /// <summary>The joints of a figure; the attachment points for anything worn or held.</summary>
    public enum FigureJoint
    {
        Root, Hips, Chest, Head,
        LeftUpperArm, LeftForearm, LeftHand, RightUpperArm, RightForearm, RightHand,
        LeftThigh, LeftShin, LeftFoot, RightThigh, RightShin, RightFoot
    }

    public static class Slots
    {
        public static readonly Slot[] All = (Slot[])Enum.GetValues(typeof(Slot));

        /// <summary>Part of who somebody is: kept whatever outfit is put on.</summary>
        public static bool IsIdentity(Slot s) => s <= Slot.FacialHair;

        /// <summary>Never empty: a body, a head, and what is worn next to the skin. (The costume designer may empty the last two.)</summary>
        public static bool IsRequired(Slot s) => s is Slot.Base or Slot.Head or Slot.Underlayers or Slot.BaseLayer;

        public static bool TakesMany(Slot s) => s == Slot.Accessories;

        /// <summary>What lies over what. Only a higher layer hides a lower one.</summary>
        public static int Layer(Slot s) => s switch
        {
            Slot.Base => 0, Slot.Head => 1, Slot.BaseLayer => 2, Slot.Legwear => 7, Slot.Garters => 8, Slot.Drawers => 9, Slot.Underlayers => 10, Slot.Bust => 12, Slot.Foundation => 13, Slot.Shirt => 20, Slot.Trousers => 25, Slot.Skirt => 26, Slot.Dress => 27,
            Slot.Neckwear => 28, Slot.Waistcoat => 30, Slot.Jacket => 40, Slot.Coat => 50, Slot.Hair => 5, Slot.FacialHair => 6, _ => 60
        };

        /// <summary>The layer of one part: small things lie where they are worn, not over everything (braces under a waistcoat, long gloves under a sleeve).</summary>
        public static int Layer(Slot s, Region part) => part switch
        {
            Region.Braces when s == Slot.Accessories => 29,
            Region.Waist or Region.Torso when s == Slot.Accessories => 35,
            Region.Lapels when s == Slot.Accessories => 45,
            Region.Forearms when s == Slot.Gloves => 35,
            Region.Front when s == Slot.Accessories => 28,
            Region.Ankles or Region.Feet when s == Slot.Legwear => 11,   // a sock goes over long drawers
            _ => Layer(s)
        };

        public static string Title(Slot s) => s switch
        {
            Slot.Base => "Base body", Slot.BaseLayer => "Base layer", Slot.Underlayers => "Underlayer", Slot.FacialHair => "Facial hair", Slot.Legwear => "Socks / stockings", Slot.Drawers => "Lower underlayer", Slot.Bust => "Brassiere", Slot.Foundation => "Corset / girdle", _ => s.ToString()
        };

        public static bool IsLeft(FigureJoint j) => j is >= FigureJoint.LeftUpperArm and <= FigureJoint.LeftHand or >= FigureJoint.LeftThigh and <= FigureJoint.LeftFoot;

        /// <summary>The same joint on the other side (itself in the middle).</summary>
        public static FigureJoint Mirror(FigureJoint j) => j switch
        {
            >= FigureJoint.LeftUpperArm and <= FigureJoint.LeftHand or >= FigureJoint.LeftThigh and <= FigureJoint.LeftFoot => j + 3,
            >= FigureJoint.RightUpperArm and <= FigureJoint.RightHand or >= FigureJoint.RightThigh and <= FigureJoint.RightFoot => j - 3,
            _ => j
        };
    }
}
