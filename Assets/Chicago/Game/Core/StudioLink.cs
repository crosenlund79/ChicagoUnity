using System;

namespace Chicago
{
    /// <summary>
    /// U012: between the game and its Character Studio (the costume designer's scene, loaded over the title). The game cannot
    /// know the designer's code, which knows the game's; this is where they meet.
    /// </summary>
    public static class StudioLink
    {
        /// <summary>The designer was opened by the game: it is the Character Studio, keeps its files where the game reads them, and has a way back.</summary>
        public static bool FromGame;
        /// <summary>Back to the game (set by the game while the studio is open).</summary>
        public static Action Closed;

        public static void Close() => Closed?.Invoke();

        /// <summary>The studio while it is open (for the smoke checks, which cannot know its code).</summary>
        public static IStudio Open;

        public interface IStudio
        {
            /// <summary>0 Create citizen, 1 Named characters, 2 Manage.</summary>
            void Show(int page);
            void Named(string person);
            /// <summary>A new citizen begun from a ready-made person, named, given roles, saved and drawn; false if it was not.</summary>
            bool Citizen(string name, string from, string[] roles);
        }
    }
}
