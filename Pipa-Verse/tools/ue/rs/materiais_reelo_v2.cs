// [05/10/2026] Atualiza as texturas dos materiais do mapa novo (Assets/PipaVerse/Cenario/ReeloCity/Materiais) a partir de tools/uniao/unity/materiais_v2.json
// (texturas com nome unico u_*; corrige arvores rosa: varias texturas embutidas iam para o mesmo Image_0.png). So texturas: cor/normal/emissao.
using UnityEngine; using UnityEditor; using System.Linq; using Newtonsoft.Json.Linq;
public static class Script {
    const string ASSETS = "Assets/PipaVerse/Cenario/ReeloCity/";
    static string Limpo(string s) { var sb = new System.Text.StringBuilder(); foreach (var c in s) sb.Append(char.IsLetterOrDigit(c) || c == '_' || c == '-' || c == '.' ? c : '_'); return sb.ToString(); }
    static void Normal(string caminho, bool altura, float f) {
        var imp = AssetImporter.GetAtPath(caminho) as TextureImporter; if (imp == null) return; bool mud = false;
        if (imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; mud = true; }
        if (altura && !imp.convertToNormalmap) { imp.convertToNormalmap = true; imp.heightmapScale = Mathf.Clamp(0.05f * f, 0.01f, 0.1f); mud = true; }
        if (mud) imp.SaveAndReimport();
    }
    public static string Run() {
        if (EditorApplication.isPlaying) return "ERRO: em Play";
        AssetDatabase.Refresh();
        var J = JObject.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/uniao/unity/materiais_v2.json"));
        int n = 0, mud = 0, faltam = 0;
        foreach (var kv in J) {
            var info = (JObject)kv.Value; var m = AssetDatabase.LoadAssetAtPath<Material>(ASSETS + "Materiais/" + Limpo(kv.Key) + ".mat"); if (m == null) continue; n++;
            float f = info["normal_forca"] != null ? (float)info["normal_forca"] : 1f;
            if (info["img"] != null) {
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>((string)info["img"]); if (t == null) faltam++;
                else if (m.GetTexture("_BaseMap") != t) { m.SetTexture("_BaseMap", t); mud++; }
            }
            string ni = info["normal"] != null ? (string)info["normal"] : info["altura"] != null ? (string)info["altura"] : null;
            if (ni != null) { Normal(ni, info["altura"] != null && info["normal"] == null, f); var nt = AssetDatabase.LoadAssetAtPath<Texture2D>(ni); if (nt != null && m.GetTexture("_BumpMap") != nt) { m.SetTexture("_BumpMap", nt); m.EnableKeyword("_NORMALMAP"); mud++; } }
            if (info["emissao"] != null) { var et = AssetDatabase.LoadAssetAtPath<Texture2D>((string)info["emissao"]); if (et != null && m.GetTexture("_EmissionMap") != et) { m.SetTexture("_EmissionMap", et); mud++; } }
            EditorUtility.SetDirty(m);
        }
        AssetDatabase.SaveAssets();
        return $"materiais {n}, texturas trocadas {mud}, texturas nao achadas {faltam}";
    }
}
