using UnityEngine;

namespace Chicago.Simulation
{
    /// <summary>
    /// U010.5: Doyle's Garage as Danny's mechanic: what is wrong with his car and what it costs, where the car is when it is not
    /// in the street, and what he owes. The men and the trucks are the city's crews like any other (Works: the services
    /// "mechanic" and "recover"); this keeps only the bargain. The car is always the same one: it is never made anew.
    /// </summary>
    public class Garage
    {
        /// <summary>"" the car is wherever it stands; "called" a man is on his way; "towing" it hangs on the hook; "shop" it is being worked on; "ready" at Doyle's kerb, not fetched yet.</summary>
        public string Stage = "";
        /// <summary>The job in Works, while there is one.</summary>
        public int Job;
        public int Bill, Tab, TabNight = -1, Mended, Towed, Paid;
        /// <summary>When the shop is done with it (absolute game minutes).</summary>
        public double Ready;

        public const int CallOut = 200, NightCall = 100, TowFee = 400, Total = 4500, Limit = 9000;

        static readonly int[] ByLevel = { 0, 150, 350, 600 };

        /// <summary>A day or two's credit is nothing between friends; after three nights Doyle's price goes up by a fifth.</summary>
        public bool Late(int night) => Tab > 0 && night - TabNight >= 3;

        /// <summary>What mending it costs: each side by how badly it is knocked in, or the lot for one past driving.</summary>
        public static int Work(float[] amount, int[] level, bool dead)
        {
            if (dead) return Total;
            int cents = 0;
            for (int z = 0; z < 4; z++) cents += ByLevel[Mathf.Clamp(level[z], 0, 3)] + (level[z] == 0 && amount[z] > .01f ? 50 : 0);
            return cents;
        }

        public int Price(int work, int night) => Late(night) ? Mathf.RoundToInt(work * 1.2f / 10f) * 10 : work;

        public static int Call(float hour) => CallOut + (hour >= 22f || hour < 6f ? NightCall : 0);

        /// <summary>How long the man works on it in the street, and the shop with it inside (game minutes).</summary>
        public static float InStreet(int work) => Mathf.Clamp(14f + work / 60f, 14f, 45f);
        public static float InShop(int work, bool dead) => dead ? 240f : 60f + work / 20f;

        /// <summary>Danny pays what he can of it now; the rest goes on the tab. Returns what went on the tab.</summary>
        public int Charge(Rackets r, int cents)
        {
            int now = Mathf.Min(cents, Mathf.Max(0, r.Money)), rest = cents - now;
            r.Money -= now;
            Paid += now;
            if (rest > 0) { if (Tab == 0) TabNight = r.Night; Tab += rest; }
            return rest;
        }

        /// <summary>Doyle's will not send a man while what he owes already and this together are past what they will stand.</summary>
        public bool Trusts(Rackets r, int cents) => Tab == 0 || Tab + Mathf.Max(0, cents - r.Money) <= Limit && !Late(r.Night);

        public int Settle(Rackets r)
        {
            int pay = Mathf.Min(Tab, r.Money);
            r.Money -= pay;
            Paid += pay;
            Tab -= pay;
            if (Tab == 0) TabNight = -1;
            return pay;
        }

        /// <summary>What ails it, in words.</summary>
        public static string Ails(int[] level, float[] amount, bool dead)
        {
            if (dead) return "past driving: the engine's gone and the frame with it";
            var w = new System.Collections.Generic.List<string>();
            if (level[0] >= 2) w.Add("the radiator and the front end"); else if (level[0] == 1 || amount[0] > .01f) w.Add("a bent bumper");
            if (level[1] >= 2) w.Add("the trunk stove in"); else if (level[1] == 1) w.Add("a tail lamp");
            if (level[2] >= 2) w.Add("the driver's door"); else if (level[2] == 1) w.Add("a crease down the left side");
            if (level[3] >= 2) w.Add("the far door"); else if (level[3] == 1) w.Add("a crease down the right side");
            return w.Count == 0 ? (Scratched(amount) ? "a few scratches" : "nothing I can see") : w.Count == 1 ? w[0] : string.Join(", ", w.GetRange(0, w.Count - 1)) + " and " + w[^1];
        }

        static bool Scratched(float[] a) { foreach (float x in a) if (x > .01f) return true; return false; }
    }

    /// <summary>U010.5: Danny's car as it can be talked about: where it stands, what ails it, what each way out costs.</summary>
    public class CarCase
    {
        public string Where = "", Ails = "", Stage = "", Ready = "";
        public bool Hurt, Dead, Near, Driving;
        /// <summary>A man sent out to it, the tow and the shop, and waiting for it at Doyle's (cents).</summary>
        public int Mend, Tow, Wait;
        public int Minutes;
    }
}
