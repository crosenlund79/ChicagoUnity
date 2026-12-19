using System.Collections.Generic;
using System.Linq;

namespace Chicago.Simulation
{
    /// <summary>
    /// U010.5: the four places behind other places: the men on their doors, the bars inside, the bands. A door opens to a name
    /// the house knows, to a man who is somebody, or to a dollar; once it has, it knows Danny's face.
    /// </summary>
    public partial class Conversations
    {
        class Nightspot { public string Id, Name, Doorman, Hello, Known, NoLuck, Friend, FriendSays, Bar, BarHello, Band, BandHello, BandMore, About; }

        static readonly Nightspot[] Nightspots =
        {
            new()
            {
                Id = "backnumber", Name = "The Back Number", Doorman = "bn_door", Friend = "augie", FriendSays = "Augie at the Owl sent me.",
                Hello = "\"Alley's closed.\" He's sitting on a crate with a ball bat across his knees. Behind him, a long way down, somebody is playing a clarinet.",
                Known = "\"Evening.\" He moves the bat about an inch. For Knuckles that's a bow.", NoLuck = "\"Never heard of you. That's not an insult, I never hear of anybody.\"",
                Bar = "bn_bar", BarHello = "\"Rye, rye, or the other thing, which is rye.\" Whitey Novotny has sold cigars upstairs for eleven years. He's never smoked one.",
                Band = "bn_band", BandHello = "\"We came up from Memphis for two weeks.\" Ollie Crewe wipes down the clarinet. \"That was the year Dempsey lost.\"",
                BandMore = "\"Mister, everything you hear down here I made up, or I stole it so long ago it's mine.\"",
                About = "\"It's called the Back Number because that's what's in it. Old songs, old prices, old coppers who can't climb stairs any more.\""
            },
            new()
            {
                Id = "starchroom", Name = "The Starch Room", Doorman = "sr_door", Friend = "sal", FriendSays = "Sal from the barber shop said you'd know me.",
                Hello = "He stands up, and goes on standing up. \"Got a ticket? No ticket, no laundry.\" Through the sheets behind him the floor is thumping.",
                Known = "\"Mr. Mercer.\" Tiny holds a sheet aside with one finger.", NoLuck = "\"Sal says that about everybody. Sal's been told.\"",
                Bar = "sr_bar", BarHello = "\"What'll it be, and don't say the laundry.\" Dot Lacey pours without looking. \"You want your shirts done too, they're Tuesdays.\"",
                Band = "sr_band", BandHello = "Cass Whitlow shakes the water out of his horn. \"You dancing, or just standing on my time?\"",
                BandMore = "\"First chorus, everybody knows where they are. Third chorus, I don't know myself. That's the one they pay for.\"",
                About = "\"The boilers upstairs run till midnight, so nobody asks about the heat. After that nobody asks about anything.\""
            },
            new()
            {
                Id = "topcushion", Name = "The Top Cushion", Doorman = "tc_door", Friend = "rourke", FriendSays = "I'm Rourke's man. You want to ask him?",
                Hello = "\"Tables are round the front.\" He's chalking a cue that has never been near a table. The ceiling is stamping its feet.",
                Known = "\"Danny! Up you go. Mind the third step, it talks.\"", NoLuck = "\"Rourke's got a lot of men this week.\"",
                Bar = "tc_bar", BarHello = "\"Highball, gin fizz, or the truth. The truth's extra.\" Hal Brandt has a clean towel over each shoulder.",
                Band = "tc_band", BandHello = "Lester Boone bows from the waist. \"Six pieces, three sets, and no waltzes after midnight. It's in the contract.\"",
                BandMore = "\"You hear the boys downstairs missing their shots? That's us. The house takes ten per cent.\"",
                About = "\"Eleven years over a pool hall. You know what the coppers say when they hear a band? 'Somebody's got a radio.'\""
            },
            new()
            {
                Id = "hothouse", Name = "The Hothouse", Doorman = "hh_door", Friend = "odette", FriendSays = "Madame Lavigne speaks well of your lilies.",
                Hello = "A white flower, a white shirt, a voice like a closed drawer. \"The shop opens at nine, sir. Was it for a funeral?\"",
                Known = "\"Mr. Mercer. How nice. Do mind the orchids.\"", NoLuck = "\"Madame Lavigne speaks well of a great many things, sir.\"",
                Bar = "hh_bar", BarHello = "\"Monsieur.\" Marcel was born in Cicero, and has been French since 1926. \"The champagne is real. Please do not ask about the rest.\"",
                Band = "hh_band", BandHello = "Vera Lund takes the reed from her lips. \"They talk all the way through it, up here. I play for the waiters.\"",
                BandMore = "\"I studied. Seven years. And then I heard a fellow in a cellar on Marlowe Avenue, and I could have thrown it all in the lake.\"",
                About = "\"Judges, monsieur. A commissioner. The lady by the palm is a bishop's sister. It is the safest room in Chicago, and so it is the dullest.\""
            }
        };

        /// <summary>What it costs a stranger.</summary>
        const int DoorMoney = 100;

        static Nightspot SpotOf(string who) => System.Array.Find(Nightspots, n => n.Doorman == who || n.Bar == who || n.Band == who);

        public static string NightName(string who) => who switch
        {
            "bn_door" => "Knuckles", "sr_door" => "Tiny", "tc_door" => "Mickey the Cue", "hh_door" => "Mr. Pym", "bn_bar" => "Whitey Novotny", "sr_bar" => "Dot Lacey", "tc_bar" => "Hal Brandt", "hh_bar" => "Marcel",
            "bn_band" => "Ollie Crewe", "sr_band" => "Cass Whitlow", "tc_band" => "Lester Boone", "hh_band" => "Vera Lund", _ => who
        };

        Page Nightly(string who, string step, TalkContext x)
        {
            var n = SpotOf(who);
            if (n == null) return null;
            Page Say(string text, params Choice[] c) { var p = Tell(who, text, c); p.Speaker = NightName(who); return p; }
            if (who == n.Band)
                return step switch
                {
                    "more" => Say(n.BandMore),
                    "tip" when r.Money >= 50 => Hat(Say("The half dollar goes into the hat without touching the sides. \"That's a chorus for you, friend.\"")),
                    "tip" => Say("You haven't got it. They've seen that before, too."),
                    _ => Say(n.BandHello, C("more", "That last number. What was it?"), C("tip", "Here's something for the hat (50 cents)."))
                };
            if (who == n.Bar)
                return step switch
                {
                    "about" => Say(n.About),
                    "news" => Say($"\"{Town(who)}\""),
                    _ => Say(n.BarHello, C("news", "What do you hear?"), C("about", "Nice place. How'd it come to be here?"))
                };
            if (r.Doors.Contains(n.Id)) return Say(step == "busy" ? "\"You've been told.\"" : n.Known);
            switch (step)
            {
                case "friend":
                    bool good = r.Memory.Attitude(n.Friend, r.Night).x <= 3 && !(n.Friend == "rourke" && r.Boss.Ban);
                    return good ? Let(n, Say(n.Friend == "rourke" ? "He thinks about asking Rourke. He thinks about it for perhaps a second. \"No need to bother him. Go on through.\"" : "He looks you over again, from the hat down. \"Why didn't you say so? Go on through.\"")) : Say(n.NoLuck, C("pay", "Would a dollar know me?"));
                case "name":
                    return Let(n, Say("\"Mercer.\" It takes him a moment, and then he's on his feet. \"No offence, Mr. Mercer. You ought to have sent word.\""));
                case "pay":
                    if (r.Money < DoorMoney) return Say("\"A dollar would. You're short of one.\"");
                    r.Money -= DoorMoney;
                    return Let(n, Say("It's gone before you've finished holding it out. \"Evening, friend. Never seen you before, and I'll know you next time.\""));
            }
            var o = new List<Choice>();
            if (x.Friends.Contains(n.Friend)) o.Add(C("friend", n.FriendSays));
            if (r.Name.Respect >= 4f || r.Mercer.Standing == "own") o.Add(C("name", "Danny Mercer. You'll have heard of me."));
            o.Add(C("pay", "A dollar says I'm a friend of the house."));
            return Say(n.Hello, o.Take(3).ToArray());
        }

        Page Let(Nightspot n, Page p)
        {
            if (!r.Doors.Contains(n.Id)) r.Doors.Add(n.Id);
            p.Choices[^1].Text = "Go on through.";
            return p.Do("door", n.Id);
        }

        Page Hat(Page p) { r.Money -= 50; return p; }
    }
}
