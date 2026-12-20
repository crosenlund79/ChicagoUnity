namespace Chicago.Characters
{
    /// <summary>
    /// The built-in patterns things are cut to (Tailor makes them). The assets keep the number: add new ones at the end, never
    /// in between. A garment made elsewhere needs none of these (Cut.None, with parts or models of its own).
    /// </summary>
    public enum Cut
    {
        None, Body, Head,
        HairShort, HairSlick, HairBald, HairBob, HairWaves, HairBun, Moustache, Beard,
        UnionSuit, Slip, Socks, Stockings,
        Shirt, Trousers, PyjamaTrousers, Skirt, Dress,
        Tie, BowTie, Waistcoat, Jacket, Cardigan, LongCoat, Robe,
        Oxfords, Boots, Spectators, Heels, Slippers, Gloves, LongGloves,
        Fedora, Homburg, Bowler, FlatCap, NewsboyCap, PoliceCap, Cloche, Beret, SmallHat, Headband,
        Spectacles, DarkGlasses,
        Braces, WatchChain, PocketSquare, Scarf, Handbag, Pearls, Stole, Wrap, PoliceStar, SamBrowne, Nightstick,
        Camisole, Corset, Girdle, Brassiere, Chemise, Teddy, Combinations, Briefs, Bloomers, FrenchKnickers, GarterBelt, AnkleBoots,
        Undershirt, LongUnderwear, BoxerShorts, SockGarters, Necklace, Earrings,
        BaseLayer, HighBriefs, ThighStockings, RolledStockings, ButtonUndershirt, LongDrawers
    }
}
