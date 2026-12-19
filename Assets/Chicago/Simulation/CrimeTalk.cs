using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Chicago.Simulation
{
    /// <summary>
    /// U008: the talk of the new trades. Kaz Wrobel and Leon Sobczak order cars for the chop shop and the boxcars; Abe Feld
    /// buys what is not on the police list at a fair price and Stosh anything at a poor one; at the Hotel Bohemia a guest
    /// settles with Madame Lavigne, the girl may still say no, and a man who leans on the girls finds the house turned
    /// against him. Nothing here is recorded speech: these lines are read, not heard.
    /// </summary>
    public partial class Conversations
    {
        /// <summary>The cars on the streets that a buyer could ask for (Game fills it): what it is, how it looks, how many there are.</summary>
        public static List<(string type, string look, string words, int count)> Market = new();

        static string Car(string type) => type switch
        {
            "coupe" => "roadster", "taxi" => "cab", "bakery_van" => "panel van", "dump_truck" => "dump truck", "freight_truck" => "freight truck", "cabriolet" => "touring cabriolet", _ => type
        };

        /// <summary>A buyer's new order, from what is about: Kaz wants ordinary cars that run, Leon better ones, clean.</summary>
        ChopShop.Order Order(string buyer)
        {
            var rng = new System.Random(r.Night * 977 + buyer.GetHashCode());
            var wanted = Market.Where(m => buyer == "leon" ? m.type is "coupe" or "cabriolet" or "sedan" : m.type is "sedan" or "taxi" or "bakery_van" or "dump_truck" or "coupe").ToList();
            if (wanted.Count == 0) return null;
            var pick = wanted[rng.Next(wanted.Count)];
            bool rare = pick.count <= 1 || pick.type == "cabriolet";
            bool anyColour = !rare && rng.NextDouble() < .35;
            var o = new ChopShop.Order
            {
                Id = r.Chop.Next++, Buyer = buyer, Garage = buyer == "leon" ? "freight" : "market", Type = pick.type, Look = anyColour ? "" : pick.look,
                Condition = buyer == "leon" || rng.NextDouble() < .25 ? "clean" : "any", Rare = rare, Night = r.Night, Expires = r.Night + 3
            };
            o.Words = (anyColour ? "a " + Car(pick.type) + ", any colour" : pick.words) + (o.Condition == "clean" ? ", not a scratch on it" : ", as long as it runs");
            o.Pay = Mathf.RoundToInt(ChopShop.Value(pick.type) * (rare ? 1.8f : 1f) * (o.Condition == "clean" ? 1.25f : 1f) * (buyer == "leon" ? 1.1f : 1f) / 500f) * 500;
            r.Chop.Orders.Add(o);
            return o;
        }

        Page CrimePage(string who, string step, TalkContext x)
        {
            if (!step.StartsWith("u8_") && !(who == "odette" && step == "hello" && r.House.MadameAnger >= 1f && r.House.Confronted < r.Night)) return null;
            switch (who)
            {
                case "kaz": case "leon": return Chop(who, step);
                case "feld": case "stosh": return Fence(who, step);
                case "odette": case "gus": case "lottie": case "mae": case "clara": return Vice(who, step, x);
            }
            return null;
        }

        void CrimeChoices(string who, string step, Page p, TalkContext x)
        {
            switch (who)
            {
                case "kaz" when step is "hello" or "business":
                case "leon" when step == "hello":
                    if (r.Chop.Open(who) != null) Insert(p, C("u8_chop", "About that car you wanted."));
                    else Insert(p, C("u8_chop", who == "kaz" ? "Your garage on Market Street. Need any cars?" : "Ever put a car in one of those boxcars?"));
                    break;
                case "feld" when step == "hello" && r.Goods.Carried.Count > 0:
                    Insert(p, C("u8_sell", "I've a few things to sell."));
                    break;
                case "stosh" when step == "hello" && r.Goods.Carried.Count > 0:
                    Insert(p, C("u8_sell", "Kaz says you take things off people's hands."));
                    break;
                case "odette" when step == "hello" && r.House.Upstairs(r.Night):
                    Insert(p, C("u8_settle", "I'd like to spend some time with one of the girls."));
                    break;
                case "lottie" or "mae" when step == "hello":
                    if (r.House.Settled == who && r.House.SettledNight == r.Night) Insert(p, C("u8_up", "Madame says it's settled. Shall we go up?"), true);
                    else Insert(p, C("u8_ask", "Would you spend some time with me?"));
                    Insert(p, C("u8_talk", who == "lottie" ? "How's the night treating you?" : "Mind if I sit a minute?"));
                    Insert(p, C("u8_lean", "(Lean on her.) You've got money put by. Hand it over."));
                    break;
                case "clara" when step == "hello":
                    Insert(p, C("u8_lean", "(Lean on her.) Names pay well. Share it."));
                    break;
            }
        }

        // ------------------------------------------------------------------ cars to order

        Page Chop(string who, string step)
        {
            var c = r.Chop;
            string name = who == "kaz" ? "Kaz" : "Leon";
            string garage = who == "kaz" ? "the Market Street Garage - in through the big door on Market Street" : "the freight shed at North Branch - Walt will have the bay doors open";
            var open = c.Open(who);
            if (open != null && open.Expires < r.Night) { c.Close(open, "lapsed", r.Night); open = null; }
            if (open != null)
                return Tell(who, $"\"{open.Words}. {D(ChopShop.Price(open, new float[4]))} if it's right. Bring it to {garage}, and get out and leave the motor running.\"" + (open.Rare ? " " + name + " holds up a finger. \"And there's not two of them in the city, so don't bring me the other one.\"" : ""));
            if (c.Noticed.TryGetValue(who == "kaz" ? "market" : "freight", out int seen) && seen >= 3 && c.NextNight.TryGetValue(who + ":cool", out int cool) && cool > r.Night)
                return Tell(who, who == "kaz" ? "Kaz shakes his head. \"The garage has had visitors with notebooks. We are a garage this week. We fix flat tyres.\"" : "\"Not this week. A railroad bull's been reading waybills. Come back when he's bored.\"");
            if (c.NextNight.TryGetValue(who, out int next) && next > r.Night)
                return Tell(who, who == "kaz" ? "\"One a night, Riverside. My boys need their sleep like anybody.\"" : "\"I've a car on a siding already. Tomorrow.\"");
            var o = Order(who);
            if (o == null) return Tell(who, "\"Nothing I need tonight.\"");
            string standing = r.Name.Respect >= 2.5f ? "\"People say you're reliable.\" " : r.Name.Respect <= -2f ? "\"They tell me you got caught with your hand in a dime-store till. Here's a chance to be a grown man.\" " : "";
            var p = Tell(who, who == "kaz"
                ? $"Kaz writes on the back of the menu and turns it round. {standing}\"{o.Words}. {D(o.Pay)}, less for every dent. Bring it to {garage}, get out, leave the motor running. My boys look it over. Nobody sees you there and nobody sees the car again.\""
                : $"Leon closes the door before he answers. {standing}\"Sometimes a car goes to Detroit in a boxcar marked 'machine parts'. Right now Detroit wants {o.Words}. {D(o.Pay)}. Bring it to {garage}. Clean means clean - they look it over on the other end and I hear about it.\"");
            p.Do("chop", "ordered:" + o.Id);
            return p;
        }

        // ------------------------------------------------------------------ selling what he took

        Page Fence(string who, string step)
        {
            var g = r.Goods;
            bool honest = who == "feld";
            if (step == "u8_sell")
            {
                if (g.Carried.Count == 0) return Tell(who, honest ? "\"Your pockets are empty, young man. I'm a pawnbroker, not a magician.\"" : "\"You came all the way down here with nothing? Go on.\"");
                var hot = g.Carried.Where(i => i.Hot).ToList();
                var cold = g.Carried.Where(i => !i.Hot).ToList();
                if (honest && cold.Count == 0)
                    return Tell(who, $"Feld looks at {Listed(hot)} without touching anything. \"That was on the police list this morning, with a description. I don't ask and I don't remember, but I can read. Take it away.\"");
                int before = g.Carried.Count;
                var (cents, n) = g.Sell(honest);
                r.Money += cents;
                r.Name.Did("fence", true, r.Night);
                var p = honest
                    ? Tell(who, $"He takes {Listed(cold)} one at a time, a loupe in his eye, and writes in a ledger in a hand nobody else could read. \"{D(cents)}. That is what it's worth to me, not what your aunt told you.\"" + (hot.Count > 0 ? $" He pushes {Listed(hot)} back across the counter. \"Not those. Those are famous.\"" : ""))
                    : Tell(who, $"Stosh doesn't look at any of it. He weighs it in his hand, the lot, and counts out {D(cents)} from a roll. \"Kaz's price. Don't like it, there's always the police auction.\"");
                p.Do("sold", n + ":" + cents);
                return p;
            }
            return null;
        }

        static string Listed(List<Goods.Item> items) => items.Count == 1 ? items[0].Name : items.Count == 2 ? items[0].Name + " and " + items[1].Name : $"{items[0].Name}, {items[1].Name} and the rest";

        // ------------------------------------------------------------------ the Bohemia

        static string Her(string who) => who == "lottie" ? "Lottie" : who == "mae" ? "Mae" : who == "clara" ? "Clara" : who;

        Page Vice(string who, string step, TalkContext x)
        {
            var h = r.House;
            int night = r.Night;
            if (who == "odette")
            {
                if (step == "hello")   // she has heard what he did
                {
                    h.Confronted = night;
                    var c = h.HouseBarred >= night
                        ? Tell(who, "Madame Lavigne doesn't ask you to sit. \"I told you what this house is. You took money from my girls with your hands. Gus will walk you to the door, and you will not come through it again this week. I have friends in the precinct too, Mr. Mercer, older ones than yours.\"")
                        : h.UpstairsBarred >= night
                            ? Tell(who, "\"Sit down.\" It isn't an invitation. \"You put your hands on one of my girls' money. Not mine - hers. You will not go up those stairs again until I say so, and if it happens once more you will not come in at all. Gus has your description. So, now, does Sergeant Malloy.\"")
                            : Tell(who, "Madame Lavigne lays her pen down very carefully. \"One of my girls came to me tonight, shaking. Nobody is hurt under my roof, Mr. Mercer. Not by the police, not by the Outfit, not by Rourke's errand boy. That was your one warning.\"");
                    c.Do("bohemia", h.HouseBarred >= night ? "thrown_out" : "confronted");
                    return c;
                }
                if (step == "u8_settle")
                {
                    if (!h.Upstairs(night)) return Tell(who, "\"No.\" She doesn't look up.");
                    var choices = new List<Choice>();
                    foreach (var girl in new[] { "lottie", "mae" })
                        if (InRoom(girl, x.Clock?.Minute ?? 0, out _)) choices.Add(C("u8_settle_" + girl, girl == "lottie" ? "Lottie." : "Mae."));
                    if (choices.Count == 0) return Tell(who, "\"Nobody's free tonight. Come back tomorrow, earlier.\"");
                    return Tell(who, $"\"Fifteen dollars, to me, now. Half of it is hers. She may still say no - she is not furniture - and if she does you have your money back and you go downstairs and have a drink. And you treat her decently or Gus treats you.\"", choices.ToArray());
                }
                if (step.StartsWith("u8_settle_"))
                {
                    string girl = step.Substring(10);
                    if (h.SettledNight == night && h.SettledPaid > 0 && h.Settled != "")
                    {
                        // paid once tonight already: the book is changed, not the money taken twice
                        h.Settled = girl;
                        return Tell(who, $"She turns back a page in the small black book and changes a name. \"You have paid once tonight, Mr. Mercer. {Her(girl)} is downstairs.\"");
                    }
                    if (r.Money < Bohemia.Price) return Tell(who, "\"Fifteen dollars, Mr. Mercer. Not fourteen. I don't give credit, I told you.\"");
                    r.Money -= Bohemia.Price;
                    h.Settled = girl;
                    h.SettledNight = night;
                    h.SettledPaid = Bohemia.Price;
                    h.Spent += Bohemia.Price;
                    var p = Tell(who, $"She writes in a small black book, blots it, and puts the money in a drawer. \"{Her(girl)} is downstairs. Ask her yourself. That is how it's done here.\"");
                    p.Do("bohemia", "settled:" + girl);
                    return p;
                }
                return null;
            }
            if (who == "gus") return null;
            var b = h.Of(who);
            switch (step)
            {
                case "u8_talk":
                    h.Talked(who);
                    return Tell(who, who == "lottie"
                        ? (b.Talks <= 1 ? "\"Treating me like a Tuesday.\" She laughs anyway. \"You're the first one tonight who asked. The rest ask the price.\"" : b.Leaned > 0 ? "\"You want to talk now?\" She looks at the door, then at you. \"Say it from there.\"" : "\"Better for seeing a face that doesn't want anything. You don't, do you? Not right this minute.\" She pours you half of her drink.")
                        : (b.Talks <= 1 ? "Mae moves her bag off the chair so you can sit. She doesn't say anything for a while. \"You can stay. Just don't tell me about your day.\"" : b.Leaned > 0 ? "\"I'd rather you didn't.\" She doesn't move the bag." : "\"Gus says you're all right.\" From Mae it sounds like a medal. She tells you about the farm outside Kenosha, the cows by name, and stops herself."));
                case "u8_ask":
                    if (who == "clara") return Tell(who, "\"I sell names, Mr. Mercer, not company. Madame's girls are downstairs.\"");
                    string no = h.Willing(who, night);
                    if (no == "resent" || no == "afraid") return Refuse(who, no, b);
                    if (no == "stranger") return Tell(who, "\"I don't go up with men I don't know. Sit with me a few nights first. Then ask Madame, not me.\"");
                    return Tell(who, who == "lottie" ? "\"Maybe. Not with me, though - with Madame. House rules. I'm not allowed to take a dime, and I'm not allowed to say yes till she's said it.\"" : "\"Settle it with Madame. Then ask me again. I might say yes.\"");
                case "u8_up":
                    if (!(h.Settled == who && h.SettledNight == night)) return null;
                    string why = h.Willing(who, night);
                    if (why != null)
                    {
                        var refused = Refuse(who, why, b);
                        refused.Do("bohemia", "refund:" + who);
                        return refused;
                    }
                    var go = Tell(who, Yes(who, b), C("u8_fade", "(Go upstairs with her.)"), C("u8_not", "On second thought, not tonight."));
                    go.Choices.RemoveAll(k => k.Id == "bye");
                    return go;
                case "u8_fade":
                    if (!(h.Settled == who && h.SettledNight == night) || h.Willing(who, night) != null) return null;
                    h.Visit(who, night);
                    var after = Tell(who, After(who, b));
                    after.Do("bohemia", "visit:" + who);
                    return after;
                case "u8_not":
                    var keep = Tell(who, who == "lottie" ? "\"Suit yourself. Madame keeps the money till tomorrow - she'll give it back if you ask nice.\"" : "Mae nods, as if she expected nothing else. \"Another night.\"");
                    keep.Do("bohemia", "refund:" + who);
                    return keep;
                case "u8_lean":
                    var (cents, level) = h.Lean(who, night);
                    r.Money += cents;
                    r.Name.Did("extortion", true, night, "leaning on the girls at the Bohemia");
                    string text = who switch
                    {
                        "clara" => cents > 0 ? "Clara looks at you for a long moment, then counts fifteen dollars onto the table without hurrying. \"Names, Mr. Mercer. I sell names. Yours has just gone in the book.\"" : "\"I've nothing left you could carry.\" Clara's voice is perfectly level. \"Gus.\"",
                        "lottie" => cents > 0 ? $"Her face goes very still. She goes up the stairs and comes back with {D(cents)} in a stocking - the Milwaukee money, some of it. \"There. Now get away from me.\"" : "\"I haven't got it. I haven't got anything.\" Her voice cracks on it. Across the room Gus is already on his feet.",
                        _ => cents > 0 ? $"Mae doesn't argue. She takes {D(cents)} out of her shoe and puts it down in front of you and doesn't look at you again." : "Mae just looks at you. She doesn't move, she doesn't say a word, and she doesn't put anything down. Gus is coming."
                    };
                    var lean = Tell(who, text + (level >= 2 ? " Gus has you by the collar before you've stood up. \"Madame will want a word. Not tonight. Out.\"" : ""));
                    lean.Do("bohemia", "leaned:" + who + ":" + level + ":" + cents);
                    return lean;
            }
            return null;
        }

        static Page Refuse(string who, string why, Bohemia.Bond b)
        {
            string text = (who, why) switch
            {
                ("lottie", "resent") => "\"You?\" Lottie laughs, not nicely. \"You took my train money, mister. You can have your fifteen back from Madame. You can't have me.\"",
                ("lottie", "afraid") => "Lottie won't look at you. \"Not tonight. Please.\"",
                ("lottie", "again") => "\"Once a night, sugar. I've got other people to be nice to.\"",
                ("mae", "resent") => "\"No.\" Mae doesn't explain, and doesn't need to.",
                ("mae", "afraid") => "Mae shakes her head, once, and goes over to stand by Gus.",
                ("mae", "again") => "\"Not again tonight. Go home.\"",
                ("mae", "stranger") => "\"I said no. I don't know you. Madame will give you your money back.\"",
                _ => "\"No.\""
            };
            b.Refused++;
            var p = Tell(who, text);
            p.Do("bohemia", "refused:" + who);
            return p;
        }

        static string Yes(string who, Bohemia.Bond b) => (who, b.Visits) switch
        {
            ("lottie", 0) => "\"Well, look at you. Madame's book and all.\" She finishes her drink, takes your arm like it's a dance, and hums the Paradise's last waltz under her breath all the way to the stairs.",
            ("lottie", 1) => "\"The polite one's back.\" She's pleased and trying not to be. \"Come on, before Gus counts the stairs.\"",
            ("lottie", _) => "\"I was hoping it was you on the stairs.\" She has kept a cigarette for you, behind her ear.",
            ("mae", 0) => "Mae studies you a long moment, the way she'd judge a horse at a county fair. Then she gets up. \"All right.\"",
            ("mae", 1) => "\"You came back.\" It's not quite a smile. She takes the lamp.",
            _ => "Mae is already standing. \"I told Gus it'd be you.\""
        };

        static string After(string who, Bohemia.Bond b) => (who, b.Visits % 3) switch
        {
            ("lottie", 1) => "The door closes on the house's noise. Later - the clock on the landing says it is later - she lies with her head on your arm and tells you Milwaukee has a lake too, just like this one, only cleaner. You don't remember falling asleep. You remember her laughing.",
            ("lottie", 2) => "Afterwards she smokes at the window and names the streets for you by their lamps, wrong, on purpose, until you laugh. The band downstairs plays the last waltz twice.",
            ("lottie", _) => "Afterwards she tells you about her sister's room in Milwaukee as if she'd seen it. The time goes the way time does in that house: all at once.",
            ("mae", 1) => "The room is small and very clean. Afterwards Mae talks, for once - the farm outside Kenosha, the cows by name, a brother at sea. When the clock on the landing strikes she stops, as if she has said too much, and helps you with your tie.",
            ("mae", 2) => "Afterwards neither of you says much. Mae falls asleep for ten minutes and wakes with a start, ashamed of it. \"Don't tell Gus.\"",
            _ => "Afterwards Mae laughs at something you say - properly, the first time you've heard it - and then puts her hand over her mouth as if it got away from her."
        };
    }
}
