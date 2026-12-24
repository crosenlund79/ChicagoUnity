using UnityEngine;

namespace Chicago
{
    /// <summary>The player's own settings, kept between games.</summary>
    public class Options
    {
        public float Master = .9f, Music = .8f, Effects = 1f, Street = .9f, Voices = 1f, Vehicles = 1f, Weather = 1f, Interface = .8f, Brightness = 1f, Noir = 1f;
        public bool Fullscreen = true;
        /// <summary>U014: places sounds round the head (Steam Audio's HRTF: best with headphones), or only left and right.</summary>
        public bool Headphones = true;
        /// <summary>U008.5: the player's zoom (1: the game's own framing) and how large the cars are drawn (% of the lab's baseline; 150 is the game's).</summary>
        public float Zoom = 1f;
        public int CarSize = 150;
        /// <summary>U010.5: how much wider (over 1) or closer the little map shows the streets, whatever the view's own zoom.</summary>
        public float MapZoom = 1f;

        public static Options Load()
        {
            var o = new Options();
            string s = PlayerPrefs.GetString("options", "");
            if (s != "") JsonUtility.FromJsonOverwrite(s, o);
            return o;
        }

        public void Save() { PlayerPrefs.SetString("options", JsonUtility.ToJson(this)); PlayerPrefs.Save(); }

        public void Apply(Sounds sounds, SkyView sky)
        {
            AudioListener.volume = Master;
            sounds.Volumes[(int)Bus.Music] = Music;
            sounds.Volumes[(int)Bus.Effects] = Effects;
            sounds.Volumes[(int)Bus.Street] = Street;
            sounds.Volumes[(int)Bus.Voice] = Voices;
            sounds.Volumes[(int)Bus.Vehicles] = Vehicles;
            sounds.Volumes[(int)Bus.Weather] = Weather;
            sounds.Volumes[(int)Bus.Interface] = Interface;
            SteamAudio.SteamAudioSettings.Singleton.hrtfDisabled = !Headphones;
            sky.Brightness = Brightness;
            sky.Noir = Noir;
        }

        public void ApplyScreen()
        {
            if (Application.isEditor || Screen.fullScreen == Fullscreen) return;
            if (Fullscreen) Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
            else Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
        }
    }
}
