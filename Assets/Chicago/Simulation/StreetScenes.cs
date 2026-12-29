using System.Collections.Generic;
using System.Linq;

namespace Chicago.Simulation
{
    /// <summary>
    /// U004: small things that happen in the street whether Danny is there or not - a fare dispute, dropped parcels, a
    /// boy calling his dog, a temperance man on a crate, a drunk singing after hours. Each plays out by itself and ends by
    /// itself; Danny may walk on, or step in where one of the people can be spoken to (E). Nothing in them punishes him
    /// for walking past, and what pays is paid once. The scripts are pure data, played by the game (Scenes.cs).
    /// </summary>
    public static class StreetScenes
    {
        /// <summary>A beat of a scene: at T seconds, Who does What (say a line, a gesture, walk to an offset, leave).</summary>
        public class Beat
        {
            public float T;
            public string Who, What, Text;
            public float X, Y;
            public Beat(float t, string who, string what, string text = "", float x = 0, float y = 0) { T = t; Who = who; What = what; Text = text; X = x; Y = y; }
        }

        public class Scene
        {
            public string Id, Title;
            public (string role, string look, float x, float y)[] Cast;
            public Beat[] Script;
            /// <summary>The one Danny can talk to ("" none) and what the prompt says.</summary>
            public string Talker = "", Prompt = "";
            public int From = 0, To = 24 * 60;   // minutes of the day it can happen in
            public bool Dry;                     // only out of the rain
            public int Every = 2;                // nights between two of the same
        }

        static Beat B(float t, string who, string what, string text = "", float x = 0, float y = 0) => new(t, who, what, text, x, y);
        static (string, string, float, float) R(string role, string look, float x, float y = 0) => (role, look, x, y);

        public static readonly Scene[] All =
        {
            new() { Id = "fare", Title = "a fare dispute", From = 18 * 60, To = 26 * 60,
                Cast = new[] { R("cabbie", "characters/clerk", -16), R("fare", "characters/patron_man", 16) },
                Script = new[] { B(0, "cabbie", "say", "That's thirty cents, mister."), B(0, "cabbie", "act", "talk"), B(3, "fare", "say", "Thirty! For four blocks?"),
                    B(6, "cabbie", "say", "Four blocks and the meter, pal."), B(9, "fare", "say", "Here. Keep the change, you robber."), B(10, "fare", "leave"), B(12, "cabbie", "say", "Swell. A nickel tip.") , B(13, "cabbie", "leave") } },
            new() { Id = "parcels", Title = "dropped parcels", From = 9 * 60, To = 21 * 60, Talker = "lady", Prompt = "Help her with the parcels",
                Cast = new[] { R("lady", "characters/lady", 0) },
                Script = new[] { B(0, "lady", "act", "slump"), B(0, "lady", "say", "Oh, no. Oh, look at that."), B(9, "lady", "say", "The oranges are all over the sidewalk."),
                    B(22, "lady", "say", "Never mind. I've got them. Nobody helps anybody anymore."), B(24, "lady", "leave") } },
            new() { Id = "dog", Title = "a boy calling his dog", From = 8 * 60, To = 20 * 60, Talker = "boy", Prompt = "Talk to the boy",
                Cast = new[] { R("boy", "characters/boy", 0) },
                Script = new[] { B(0, "boy", "say", "Rags! Here, Rags!"), B(6, "boy", "say", "Rags! Come on, boy!"), B(12, "boy", "glance"), B(16, "boy", "say", "There you are! Bad dog! Come here!"), B(17, "boy", "run") } },
            new() { Id = "temperance", Title = "a temperance man", From = 10 * 60, To = 18 * 60, Dry = true, Talker = "preacher", Prompt = "Talk to the temperance man",
                Cast = new[] { R("preacher", "characters/patron_man", 0), R("heckler", "characters/worker", 40, 22) },
                Script = new[] { B(0, "preacher", "act", "talk"), B(0, "preacher", "say", "Brothers! The saloon is the devil's own parlour!"), B(6, "heckler", "say", "Says you, pal!"),
                    B(9, "preacher", "say", "Every bottle in this city is a widow's tear!"), B(14, "heckler", "say", "Then pour me a tear, preacher!"), B(15, "heckler", "act", "cheer"),
                    B(18, "heckler", "leave"), B(24, "preacher", "say", "The vote is coming, friends. Repeal will not save you."), B(30, "preacher", "leave") } },
            new() { Id = "singer", Title = "a drunk singing after hours", From = 60, To = 4 * 60, Talker = "drunk", Prompt = "Talk to the drunk",
                Cast = new[] { R("drunk", "characters/worker", 0), R("copper", "characters/police", 120, 30) },
                Script = new[] { B(0, "drunk", "act", "dance"), B(0, "drunk", "say", "(singing) Oh, the moon on the river, the moon on the river..."), B(7, "drunk", "say", "(singing) ...and my sweetheart's gone to Gary..."),
                    B(10, "copper", "walk", "", 20, 0), B(14, "copper", "say", "All right, Caruso. Home with you."), B(17, "drunk", "say", "Officer! You've got a beautiful face."), B(20, "copper", "say", "Home. Now."), B(22, "drunk", "leave"), B(24, "copper", "leave") } },
            new() { Id = "shine", Title = "a shoeshine boy", From = 8 * 60, To = 20 * 60, Dry = true, Talker = "boy", Prompt = "Talk to the shoeshine boy", Every = 1,
                Cast = new[] { R("boy", "characters/boy", 0) },
                Script = new[] { B(0, "boy", "say", "Shine, mister? Nickel a shine!"), B(8, "boy", "say", "Shine 'em up! Best shine on the avenue!"), B(25, "boy", "say", "Nobody wants a shine tonight."), B(27, "boy", "leave") } },
            new() { Id = "flowers", Title = "a flower seller", From = 18 * 60, To = 23 * 60, Dry = true, Talker = "seller", Prompt = "Talk to the flower seller", Every = 1,
                Cast = new[] { R("seller", "characters/lady", 0) },
                Script = new[] { B(0, "seller", "say", "Carnations! Carnations for your best girl!"), B(9, "seller", "say", "A dime a bloom! Make her smile tonight!"), B(26, "seller", "leave") } },
            new() { Id = "pickpocket", Title = "a pickpocket", From = 10 * 60, To = 22 * 60, Talker = "mark", Prompt = "Talk to the man",
                Cast = new[] { R("mark", "characters/patron_man", 0), R("kid", "characters/boy", -30, 10) },
                Script = new[] { B(0, "kid", "walk", "", 4, 4), B(2, "kid", "run"), B(3, "mark", "act", "flinch"), B(3.5f, "mark", "say", "My wallet! Stop! Stop, thief!"),
                    B(8, "mark", "say", "Seven dollars and my mother's picture. Damn it."), B(20, "mark", "say", "Where's a cop when you want one."), B(22, "mark", "leave") } },
            new() { Id = "monte", Title = "three-card monte", From = 12 * 60, To = 23 * 60, Dry = true, Talker = "sharp", Prompt = "Watch the card game",
                Cast = new[] { R("sharp", "characters/rival", 0), R("mark", "characters/clerk", 22, 10) },
                Script = new[] { B(0, "sharp", "act", "talk"), B(0, "sharp", "say", "Find the lady, find the lady. Every one a winner."), B(6, "mark", "say", "That one! The middle!"),
                    B(8, "sharp", "say", "Ooh, so close, friend. Again?"), B(10, "mark", "act", "slump"), B(12, "mark", "say", "I had it. I had it!"), B(16, "mark", "leave"),
                    B(30, "sharp", "say", "Find the lady! Who's next?"), B(40, "sharp", "leave") } },
            new() { Id = "quarrel", Title = "a couple quarrelling", From = 20 * 60, To = 26 * 60,
                Cast = new[] { R("him", "characters/patron_man", -12), R("her", "characters/patron_woman", 12) },
                Script = new[] { B(0, "her", "say", "You said eight o'clock, Harold. Eight!"), B(0, "her", "act", "talk"), B(4, "him", "say", "The streetcar, Dot. The streetcar broke down."),
                    B(8, "her", "say", "Don't you 'Dot' me."), B(11, "her", "leave"), B(12, "him", "act", "slump"), B(14, "him", "say", "Dot! Dorothy, wait!"), B(15, "him", "run") } },
            new() { Id = "corner", Title = "newsboys squabbling", From = 7 * 60, To = 19 * 60,
                Cast = new[] { R("a", "characters/boy", -12), R("b", "characters/boy", 12) },
                Script = new[] { B(0, "a", "say", "This here's my corner!"), B(3, "b", "say", "Says who?"), B(5, "a", "act", "flinch"), B(5, "b", "act", "flinch"),
                    B(6, "a", "say", "Says Mickey Dolan, that's who!"), B(9, "b", "say", "Aw, keep your lousy corner."), B(10, "b", "leave"), B(12, "a", "act", "cheer"), B(18, "a", "leave") } },
            new() { Id = "shift", Title = "the night shift going home", From = 5 * 60, To = 7 * 60 + 30,
                Cast = new[] { R("a", "characters/worker", -10), R("b", "characters/worker", 10) },
                Script = new[] { B(0, "a", "act", "talk"), B(0, "a", "say", "...and the foreman says, 'Kowalski, you call that a weld?'"), B(5, "b", "say", "Ha! What'd you tell him?"),
                    B(8, "a", "say", "I told him it's a weld till it ain't."), B(10, "a", "greet", "Morning."), B(12, "a", "leave"), B(12, "b", "leave") } },
            new() { Id = "busker", Title = "a harmonica player", From = 16 * 60, To = 23 * 60, Dry = true, Talker = "busker", Prompt = "Listen to the harmonica player", Every = 1,
                Cast = new[] { R("busker", "characters/worker", 0) },
                Script = new[] { B(0, "busker", "act", "talk"), B(0, "busker", "say", "(a harmonica, wheezing out a slow blues)"), B(12, "busker", "say", "(the same blues, slower)"), B(30, "busker", "leave") } },
            new() { Id = "moveon", Title = "a copper moving a man along", From = 18 * 60, To = 27 * 60,
                Cast = new[] { R("loiterer", "characters/worker", 0), R("copper", "characters/police", 26, 6) },
                Script = new[] { B(0, "copper", "say", "Move along, you. No loitering on my beat."), B(3, "loiterer", "say", "I'm waiting on a fella, officer."), B(6, "copper", "say", "Wait on him somewhere else."),
                    B(8, "loiterer", "act", "slump"), B(9, "loiterer", "leave"), B(12, "copper", "leave") } },
            new() { Id = "ladies", Title = "two women passing on the talk", From = 9 * 60, To = 19 * 60, Dry = true,
                Cast = new[] { R("a", "characters/lady", -10), R("b", "characters/lady", 10) },
                Script = new[] { B(0, "a", "act", "talk"), B(0, "a", "say", "@talk"), B(6, "b", "say", "No! Well, I never."), B(9, "a", "say", "That's what Mrs. Kowalski said, and she'd know."), B(13, "a", "leave"), B(13, "b", "leave") } },
            new() { Id = "breadline", Title = "a man asking for a dime", From = 7 * 60, To = 22 * 60, Talker = "man", Prompt = "Talk to the man",
                Cast = new[] { R("man", "characters/worker", 0) },
                Script = new[] { B(0, "man", "say", "Mister? A dime for a cup of coffee?"), B(10, "man", "say", "A nickel, then. Anything."), B(22, "man", "act", "slump"), B(24, "man", "leave") } },
        };

        public static Scene Get(string id) => All.FirstOrDefault(s => s.Id == id);

        /// <summary>What the two women are saying: a piece of talk the street has heard (Sal's chair hears everything), told as gossip.</summary>
        public static string StreetTalk(Rackets r)
        {
            // U015: who is behind, who has gone, what they are pulling down: as good as a wedding
            if (r.Debts.Fresh(r.Night) is { Told: false } owed) { owed.Told = true; return "Did you hear? " + owed.Text; }
            var item = r.Rumours.KnownTo("sal").FirstOrDefault(i => i.Night >= r.Night - 2);
            if (item == null) return "Did you hear? The Murphy girl's getting married. To the iceman!";
            return item.Kind switch
            {
                "shot" or "job_killed" => "Did you hear? There was shooting again. Right here, in our neighbourhood!",
                "arrested" => "Did you hear? They took that Mercer fellow in. Rourke's boy.",
                "cafe_blast" => "Did you hear? Somebody shot out the windows at Rosie's. In broad daylight!",
                "cards_won" => "Did you hear? Somebody won a fortune at cards over the Copper Owl.",
                "cards_lost" => "Did you hear? Rourke's boy lost his shirt at cards, they say.",
                "job_beaten" or "freight_beaten" => "Did you hear? A man got beat something terrible, over by the garage.",
                _ => "Did you hear? Things going on at the Copper Owl. Things I couldn't repeat."
            };
        }
    }

    public partial class Conversations
    {
        /// <summary>The people in a street scene who can be spoken to. Paid once (Rackets.Scenes), never punished for walking on.</summary>
        Page Scene(string who, string step, TalkContext x)
        {
            string id = who.Substring(6);
            r.Scenes.TryGetValue(id, out var rec);
            bool paidBefore = rec != null && rec.Outcome != "" && rec.Night == r.Night;
            Page Do(string outcome, string text) { var p = P(who, text); p.Do("scene", outcome); p.Speaker = SceneSpeaker(id); return p; }
            Page Ask(string text, params Choice[] c) { var p = P(who, text, c); p.Speaker = SceneSpeaker(id); return p; }
            Page Pay(int cents, string outcome, string text) => r.Money < cents ? Ask("(Your pockets are empty.)") : Pay2(cents, outcome, text);
            Page Pay2(int cents, string outcome, string text) { r.Money -= cents; return Do(outcome, text); }
            switch (id + ":" + step)
            {
                case "parcels:hello": return paidBefore ? Ask("Thank you again, young man.") : Ask("Oh! I'm all thumbs tonight. The bag split.", C("help", "Let me get those for you."), C("bye", "(Walk on.)"));
                case "parcels:help": return Do("helped", "Why, thank you. There's still gentlemen in Riverside. My Walter was the same.");
                case "dog:hello": return Ask("Mister, you seen a little dog? Brown and white, one ear up?", C("look", "I'll keep an eye out, kid."), C("bye", "Haven't seen him."));
                case "dog:look": return Do("looked", "Thanks, mister! His name's Rags. He comes if you whistle.");
                case "temperance:hello": return Ask("Brother! Will you take the pledge? A pamphlet, for a nickel, to save your soul.", C("buy", $"Give me a pamphlet. ({D(5)})"), C("bye", "Go home, preacher."));
                case "temperance:buy": return Pay(5, "pamphlet", "Bless you, sir. Read it twice. And stay out of the Copper Owl.");
                case "singer:hello": return Ask("Pal! Pal. You're my pal. You got a nickel for a cup of coffee?", C("give", $"Here. Get some coffee. ({D(5)})"), C("bye", "Go home, friend."));
                case "singer:give": return Pay(5, "coffee", "God bless you. God bless you and your beautiful face.");
                case "shine:hello": return Ask("Shine, mister? Nickel a shine. Them shoes are crying out.", C("shine", $"Go on, then. ({D(5)})"), C("bye", "Not tonight, kid."));
                case "shine:shine": return Pay(5, "shined", "There. Like a mirror, mister. You could shave in 'em.");
                case "flowers:hello": return Ask("A carnation, sir? For your best girl. A dime a bloom.", C("buy", $"One carnation. ({D(10)})"), C("bye", "No, thanks."));
                case "flowers:buy": return Pay(10, "carnation", "There you are. Red for a sweetheart. She's a lucky one.");
                case "pickpocket:hello": return Ask("Did you see him? A kid in a cap. Took my wallet clean out of my coat!", C("which", "Which way did he go?"), C("bye", "Didn't see a thing."));
                case "pickpocket:which": return Do("asked", "Toward the river, I think. Ah, it's no use. He's gone. Seven dollars.");
                case "monte:hello": return Ask("Find the lady, friend. Two bits to play, double if you find her.", C("play", $"Deal me in. ({D(25)})"), C("cheat", "Your game's crooked, pal."), C("bye", "(Walk on.)"));
                case "monte:play": return Pay(25, "played", "There she is... ooh, no. The king. So close, friend! Again?");
                case "monte:cheat": return paidBefore ? Ask("You again. I'm going, I'm going.") : Do("called", "Crooked? Nobody ever... all right, all right. I'm packing up. No hard feelings.");
                case "busker:hello": return Ask("(He plays on, his eyes closed. There's a cap on the sidewalk with three pennies in it.)", C("give", $"Drop a nickel in the cap. ({D(5)})"), C("bye", "(Walk on.)"));
                case "busker:give": return Pay(5, "tipped", "(He nods without stopping. The blues gets a little brighter.)");
                case "breadline:hello": return Ask("A dime, mister? I was a riveter. Six years. Now look at me.", C("give", $"Here's a dime. ({D(10)})"), C("bye", "Sorry, pal."));
                case "breadline:give": return Pay(10, "gave", "Thank you. Thank you. I'll pay it back, I swear it.");
            }
            return null;
        }

        static string SceneSpeaker(string id) => id switch
        {
            "parcels" => "A woman with parcels", "dog" => "A boy", "temperance" => "The temperance man", "singer" => "A drunk", "shine" => "The shoeshine boy",
            "flowers" => "The flower seller", "pickpocket" => "A man", "monte" => "The card sharp", "busker" => "The harmonica player", "breadline" => "A man", _ => "Somebody"
        };
    }
}
