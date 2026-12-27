using System;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace QuestMarkers
{
    internal sealed class MarkerFont
    {
        private const string FileName = "maschine-QuestMarkers-ChakraPetch.ttf";

        private readonly Action<string> logWarning;
        private TMP_FontAsset bundled;
        private bool tried;

        public MarkerFont(Action<string> logWarning)
        {
            this.logWarning = logWarning;
        }
        public TMP_FontAsset Get(bool wantBundled)
        {
            if (wantBundled)
            {
                if (!tried)
                {
                    tried = true;
                    try
                    {
                        bundled = create();
                    }
                    catch (Exception ex)
                    {
                        logWarning("The bundled font could not be loaded, the markers use the game's own ("
                            + ex.GetType().Name + ": " + ex.Message + ").");
                    }
                }
                if (bundled != null)
                    return bundled;
            }
            return TMP_Settings.defaultFontAsset;
        }

        private static TMP_FontAsset create()
        {
            string path = Path.Combine(BepInEx.Paths.CachePath, FileName);
            extract(path);
#if SPT50
            TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(path, 0, 72, 7, GlyphRenderMode.SDFAA, 1024, 1024,
                AtlasPopulationMode.Dynamic, true);
#else
            TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(new Font(path), 72, 7, GlyphRenderMode.SDFAA, 1024, 1024,
                AtlasPopulationMode.Dynamic, true);
#endif
            if (font == null)
                throw new InvalidOperationException("the game's text engine did not accept the file");

            font.name = "QuestMarkers Chakra Petch";
            font.hideFlags = HideFlags.HideAndDontSave;
            font.material.hideFlags = HideFlags.HideAndDontSave;
            font.atlasTexture.hideFlags = HideFlags.HideAndDontSave;
            font.material.SetFloat(ShaderUtilities.ID_FaceDilate, 0.07f);
            TMP_FontAsset own = TMP_Settings.defaultFontAsset;
            if (own != null)
            {
#if SPT50
                var fallbacks = new Il2CppSystem.Collections.Generic.List<TMP_FontAsset>();
#else
                var fallbacks = new System.Collections.Generic.List<TMP_FontAsset>();
#endif
                fallbacks.Add(own);
                font.fallbackFontAssetTable = fallbacks;
            }
            font.TryAddCharacters(" !\"#%&'()*+,-./0123456789:;?ABCDEFGHIJKLMNOPQRSTUVWXYZ[]_abcdefghijklmnopqrstuvwxyz\u2019\u2026", false);
            return font;
        }

        private static void extract(string path)
        {
            byte[] font;
            using (Stream stream = typeof(MarkerFont).Assembly.GetManifestResourceStream("QuestMarkers.font.ttf"))
            {
                if (stream == null)
                    throw new FileNotFoundException("embedded resource QuestMarkers.font.ttf");
                using (var copy = new MemoryStream())
                {
                    stream.CopyTo(copy);
                    font = copy.ToArray();
                }
            }
            if (File.Exists(path) && font.AsSpan().SequenceEqual(File.ReadAllBytes(path)))
                return;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, font);
        }
    }
}
