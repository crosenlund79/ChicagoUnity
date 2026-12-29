using System.Collections.Generic;
using UnityEngine;

namespace Chicago.Simulation
{
    /// <summary>
    /// U015: what is said when Danny does more than look. The page says what he sees or is told; what he chooses is written
    /// down (Encounters.Past), remembered by whoever it was done to, and now and then has to be seen through in the street
    /// (the "encounter" effect: the game does the rest).
    /// </summary>
    public partial class Conversations
    {
        /// <summary>Whom the encounter under way is about, as the game cast it: the names in the pages, and who remembers.</summary>
        public static string EncounterWho = "", EncounterBy = "", EncounterPlace = "";

        Page Ends(string id, string words, string outcome, string effect = "")
        {
            if (Seen.Get(id) is { } s) s.Outcome = outcome;
            return Tell("enc:" + id, words, C("bye", "Go on.")).Do("encounter", id + ":" + (effect == "" ? "over" : effect));
        }

        void Knows(string id, string kind, string about, string text, int value) => Seen.Learn($"{id}:{r.Night}", kind, about, text, value, r.Night);

        Page EncounterPage(string id, string step)
        {
            string who = "enc:" + id;
            string victim = NameOf(EncounterWho), by = NameOf(EncounterBy);
            switch (id)
            {
                case "finger":
                {
                    var d = Owed.By(EncounterWho);
                    if (step == "hello" || step == "holster")
                    {
                        Knows(id, "assault", "scalise", "what's done in Nick Scalise's back room", 900);
                        var c = new List<Choice> { C("look", "Look at his hand.") };
                        if (d != null) c.Add(C("owes", "What does he owe?"));
                        c.Add(C("loose", "Cut him loose."));
                        c.Add(C("walk", "Say nothing. Walk out."));
                        return Tell(who, $"{victim} is tied to a dining chair with sash cord. He's making a noise like a kettle a long way off. Ox Bielski is drying his hands, a finger at a time, and there's one on the floor that nobody's picked up. \"We're nearly done in here,\" says Ox.", c.ToArray());
                    }
                    switch (step)
                    {
                        case "look": return Tell(who, "The left. Somebody's put a dentist's towel round it, folded properly. He looks at you, and then he looks at the floor, at the thing by the chair leg, as though you might ask whose it is. \"I drive a streetcar,\" he says. \"I need it for the bell.\"", C("loose", "Cut him loose."), C("walk", "Walk out."));
                        case "owes": return Tell(who, $"\"{D(d?.Owed ?? 0)},\" says Ox. \"Was more. That there was the interest.\" It isn't a joke. He's explaining the arithmetic.", d != null && r.Money >= d.Owed ? C("pay", $"Pay it ({D(d.Owed)}).") : C("loose", "Cut him loose."), C("walk", "Walk out."));
                        case "pay":
                            if (d == null || r.Money < d.Owed) return null;
                            Owed.Covers(d, d.Owed, r);
                            return Ends(id, $"Ox counts it with damp fingers and goes to ask Nick. He comes back with a pair of scissors. \"He says you're a good friend to have,\" says Ox, cutting cord. {victim} walks out past you, holding the towel. He doesn't say anything. On the step he stops, and comes back, and shakes your hand with the right one.", "paid for him", "freed");
                        case "loose": return Tell(who, "\"No,\" says Ox. He puts the towel down. He folds it first.", C("fight", "Take your coat off."), C("walk", "Think better of it."));
                        case "fight": if (Seen.Get(id) is { } f) f.Outcome = "fought Ox"; return Tell(who, "Behind the partition Scalise says, without raising his voice: \"Not the mirrors.\"", C("bye", "Come on, then.")).Do("encounter", id + ":fight");
                        case "won":
                            r.Memory.Remember(EncounterWho, "favour", r.Night, "cut them loose");
                            r.Memory.Remember("scalise", "threat", r.Night, "made a mess of the back room"); r.Memory.Remember("ox", "threat", r.Night, "put him on the floor");
                            r.Name.Did("hard_burglary", true, r.Night, "walking out of Scalise's with a man who owed him");
                            if (d != null) { d.Asked = r.Night; d.Due = r.Night + 6; d.Last = "was carried out of Scalise's by Danny Mercer"; }
                            return Ends(id, $"Ox sits against the wall, breathing through his mouth, looking puzzled. The cord comes off. {victim} goes ahead of you to the door, very fast and quite straight. \"He still owes me,\" says Scalise, from his chair. \"And now so do you, a little.\"", "got him out", "freed");
                        case "lost":
                            r.Memory.Remember("scalise", "dispute", r.Night, "interfered");
                            return Ends(id, "You're on the floorboards. From here you can see it quite well, by the chair leg. \"Go home,\" says Ox, and helps you up. He's nearly gentle about it. \"It's only money.\"", "was put on the floor");
                        default:
                            r.Memory.Remember("scalise", "deal", r.Night, "saw, and said nothing");
                            return Ends(id, "You close the door after you. In the front room Scalise is wiping a small mirror. He looks at you in it. \"Toothache,\" he says.", "walked out");
                    }
                }

                case "concrete":
                    switch (step)
                    {
                        case "hello": case "holster":
                            Knows(id, "murder", "scalise", $"who's in the footings at the site on {EncounterPlace}", 1400);
                            return Tell(who, "Three planks of a form, filled to the brim, and the surface isn't level. There's a rise in it, and a smaller rise, and where the light from the brazier catches them they're a chest and a knee. A shoe hasn't gone under. \"It wants another barrow,\" one of them says, and then he sees you.", C("ask", "Who is it?"), C("money", "I could forget this."), C("dig", "Get him out of there."), C("walk", "Walk away."));
                        case "ask": return Tell(who, "\"It's a footing,\" says the one with the shovel. He has a kind, tired face. \"Four floors go on that. Nobody's ever going to need to know who it is.\"", C("money", "I could forget it for something."), C("walk", "Walk away."));
                        case "money":
                            r.Money += 2000; r.Name.Liking = Mathf.Max(-5, r.Name.Liking - .3f);
                            return Ends(id, "They look at each other. It's their own money, you can tell, out of two pockets: $20. \"He had a watch,\" says the younger one. \"We put it in with him. We're not thieves.\"", "took money for it", "pour");
                        case "dig":
                            if (r.Name.Fear + r.Name.Respect >= 5f) { r.Name.Respect = Mathf.Min(10, r.Name.Respect + .5f); return Ends(id, "They know who you are, it turns out. They stand back. It comes away with a noise you'll remember. There's nothing to be done for him, but his face is wiped, and he's laid on a plank under a sack where the day shift will find him. \"They'll ask us,\" says the older one. \"You did right. They'll ask us, though.\"", "made them take him out", "dug"); }
                            return Tell(who, "The older one shakes his head. The younger one has picked up the mattock, and he's crying, and he means it.", C("fight", "Put that down."), C("walk", "Walk away."));
                        case "fight": if (Seen.Get(id) is { } f) f.Outcome = "fought them"; return Tell(who, "\"I've got kids,\" he says, coming on.", C("bye", "So had he.")).Do("encounter", id + ":fight");
                        case "won": r.Name.Respect = Mathf.Min(10, r.Name.Respect + .5f); return Ends(id, "The mixer runs on by itself. You get the shoe, and then the rest, as far as the shoulders. It's nobody you know. You close his eyes with your thumb and it leaves them grey.", "got him out", "dug");
                        case "lost": return Ends(id, "When you've got your breath back the brazier's been kicked over and they've gone. The surface is quite level now.", "came off worse", "pour");
                        default: return Ends(id, "\"Mind the step,\" says the one with the shovel. Behind you it starts again, scrape and slap, not hurrying. By the morning it'll be a floor.", "walked away", "pour");
                    }

                case "shopkeeper":
                    switch (step)
                    {
                        case "hello": case "holster":
                            Knows(id, "extortion", EncounterBy, $"what {victim} hands over on the pavement", 350);
                            return Tell(who, $"{victim} is holding out some notes with both hands, like somebody feeding a horse that bites. {by} takes them without looking, because {by} is looking at you.", C("nothing", "Fine evening."), C("back", "Give that back."), C("walk", "Walk on."));
                        case "back":
                            if (r.Name.Fear >= 3f || r.Name.Respect >= 5f)
                            {
                                r.Memory.Remember(EncounterWho, "favour", r.Night, "had their money given back"); r.Memory.Remember(EncounterBy, "threat", r.Night, "shamed them in the street"); r.Name.Did("kindness", true, r.Night, "standing up for " + victim);
                                if (Owed.By(EncounterWho) is { } d) { d.Missed++; d.Last = "was given it back, by Danny Mercer"; }
                                return Ends(id, $"It's quiet enough to hear the money being thought about. Then it's put back in {victim}'s hands, and the fingers closed over it, one at a time. \"Thursday, then,\" says {by}. \"When he's not here.\"", "had it given back");
                            }
                            return Tell(who, $"\"Or what?\" says {by}. It's asked with real interest.", C("fight", "Or this."), C("walk", "Or nothing."));
                        case "fight": if (Seen.Get(id) is { } f) f.Outcome = "fought over it"; return Tell(who, $"\"Oh, don't,\" says {victim}. \"Please. Not in front of the shop.\"", C("bye", "Come on.")).Do("encounter", id + ":fight");
                        case "won": r.Memory.Remember(EncounterWho, "favour", r.Night, "stood up for them"); r.Memory.Remember(EncounterBy, "threat", r.Night, "knocked them down"); return Ends(id, $"You give {victim} the money. It's taken, and looked at. \"You'll go home now,\" {victim} says. \"And I'll still be here on Thursday.\" But it isn't said unkindly.", "knocked him down for it");
                        case "lost": return Ends(id, $"{by} steps over you, counting. {victim} brings you a glass of water, and wants the glass back.", "came off worse");
                        case "nothing": r.Memory.Remember(EncounterBy, "deal", r.Night, "minded his own business"); return Ends(id, $"\"Isn't it,\" says {by}. {victim} doesn't look at you at all.", "passed the time of day");
                        default: return Ends(id, "Behind you a shop bell rings, and a bolt goes across.", "walked on");
                    }

                case "dragged":
                    switch (step)
                    {
                        case "hello": case "holster":
                            Knows(id, "assault", EncounterBy, $"who was taken in at a door on {EncounterPlace}, by the arms", 500);
                            return Tell(who, "He's between two of them, with his toes drawing lines on the pavement. His shirt was white. He lifts his head and says, clearly, a street and a number, twice, and then his head goes down. \"Drunk,\" says the nearer one.", C("where", "That's where he lives. Take him there."), C("fight", "Put him down."), C("walk", "Sleep it off, pal."));
                        case "where":
                            if (r.Name.Respect >= 4f || r.Money >= 1000)
                            {
                                bool named = r.Name.Respect >= 4f;
                                if (!named) r.Money -= 1000;
                                r.Name.Did("kindness", true, r.Night, "seeing a man home");
                                return Ends(id, (named ? "They look at you, and at each other, and one of them says your name under his breath." : "It takes ten dollars.") + " He's set down on the step, not roughly. You sit with him until he can stand. \"I only asked for my wages,\" he says.", "saw him home", "freed");
                            }
                            return Tell(who, "\"He's staying with friends,\" says the nearer one.", C("fight", "He isn't."), C("walk", "Leave it."));
                        case "fight": if (Seen.Get(id) is { } f) f.Outcome = "fought for him"; return Tell(who, "They put him down. That's something. They do it so as to have their hands free.", C("bye", "Come on.")).Do("encounter", id + ":fight");
                        case "won": r.Name.Did("kindness", true, r.Night, "getting a man away"); r.Name.Respect = Mathf.Min(10, r.Name.Respect + .3f); return Ends(id, "The other one decides he's paid by the hour. The man on the pavement has got as far as his knees. \"Halsted,\" he tells you. \"Eleven-forty.\" You point him at it.", "got him away", "freed");
                        case "lost": return Ends(id, "They step round you with him. The door shuts, and somebody inside turns up a radio.", "came off worse");
                        default: return Ends(id, "The door shuts. Somebody inside turns up a radio. There are two lines on the pavement as far as the step, and it'll take rain to shift them.", "let them");
                    }

                case "car":
                    switch (step)
                    {
                        case "hello": case "holster":
                            Knows(id, "murder", "", $"a car standing open on {EncounterPlace}, and what's on the seat", 600);
                            return Tell(who, "The key's in it. The seat on the passenger's side is wet, and the glass has gone out of that window, outwards. A lady's glove, one. A bag of groceries in the back, standing up quite straight: eggs, a cake with a name on it.", C("name", "Read the name."), C("wallet", "Look in the glove box."), C("police", "Find a policeman."), C("walk", "Shut the door on it."));
                        case "name": return Tell(who, "HAPPY BIRTHDAY RALPH. The candles are in a twist of paper, seven of them, and one for luck.", C("police", "Find a policeman."), C("walk", "Shut the door."));
                        case "wallet":
                            r.Money += 1200; r.Name.Liking = Mathf.Max(-5, r.Name.Liking - .2f);
                            return Ends(id, "Twelve dollars in an envelope marked RENT, and a driving licence. You put the licence back. You notice that you've put the licence back.", "took the rent money");
                        case "police": r.Underworld.AddHeat(-.4f); return Ends(id, "You tell the first uniform you'd have to pass anyway. He writes it down, and asks what you were doing there, and writes that down as well. \"Ralph,\" he says. \"I had one of those.\"", "told the police", "police");
                        default: return Ends(id, "It doesn't shut properly. Something's in the way. You leave it.", "left it");
                    }

                case "envelope":
                    switch (step)
                    {
                        case "hello": case "holster":
                            Knows(id, "police", "", $"a policeman taking an envelope on {EncounterPlace}, and the number on his collar", 600);
                            return Tell(who, "The envelope goes inside the tunic, behind the notebook. The other man's already walking. The policeman does up one button, and then another, and only then looks round to see who there is. There's you. \"Union dues,\" he says.", C("price", "They go up every year."), C("number", "What's that number on your collar?"), C("walk", "Goodnight, officer."));
                        case "price": r.Money += 300; r.Underworld.AddHeat(-.3f); return Ends(id, "He thinks about it, and undoes a button. Three dollars. \"You're Mercer,\" he says. \"I thought you'd be taller.\" You'll get a nod from him now, for what that's worth, and it's worth three dollars.", "was cut in");
                        case "number": r.Underworld.AddHeat(.5f); r.Name.Respect = Mathf.Min(10, r.Name.Respect + .2f); return Ends(id, "His hand goes up to it before he can stop it. \"You'll want to be careful, reading things,\" he says. He's young. He's gone red to the ears. You've got the number, and he's got your face.", "took his number");
                        default: return Ends(id, "\"Goodnight, sir,\" he says, from habit, and then hears himself.", "said goodnight");
                    }

                case "eviction":
                {
                    const int owes = 900;
                    switch (step)
                    {
                        case "hello": case "holster":
                            Knows(id, "eviction", "", $"a family put out on {EncounterPlace}, with the stove still warm", 300);
                            return Tell(who, "A bed, a wash-tub, a sewing machine, four chairs in a row as if for a photograph. The bailiff has a list and ticks it. A woman is sitting on one of the chairs in her good coat with a clock in her lap. \"It's eight-day,\" she tells you. \"It doesn't need winding till Sunday.\"", r.Money >= owes ? C("pay", $"What's owing? ({D(owes)})") : C("ask", "What's owing?"), C("carry", "Give a hand with the bed."), C("walk", "Walk on."));
                        case "ask": return Tell(who, "\"Nine dollars,\" says the bailiff. \"It's always about nine dollars.\"", C("carry", "Give a hand with the bed."), C("walk", "Walk on."));
                        case "pay":
                            if (r.Money < owes) return null;
                            r.Money -= owes; r.Name.Did("kindness", true, r.Night, "paying a stranger's rent");
                            Owed.Note(r.Night, "kindness", "", $"Somebody paid nine dollars on {EncounterPlace} and wouldn't give a name. They're saying it was Mercer. They're saying it can't have been.");
                            return Ends(id, "The bailiff unticks everything, from the bottom up. It takes four men to put back what it took four men to bring out, and one of them's the bailiff. She's still got the clock. \"Who do I say?\" she asks. You tell her it doesn't matter. \"It does,\" she says, quite sharply.", "paid the rent", "back");
                        case "carry": r.Name.Did("kindness", true, r.Night, "carrying a bed"); return Ends(id, "You take the other end of the bed. There's a cousin with a coal cart, and two rooms in Cicero, for now. You carry until there's nothing left but the marks where it stood. She gives you a nickel. You have to take it.", "carried the bed", "carry");
                        default: return Ends(id, "The four chairs are still in a row when you look back. A boy is sitting on the end one, doing his sums.", "walked on");
                    }
                }

                case "quay":
                    switch (step)
                    {
                        case "hello": case "holster":
                            Knows(id, "murder", EncounterBy, "what went off the quay in a tarpaulin", 1200);
                            return Tell(who, "It's about as long as a man, and it's been tied by somebody who knows knots. There's a flat-iron on the end of the rope. They've got it as far as the edge. \"You lost?\" says the one at the feet. You both notice that he's at the feet.", C("fish", "Just looking at the water."), C("what", "That's a lot of flat-iron."), C("walk", "Yes. Lost."));
                        case "what": return Tell(who, "\"Carpet,\" he says. There's a long time in which nobody says anything. The water slaps. \"There's fifteen dollars in it, not to like carpets.\"", C("money", "Never cared for them."), C("fight", "Set it down."), C("walk", "Walk away."));
                        case "money": r.Money += 1500; r.Name.Liking = Mathf.Max(-5, r.Name.Liking - .3f); return Ends(id, "Fifteen dollars. Then it goes, with less noise than you'd think. They take their hats off. It seems to be for him, and not for you.", "took the money", "splash");
                        case "fight": if (Seen.Get(id) is { } f) f.Outcome = "fought them"; return Tell(who, "He lets go of the feet.", C("bye", "Come on.")).Do("encounter", id + ":fight");
                        case "won": r.Name.Respect = Mathf.Min(10, r.Name.Respect + .5f); return Ends(id, "You cut the iron off, and turn back the canvas as far as the collar. A grey moustache, very neat. You leave him where the harbor police will walk past at six. Somebody combed that this morning.", "kept him out of the river", "kept");
                        case "lost": return Ends(id, "You hear it go, from where you're lying. You hear them put their hats back on.", "came off worse", "splash");
                        case "fish": return Ends(id, "\"It's all it's good for,\" he agrees. They wait, politely, for you to have finished looking.", "looked at the water", "splash");
                        default: return Ends(id, "\"Easily done,\" he says. \"In the dark.\" You're a good way off when you hear it.", "was lost", "splash");
                    }
            }
            return null;
        }
    }
}
