using UnityEditor;
using UnityEngine;

namespace Chicago.EditorTools
{
    /// <summary>Import settings for the game's own art and sound, so a dropped-in file is always right.</summary>
    public class ChicagoImport : AssetPostprocessor
    {
        const string Art = "Assets/Chicago/Resources/Art/", Audio = "Assets/Chicago/Resources/Audio/";

        public override uint GetVersion() => 1;

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Art)) return;
            var t = (TextureImporter)assetImporter;
            t.textureType = TextureImporterType.Default;
            t.npotScale = TextureImporterNPOTScale.None;
            t.mipmapEnabled = false;
            t.filterMode = FilterMode.Bilinear;
            t.alphaIsTransparency = true;
            t.isReadable = false;
            t.maxTextureSize = 4096;
            // the painted figures' sheets are the bulk of the memory, and U008.5's cars' details (six sizes); everything else
            // stays exact, the pixel people too (as the lab keeps them)
            t.textureCompression = (assetPath.Contains("/people/") && !assetPath.Contains("/px/")) || assetPath.Contains("/px/cars/") ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
            if (!assetPath.StartsWith(Art + "map/")) return;
            // U005: the printed map is seen from near and from far; its sheets are large, its badges small
            t.mipmapEnabled = true;
            t.filterMode = FilterMode.Trilinear;
            t.wrapMode = assetPath.EndsWith("/paper.png") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            if (!assetPath.Contains("/icon_")) t.textureCompression = assetPath.Contains("/atlas_") ? TextureImporterCompression.Compressed : TextureImporterCompression.CompressedHQ;
        }

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Audio)) return;
            var a = (AudioImporter)assetImporter;
            string name = assetPath.Substring(Audio.Length);
            bool music = name.StartsWith("music/"), bed = name.StartsWith("ambience/"), voice = name.StartsWith("voice/");
            var s = a.defaultSampleSettings;
            s.loadType = music ? AudioClipLoadType.Streaming : bed || voice ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = music || bed || voice ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
            s.quality = .7f;
            a.defaultSampleSettings = s;
            a.loadInBackground = music || bed || voice;
        }
    }
}
