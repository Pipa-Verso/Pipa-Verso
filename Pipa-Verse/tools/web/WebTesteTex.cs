#if UNITY_EDITOR
using System.IO; using UnityEditor; using UnityEngine;
namespace PipaVerse.Web
{
    public static class WebTesteTex
    {
        public static void Lago()
        {
            const string p = "Assets/PipaVerse/Agua/Texturas/lago_distancia.png";
            AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate);
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
            var ti = (TextureImporter)AssetImporter.GetAtPath(p);
            var st = ti.GetPlatformTextureSettings("Standalone");
            File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/web/teste_lago.txt",
                $"alvo {EditorUserBuildSettings.activeBuildTarget} formato {t.format} {t.width}px; Standalone override {st.overridden} {st.format} {st.textureCompression}; tipo {ti.textureType}");
        }
    }
}
#endif
