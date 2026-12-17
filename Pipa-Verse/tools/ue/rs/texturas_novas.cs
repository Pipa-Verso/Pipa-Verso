// [07/10/2026] Texturas novas do Eduardo + menos brilho em tudo ("tirar o aspecto plástico").
//  • asfalto -> CityStreetAsphaltGenericClean001; tijolo à vista e muros -> BrickWallReclaimed_8320; terra -> GroundDirtRocky020
//    (Texturas/Novas, 2K). Triplanar (PipaVerse/Triplanar): _MapaCor/_MapaNormal/_MapaRugosidade; Lit: _BaseMap/_BumpMap.
//  • brilho: Lit _Smoothness <= 0,12 (vidro/água ficam), metálico <= 0,2 (exceto metal); Triplanar _SuavidadeMax 0,12.
// Valores antigos em tools/malha/unity/texturas_desfazer.json. Só fora do Play.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq; using System.Text.RegularExpressions;
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    const string T = "Assets/PipaVerse/Texturas/Novas/";
    AssetDatabase.Refresh();
    foreach (var n in new[] { "asfalto", "tijolo", "terra", "fachada" }) {
        var p = T + n + "_normal" + (n == "tijolo" || n == "fachada" ? ".png" : ".jpg"); var imp = (TextureImporter)AssetImporter.GetAtPath(p);
        if (imp && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; imp.SaveAndReimport(); }
        var pr = (TextureImporter)AssetImporter.GetAtPath(T + n + "_rugosidade.jpg"); if (pr && pr.sRGBTexture) { pr.sRGBTexture = false; pr.SaveAndReimport(); }
        var pc = (TextureImporter)AssetImporter.GetAtPath(T + n + "_cor.jpg"); if (pc && pc.maxTextureSize < 4096) { pc.maxTextureSize = 4096; pc.SaveAndReimport(); }
    }
    Texture2D Tx(string n, string ext = ".jpg") => AssetDatabase.LoadAssetAtPath<Texture2D>(T + n + ext);
    var tex = new Dictionary<string, (Texture2D cor, Texture2D nrm, Texture2D rug, float metros)> {
        { "asfalto", (Tx("asfalto_cor"), Tx("asfalto_normal"), Tx("asfalto_rugosidade"), 4f) },
        { "tijolo", (Tx("tijolo_cor"), Tx("tijolo_normal", ".png"), Tx("tijolo_rugosidade"), 2.5f) },
        { "terra", (Tx("terra_cor"), Tx("terra_normal"), Tx("terra_rugosidade"), 5f) } };
    var mats = new HashSet<Material>();
    foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) foreach (var m in r.sharedMaterials) if (m && AssetDatabase.Contains(m)) mats.Add(m);
    foreach (var g in Resources.LoadAll<GameObject>("Trafego")) foreach (var r in g.GetComponentsInChildren<Renderer>(true)) foreach (var m in r.sharedMaterials) if (m && AssetDatabase.Contains(m)) mats.Add(m);
    var desf = new JObject(); int nTroca = 0, nBrilho = 0; var trocados = new List<string>();
    string Tipo(Material m) {
        var n = m.name.ToLower();
        if (Regex.IsMatch(n, "asfalt|asphalt")) return "asfalto";
        if (Regex.IsMatch(n, "^tri_tijolo|^ln_muro$")) return "tijolo";
        if (Regex.IsMatch(n, "^tri_terra|^terra$|^ln_terra$|^terra_canteiro")) return "terra";
        return null;
    }
    foreach (var m in mats) {
        if (m.shader.name.StartsWith("Genies") || m.shader.name.Contains("Agua") || m.shader.name.Contains("Water")) continue;
        var o = new JObject(); string tipo = Tipo(m); bool tri = m.shader.name == "PipaVerse/Triplanar";
        foreach (var pn in new[] { "_MapaCor", "_MapaNormal", "_MapaRugosidade", "_BaseMap", "_BumpMap" })
            if (m.HasProperty(pn)) { var t = m.GetTexture(pn); o[pn] = t ? AssetDatabase.GetAssetPath(t) : ""; }
        foreach (var pn in new[] { "_Smoothness", "_Metallic", "_SuavidadeMax", "_Metros" }) if (m.HasProperty(pn)) o[pn] = m.GetFloat(pn);
        if (m.HasProperty("_BaseColor")) o["_BaseColor"] = m.GetColor("_BaseColor").ToString("R");
        bool mudou = false;
        if (tipo != null) {
            var tx = tex[tipo];
            if (tri) { m.SetTexture("_MapaCor", tx.cor); m.SetTexture("_MapaNormal", tx.nrm); m.SetTexture("_MapaRugosidade", tx.rug); m.SetFloat("_Metros", tx.metros); if (m.HasProperty("_Cor")) m.SetColor("_Cor", Color.white); }
            else if (m.HasProperty("_BaseMap")) { m.SetTexture("_BaseMap", tx.cor); m.SetTexture("_MainTex", tx.cor); m.SetTexture("_BumpMap", tx.nrm); m.EnableKeyword("_NORMALMAP"); if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white); }
            nTroca++; trocados.Add(m.name + "->" + tipo); mudou = true;
        }
        var nome = m.name.ToLower();
        bool brilhoso = Regex.IsMatch(nome, "vidro|glass|agua|water|espelh|cromo|chrome|lampada|foco|sem_");
        bool metal = Regex.IsMatch(nome, "metal|ferro|steel|alumin|aco|aço|grade|poste");
        if (!brilhoso) {
            if (m.HasProperty("_Smoothness") && m.GetFloat("_Smoothness") > (metal ? 0.3f : 0.12f)) { m.SetFloat("_Smoothness", metal ? 0.3f : 0.12f); mudou = true; nBrilho++; }
            if (m.HasProperty("_Metallic") && !metal && m.GetFloat("_Metallic") > 0.2f) { m.SetFloat("_Metallic", 0.2f); mudou = true; }
            if (m.HasProperty("_SuavidadeMax") && m.GetFloat("_SuavidadeMax") > 0.12f) { m.SetFloat("_SuavidadeMax", metal ? 0.3f : 0.12f); mudou = true; nBrilho++; }
            if (m.HasProperty("_GlossMapScale") && m.GetFloat("_GlossMapScale") > 0.12f) { m.SetFloat("_GlossMapScale", 0.12f); mudou = true; }
        }
        if (mudou) { desf[AssetDatabase.GetAssetPath(m) + "#" + m.name] = o; EditorUtility.SetDirty(m); }
    }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/malha/unity/texturas_desfazer.json", desf.ToString());
    AssetDatabase.SaveAssets();
    return $"materiais {mats.Count}; texturas trocadas {nTroca}: {string.Join(", ", trocados)}; brilho reduzido em {nBrilho}";
} }
