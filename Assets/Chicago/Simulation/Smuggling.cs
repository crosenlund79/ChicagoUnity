using System.Collections.Generic;
using System.Linq;

namespace Chicago.Simulation
{
    /// <summary>
    /// U007: carrying for other people - one run at a time, from somebody Danny already knows, to somebody he has to find.
    /// Feeney's reefer for the Ledger's pressroom; Kaz Wrobel's morphine, waiting in the old freight tunnel, for Abe Feld;
    /// Dutch's whisky, left behind the outfall grate by a boat, for Augie at the Copper Owl; Feld's heroin, in a suitcase,
    /// for a man in a grey coat on the Marlowe Avenue platform. How much, and so the pay, changes from night to night; what
    /// is risked does too, because the police may know more than the man who sends him. Lost goods are remembered.
    /// </summary>
    public class Smuggling
    {
        public class Kind
        {
            public string Id, Giver, GiverName, Goods, Unit, Pickup, PickupName, Recipient, RecipientName, Place, PlaceName, District, Why;
            public int Base, Each, Min, Max, Risk;
            /// <summary>He carries it in his arms: a crate anybody can see.</summary>
            public bool Crate;
        }

        public class Run
        {
            public string Kind, Stage = "offered";
            public int Qty, Pay, Night;
            /// <summary>The police have the buyer: the hand-over is theirs.</summary>
            public bool Sting;
            public string Outcome = "";
        }

        public static readonly Kind[] Kinds =
        {
            new() { Id = "reefer", Giver = "feeney", GiverName = "Mr. Feeney", Goods = "film cans of reefer", Unit = "can", Pickup = "feeney", PickupName = "Mr. Feeney",
                Recipient = "hanley", RecipientName = "Bull Hanley", Place = "ledger", PlaceName = "the Evening Ledger's pressroom", District = "Halloran Square",
                Base = 300, Each = 100, Min = 2, Max = 4, Risk = 1,
                Why = "The pressmen work all night and like something to work on. Hanley takes it in the pressroom, down the Ledger's back stairs." },
            new() { Id = "morphine", Giver = "kaz", GiverName = "Kaz Wrobel", Goods = "ounces of morphine", Unit = "ounce", Pickup = "stosh", PickupName = "Stosh, in the old ice vault under Garrity Street",
                Recipient = "feld", RecipientName = "Abe Feld", Place = "pawnshop", PlaceName = "Feld's pawnshop", District = "Market Street",
                Base = 1500, Each = 200, Min = 4, Max = 8, Risk = 3,
                Why = "Hospital morphine. Stosh has it in the freight tunnel - go in by the Ledger's cellar or the Bohemia's, nobody uses them. Feld pays on delivery." },
            new() { Id = "whisky", Giver = "dutch", GiverName = "Dutch", Goods = "cases of Canadian whisky", Unit = "case", Pickup = "outfall_grate", PickupName = "the grate at the Calloway Street outfall",
                Recipient = "augie", RecipientName = "Augie at the Copper Owl", Place = "copper_owl", PlaceName = "the Copper Owl", District = "Riverside",
                Base = 200, Each = 250, Min = 2, Max = 4, Risk = 2, Crate = true,
                Why = "A boat leaves it behind the outfall grate. The sewer runs from there to the steam main behind Marlowe Flats. Carry it up the avenue and every cop in Riverside sees a crate." },
            new() { Id = "heroin", Giver = "feld", GiverName = "Abe Feld", Goods = "ounces of heroin", Unit = "ounce", Pickup = "feld", PickupName = "Abe Feld",
                Recipient = "greycoat", RecipientName = "a man in a grey coat on the Marlowe Avenue platform", Place = "station_marlowe", PlaceName = "Marlowe Avenue Station", District = "Riverside",
                Base = 2500, Each = 150, Min = 6, Max = 12, Risk = 3,
                Why = "He'll be on the downtown platform reading the Ledger. You give him the case, he gives you an envelope. You don't talk." }
        };

        public static Kind Of(string id) => Kinds.FirstOrDefault(k => k.Id == id);
        public static Kind ByGiver(string giver) => Kinds.FirstOrDefault(k => k.Giver == giver);

        public Run Current;
        public List<Run> Done = new();
        /// <summary>When a giver has work again (night).</summary>
        public Dictionary<string, int> Rest = new();
        public int Delivered, Lost, Earned;

        public Kind Job => Current == null ? null : Of(Current.Kind);
        public bool Carrying => Current?.Stage == "carrying";
        public bool Taken => Current?.Stage == "taken";

        /// <summary>Whether this giver has a run for Danny tonight: none while another is on, or while he is still sore.</summary>
        public bool Offerable(string giver, int night) => Current == null && ByGiver(giver) != null && (!Rest.TryGetValue(giver, out int n) || night >= n);

        /// <summary>Tonight's run of theirs: how much varies with the night; a sting if the police are on the buyer.</summary>
        public Run Offer(string giver, int night, bool sting)
        {
            var k = ByGiver(giver);
            int h = Draw.Hash(giver, night) & 0xffff;
            int qty = k.Min + h % (k.Max - k.Min + 1);
            return new Run { Kind = k.Id, Qty = qty, Pay = k.Base + k.Each * qty, Night = night, Sting = sting && k.Recipient == "greycoat" };
        }

        public void Take(Run r) { Current = r; Current.Stage = Of(r.Kind).Pickup == Of(r.Kind).Giver ? "carrying" : "taken"; }
        public void Collect() { if (Current != null) Current.Stage = "carrying"; }

        public int Deliver(Rackets r)
        {
            var run = Current;
            if (run == null) return 0;
            run.Stage = "delivered";
            run.Outcome = "delivered";
            r.Money += run.Pay;
            Earned += run.Pay;
            Delivered++;
            Rest[Of(run.Kind).Giver] = r.Night + 1;
            r.Memory.Remember(Of(run.Kind).Giver, "delivered", r.Night);
            Done.Add(run);
            Current = null;
            return run.Pay;
        }

        /// <summary>Seized, dropped, or walked away from: the giver remembers, and has nothing for him for a while.</summary>
        public void Lose(string why, Rackets r)
        {
            var run = Current;
            if (run == null) return;
            run.Stage = "lost";
            run.Outcome = why;
            Lost++;
            Rest[Of(run.Kind).Giver] = r.Night + 3;
            r.Memory.Remember(Of(run.Kind).Giver, "lost_goods", r.Night, why);
            Done.Add(run);
            Current = null;
        }

        /// <summary>A run taken and never picked up lapses after two nights.</summary>
        public void EndNight(Rackets r)
        {
            if (Current != null && Current.Stage == "taken" && r.Night - Current.Night >= 2) Lose("never picked up", r);
        }
    }
}
