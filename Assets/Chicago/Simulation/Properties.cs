using System.Collections.Generic;
using System.Linq;

namespace Chicago.Simulation
{
    /// <summary>
    /// U015: a few ordinary houses that do not stay as they are: they close, come down, are built on and open again as
    /// something else. The nights decide when a stage is over; the game decides when the change may be made, because
    /// nobody should ever see a house vanish (Due waits until Danny is far off, indoors elsewhere or asleep).
    /// Only houses that nothing else in the game needs are in the list; the smoke test checks that.
    /// </summary>
    public class Properties
    {
        public const string Standing = "standing", Closed = "closed", Rubble = "rubble", Building = "building", New = "new";
        public static readonly string[] Stages = { Standing, Closed, Rubble, Building, New };

        /// <summary>What never changes about a lot: which house it is, what it was, what it becomes, and how it begins.</summary>
        public class Plot
        {
            public string Id, District, Street, Was, Becomes, Owner, Begins;
            /// <summary>Nights in each stage from Begins on: standing, closed, rubble, building.</summary>
            public int[] Nights;
            /// <summary>What the finished house looks like.</summary>
            public string Facade, Roof;
            public int Storeys;
        }

        public static readonly Plot[] Plots =
        {
            new() { Id = "riverside/32", District = "riverside", Street = "Pruitt Street", Was = "Flats, 3257 Pruitt St", Becomes = "The Pruitt Arms", Owner = "Halas & Sons, Builders",
                Begins = Building, Nights = new[] { 0, 0, 0, 9 }, Facade = "facades/brick_red", Roof = "roofs/gravel", Storeys = 4 },
            new() { Id = "halloran/24", District = "halloran", Street = "Pruitt Street", Was = "Flats, 1967 Pruitt St", Becomes = "Halloran Billiards", Owner = "the Square Improvement Company",
                Begins = Rubble, Nights = new[] { 0, 0, 3, 8 }, Facade = "facades/club", Roof = "roofs/tar", Storeys = 2 },
            new() { Id = "yards/13", District = "yards", Street = "Foundry Street", Was = "Flats, 4487 Foundry St", Becomes = "Foundry Street Garage", Owner = "a bank in receivership",
                Begins = Closed, Nights = new[] { 0, 5, 3, 8 }, Facade = "facades/garage", Roof = "roofs/tin", Storeys = 1 },
            new() { Id = "market/31", District = "market", Street = "Canal Street", Was = "Flats, 1381 Canal St", Becomes = "Canal Cold Storage", Owner = "the Market Association",
                Begins = Standing, Nights = new[] { 3, 5, 3, 7 }, Facade = "facades/warehouse", Roof = "roofs/tar", Storeys = 2 },
            new() { Id = "terrace/8", District = "terrace", Street = "Oak Street", Was = "Townhouse, 4222 Oak St", Becomes = "The Oak Street Apartments", Owner = "a family that lost it on margin",
                Begins = Standing, Nights = new[] { 5, 8, 3, 10 }, Facade = "facades/deco", Roof = "roofs/slate", Storeys = 5 },
            new() { Id = "riverside/37", District = "riverside", Street = "Pruitt Street", Was = "Warehouse, 4229 Pruitt St", Becomes = "Pruitt Street Motors", Owner = "the insurance company",
                Begins = Standing, Nights = new[] { 8, 6, 4, 8 }, Facade = "facades/garage", Roof = "roofs/tar", Storeys = 2 },
        };

        public static Plot Of(string id) => Plots.FirstOrDefault(p => p.Id == id);

        /// <summary>What is saved: the stage that stands there, and since which night.</summary>
        public class Lot { public string Id = "", Stage = Standing; public int Since; }

        public List<Lot> Lots = new();

        public Lot Get(string id) => Lots.Find(l => l.Id == id);

        /// <summary>A new game, or a save from before U015, or one from before a lot was added: they begin tonight.</summary>
        public void Begin(int night)
        {
            Lots.RemoveAll(l => Of(l.Id) == null || !Stages.Contains(l.Stage));
            foreach (var p in Plots) if (Get(p.Id) == null) Lots.Add(new Lot { Id = p.Id, Stage = p.Begins, Since = night });
        }

        /// <summary>How many nights this stage lasts (0: for good).</summary>
        public static int Lasts(Plot p, string stage)
        {
            int i = System.Array.IndexOf(Stages, stage);
            return i < 0 || i >= p.Nights.Length ? 0 : p.Nights[i];
        }

        public static string After(string stage)
        {
            int i = System.Array.IndexOf(Stages, stage);
            return i < 0 || i >= Stages.Length - 1 ? stage : Stages[i + 1];
        }

        public bool Due(Lot l, int night) => l.Stage != New && Of(l.Id) is { } p && night - l.Since >= Lasts(p, l.Stage);

        /// <summary>How far a site has got, 0..1: the frame goes up with it.</summary>
        public float Progress(Lot l, int night) => Of(l.Id) is { } p && Lasts(p, l.Stage) is > 0 and var n ? UnityEngine.Mathf.Clamp01((night - l.Since) / (float)n) : 1;

        /// <summary>The next stage stands there from tonight. The game calls it once nobody can be looking.</summary>
        public bool Advance(Lot l, int night)
        {
            if (l.Stage == New) return false;
            l.Stage = After(l.Stage);
            l.Since = night;
            return true;
        }

        public void Set(Lot l, string stage, int night) { if (Stages.Contains(stage)) { l.Stage = stage; l.Since = night; } }

        public IEnumerable<Lot> At(string stage) => Lots.Where(l => l.Stage == stage);
        public static bool Open(string stage) => stage is Rubble or Building;

        /// <summary>What the padlock, the boards or the new door say.</summary>
        public static string DoorWords(Plot p, string stage) => stage switch
        {
            Closed => $"Boards across the door, and a bill pasted on them: CONDEMNED. PROPERTY OF {p.Owner.ToUpperInvariant()}.",
            New => $"{p.Becomes}. The paint's still tacky. Locked for the night.",
            _ => "There's no door here any more."
        };

        /// <summary>One line for the notebook and the talk of the street.</summary>
        public static string Words(Plot p, string stage) => stage switch
        {
            Closed => $"{p.Was}: closed up. {Organizations.Capital(p.Owner)} has it now.",
            Rubble => $"{p.Was} is coming down.",
            Building => $"They're building on {p.Street}, where {p.Was.Split(',')[0].ToLowerInvariant()} used to be.",
            New => $"{p.Becomes} has opened on {p.Street}.",
            _ => $"{p.Was}: people live and work there, for now."
        };
    }
}
