using System.Collections.Generic;
using System.Linq;

namespace Chicago.Simulation
{
    /// <summary>
    /// U010.5: the public telephone, and Stan O'Dea of Doyle's Garage, over the wire or over his bench. Who can be rung up is
    /// the game's list (people Danny has met, where there is a telephone); another number is another Callee, with a line of
    /// its own here if it deserves one.
    /// </summary>
    public partial class Conversations
    {
        static Page Wire(string speaker, string text, params Choice[] choices)
        {
            var p = Tell("phone", text, choices);
            p.Speaker = speaker;
            foreach (var c in p.Choices) if (c.Id == "bye" && c.Text is "So long." or "Never mind.") c.Text = "Hang up.";
            return p;
        }

        Page Phone(string step, TalkContext x)
        {
            if (step == "hello")
                return Wire("The operator", "\"Number, please.\" She says it the way other people breathe.",
                    C("doyle", "Doyle's Garage, Pruitt Street."), C("people:0", "Somebody you know."), C("work:0", "About the work you've got on."));
            if (step == "collect")
                return Wire("The operator", "\"Number, please. Five cents, please.\" You tell her you haven't got five cents. A breath. \"I can ask will they pay for it. Garages do, mostly.\"", C("doyle", "Doyle's Garage. Say it's Danny Mercer."));
            if (step.StartsWith("people:")) return Directory(int.Parse(step.Substring(7)), x);
            if (step.StartsWith("work:")) return WorkList(int.Parse(step.Substring(5)), x);
            if (step.StartsWith("matter:")) return OfWork(step.Substring(7), x);
            if (step.StartsWith("follow:"))
            {
                var m = x.Matters.Find(o => o.Id == step.Substring(7));
                return Wire(m?.Giver ?? "The telephone", $"You write it on the back of your hand: {m?.Where}.").Do("phone_follow", step.Substring(7));
            }
            if (step.StartsWith("call:")) return Call(step.Substring(5), x);
            if (step.StartsWith("ask:")) return Ask(step.Substring(4), x);
            if (step.StartsWith("meet:"))
            {
                var c = x.Callees.Find(o => o.Id == step.Substring(5));
                return Wire(c?.Name ?? "", $"\"{c?.Place}. I'm not going anywhere. Come by.\"").Do("phone_meet", step.Substring(5));
            }
            if (step.StartsWith("hand:")) return Wire(x.Callees.Find(o => o.Id == step.Substring(5))?.Name ?? "", "\"Go ahead. I'm listening.\"", C("bye", "(Tell them what you want done.)")).Do("phone_with", step.Substring(5));
            return Garage(step == "doyle" ? "hello" : step, x, true);
        }

        Page Directory(int from, TalkContext x)
        {
            if (x.Callees.Count == 0) return Wire("The operator", "\"Number, please.\" You don't know anybody in this town with a telephone. Not yet.");
            var some = x.Callees.Skip(from).Take(2).Select(c => C("call:" + c.Id, $"{c.Name}, at {c.Place}.")).ToList();
            if (x.Callees.Count > 2) some.Add(C("people:" + (from + 2 >= x.Callees.Count ? 0 : from + 2), "Somebody else."));
            return Wire("The operator", "\"Number, please.\"", some.ToArray());
        }

        Page WorkList(int from, TalkContext x)
        {
            if (x.Matters.Count == 0) return Wire("The operator", "\"Sir? I have other calls.\" You can't think of any work to ring up about.");
            var some = x.Matters.Skip(from).Take(2).Select(m => C("matter:" + m.Id, $"{m.Title}.")).ToList();
            if (x.Matters.Count > 2) some.Add(C("work:" + (from + 2 >= x.Matters.Count ? 0 : from + 2), "Something else."));
            return Wire("The operator", "\"Number, please.\"", some.ToArray());
        }

        Page OfWork(string id, TalkContext x)
        {
            var m = x.Matters.Find(o => o.Id == id);
            if (m == null) return Wire("The operator", "\"There is no answer, sir.\"");
            string said = string.IsNullOrEmpty(m.Objective) ? "Nothing new. I'd have found you." : m.Objective;
            string text = $"\"Not on the wire, you know better. But since you ask: {Lower(said)}\"" + (string.IsNullOrEmpty(m.Hint) ? "" : $" A breath. \"What nobody's told me yet: {Lower(m.Hint)}\"");
            return m.HasPlace ? Wire(m.Giver, text, C("follow:" + id, "Where was that again?")) : Wire(m.Giver, text);
        }

        static string Lower(string s) => s.Length > 1 && char.IsUpper(s[0]) && char.IsLower(s[1]) && !s.StartsWith("Rourke") && !s.StartsWith("Danny") ? char.ToLowerInvariant(s[0]) + s.Substring(1) : s;

        /// <summary>How each of them answers a telephone.</summary>
        static readonly Dictionary<string, string> Answers = new()
        {
            ["augie"] = "\"Copper Owl. If it's the law, we're a tea room.\" Glasses behind him, and a piano.",
            ["rourke"] = "The bar telephone is put down, and picked up again. \"You've got one nickel's worth of me, Dimes.\"",
            ["sal"] = "\"Barber shop. Danny! You want a trim, or you want the other thing?\"",
            ["novak"] = "\"Novak's, good evening. Ah. Mr. Mercer.\"",
            ["lindqvist"] = "\"Lindqvist Hardware.\" You can hear him looking at the clock.",
            ["eddie"] = "\"Yeah.\" Nothing else. Eddie's never yet said his name into a telephone.",
            ["pettibone"] = "\"Pettibone. If it's a dog, bring it in. If it's you, bring money.\"",
            ["feeney"] = "\"The Bijou, where the stars come out at nine and eleven! Oh. Mr. Mercer.\"",
            ["leon"] = "\"Dispatch. Make it short, I've got cars standing.\"",
            ["quilty"] = "\"Alderman Quilty's office, the alderman speaking, the girl's gone home.\"",
            ["chu"] = "\"Golden Lantern. For you, always a table.\"",
            ["feld"] = "\"Feld, Loans. If you're ringing to ask have I still got it, I've still got it.\"",
            ["hrabal"] = "\"Market! Hrabal! What!\" A cleaver, twice.",
            ["ruby"] = "\"Paradise Ballroom, ten cents a dance and worth it. Is that you, handsome?\"",
            ["odette"] = "\"The Bohemia.\" A pause for the telephone to be passed. \"Monsieur Mercer. How discreet of you.\"",
            ["gus"] = "\"Bohemia. Desk.\"",
            ["u_moe"] = "\"Anchor. Moe. Talk loud, they're singing.\"",
            ["u_brody"] = "\"Brody. Say it quick, there's a hook swinging.\"",
            ["u_ingrid"] = "\"Solberg Shipping. Yes, I know your voice.\"",
            // U011
            ["ezra"] = "\"Morrow and Daughter. I'm so sorry.\" He says it before he knows what for.",
            ["keogh"] = "\"Gym!\" A bell, and somebody falling over.",
            ["dunphy"] = "\"Dunphy's, the hall telephone, and whoever you want he's at work, dear.\"",
            ["tierney"] = "\"Tierney. This line's as private as a tram.\"",
            ["kit"] = "\"Kit's.\" Then nothing, for long enough to hear the canary or the lack of one. \"Say something, Danny. It's your nickel.\"",
            ["ida"] = "\"Clarion! Is it a fire or a lawsuit?\"",
            ["krantz"] = "\"The office of Mr. Krantz.\" It is Mr. Krantz. He saves on a girl.",
            ["strand"] = "\"Clean Government League! Paul Strand speaking, and who am I...? Oh.\"",
            ["hattie"] = "\"Marquis Oil. Put that out! Not you. Who's this?\"",
            ["halliday"] = "\"And a very good evening to you, wherever you may be. Where may you be?\"",
        };

        /// <summary>Everybody in the book, in the order they come up.</summary>
        public static IEnumerable<string> OnThePhone => Answers.Keys;

        Page Call(string id, TalkContext x)
        {
            var c = x.Callees.Find(o => o.Id == id);
            if (c == null) return Wire("The operator", "\"There is no such number, sir.\"");
            if (!c.There)
                return Wire("The telephone", $"It rings a long time at {c.Place}. {(string.IsNullOrEmpty(c.Away) ? $"\"{c.Name}? Not here. No, I don't know when. Who wants to know?\"" : c.Away)}", C("people:0", "(Try another number.)"));
            string mood = r.Memory.Attitude(id, r.Night) is var a && a.x > 3 ? " They know your voice, and they don't like it." : "";
            string text = (Answers.TryGetValue(id, out var said) ? said : $"\"Yeah? {c.Name} speaking.\"") + mood;
            return c.With ? Wire(c.Name, text, C("hand:" + id, "I've got something for you to do."), C("meet:" + id, "Where do I find you?"))
                : Wire(c.Name, text, C("ask:" + id, "What do you hear?"), C("meet:" + id, "You in? I want to come by."));
        }

        Page Ask(string id, TalkContext x)
        {
            var c = x.Callees.Find(o => o.Id == id);
            string told = Untold(id) != null ? GossipPage(id).Text : Town(id);
            return Wire(c?.Name ?? "", $"\"{told}\"", C("meet:" + id, "I'll come by."));
        }

        /// <summary>When there is no talk about Danny to pass on: how things stand, from where they sit.</summary>
        string Town(string id)
        {
            if (r.Boss.Ban && id is "augie" or "sal") return "Rourke's put the word out on you. Square that first, then ring me.";
            if (id == "augie") return r.Get("copper_owl").IsShort() ? "I hear my cellar echo. Six bottles, Dimes. I'd pay over the odds tonight." : "It's a full house and nobody's bleeding. That's the news.";
            if (id == "rourke") return r.Boss.Arrears > 0 ? $"I hear you owe me {Rackets.Dollars(r.Boss.Arrears)}. Funny thing to hear." : "I hear everything. When there's something for you, you'll hear it from me, and not on a wire.";
            if (id == "sal") return r.Get("barber_shop").Stock > 2 ? "The cupboard's full, if you follow me. The price is the price." : "The cupboard's thin. Come early.";
            float heat = r.Underworld.Heat;
            if (heat > 50) return "I hear the coppers have your name on a blackboard. I'd stay off the avenues, and I'd stay off this telephone.";
            if (r.Orgs.Fight is { Outcome: "" } f && f.Known) return $"{r.Orgs.NameOf(f.A)} and {r.Orgs.NameOf(f.B)} aren't speaking. You know how that ends. With noise.";
            if (heat > 20) return "There's a harness bull been in twice, asking nothing in particular. That's when they mean it.";
            if (r.Affairs.Tonight(r.Night).FirstOrDefault(s => s.Said != "") is { } news) return news.Said;   // U011
            return "Not a thing. Quiet as Sunday. I don't like it either.";
        }

        // ------------------------------------------------------------------ Doyle's

        /// <summary>Stan at his bench. The questions a garage gets are at the bottom of the list, as ever.</summary>
        Page Stan(string step, TalkContext x) => step == "shop"
            ? Tell("stan", "\"Doyle owns it. I run it. He comes Fridays, looks in the till, and goes away again. We fix what's broke, and we don't ask how it got that way.\" He spits on a plug and holds it to the light.")
            : Garage(step, x, false);

        Page Garage(string step, TalkContext x, bool wire)
        {
            var g = r.Garage;
            var car = x.Car;
            Page Say(string text, params Choice[] c)
            {
                if (wire) return Wire("Stan O'Dea", text, c);
                var p = Tell("stan", text, c);
                if (p.Choices[^1].Text is "So long." or "Never mind.") p.Choices[^1].Text = "So long, Stan.";
                return p;
            }
            string late = g.Late(r.Night) ? " It's a fifth on top, mind, while that tab of yours stands." : "";
            switch (step)
            {
                case "hello":
                    var o = new List<Choice>();
                    string text = wire ? "It rings nine times. \"Doyle's.\" Stan O'Dea, with something in his teeth. " : "Stan O'Dea wipes his hands on a rag that makes them dirtier. ";
                    if (g.Tab > 0) text += $"\"You're on the board for {D(g.Tab)}, Mercer.\" ";
                    switch (car.Stage)
                    {
                        case "called": text += $"\"My man's on his way to it. {car.Where}, you said.\""; o.Add(C("off", "Call him back. I don't need him.")); break;
                        case "towing": text += "\"The truck's got it on the hook. Give it an hour before you ask me what it wants.\""; break;
                        case "shop": text += $"\"It's on the blocks with its lid up. About {car.Ready}, and it'll be {D(g.Bill)}.\""; break;
                        case "ready": text += $"\"It's out front with the key in it. {D(g.Bill)}, when you take it.\""; break;
                        default:
                            if (car.Driving && wire) { text += "\"You're ringing me from a car?\""; break; }
                            if (!car.Hurt) { text += "\"What's wrong with it? Nothing's wrong with it. Ring me when it's broke.\""; break; }
                            text += car.Dead ? $"\"{car.Where}? I heard about that one. It's {car.Ails}. That's no job for the kerb.\"" : $"\"{car.Where}. Sounds like {car.Ails}.\"";
                            if (!car.Dead && (wire || !car.Near)) o.Add(C("mend", $"Send a man out to it ({D(car.Mend)})."));
                            if (!car.Dead && !wire && car.Near) o.Add(C("wait", $"It's outside. I'll wait ({D(car.Wait)}, {car.Minutes} minutes)."));
                            o.Add(C("tow", $"Tow it in and put it right ({D(car.Tow)})."));
                            text += late;
                            break;
                    }
                    if (g.Tab > 0 && !wire) o.Add(C("pay", $"Here's what I owe you ({D(System.Math.Min(g.Tab, r.Money))})."));
                    if (!wire && o.Count < 3) o.Add(C("shop", "Whose shop is this?"));
                    return Say(text, o.Take(3).ToArray());
                case "mend":
                case "tow":
                case "wait":
                    int cents = step == "mend" ? car.Mend : step == "tow" ? car.Tow : car.Wait;
                    if (!car.Hurt || car.Stage != "") return Say("\"Nothing for me there.\"");
                    if (!g.Trusts(r, cents))
                        return Say($"\"You've {D(g.Tab)} on the board already{(g.Late(r.Night) ? ", and it's been there three nights" : "")}. Square that at the bench and I'll send the truck the same minute. Till then, there's a streetcar, there's a subway, and God gave you feet.\"");
                    string broke = r.Money < cents ? $" \"You haven't got {D(cents)}, I can hear it. What you're short goes on the board. Three nights, Mercer, and then it costs you.\"" : "";
                    if (step == "wait") return Say($"He goes out to it with a lamp and a jack.{broke}", C("bye", "(Wait for it.)")).Do("garage", "wait");
                    return Say(step == "mend" ? $"\"He'll be along. Don't let anybody lean on it.\"{broke}" : $"\"Truck's going out. Leave it where it is - it's not as though you could do else.\"{broke}").Do("garage", step);
                case "off": return Say("\"Make up your mind, Mercer.\"").Do("garage", "off");
                case "pay":
                    int paid = g.Settle(r);
                    return Say(paid == 0 ? "\"With what?\"" : g.Tab == 0 ? $"He wipes {D(paid)} off the board with his sleeve. \"Square.\"" : $"\"{D(paid)}. Leaves {D(g.Tab)}. I can subtract.\"");
            }
            return null;
        }
    }
}
