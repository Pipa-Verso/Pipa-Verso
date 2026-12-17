// [07/10/2026] "Casas parecendo de lego": materiais de cor lisa (Lit sem textura) viram PipaVerse/Triplanar com textura real
// (reboco pintado, concreto, madeira, pedra) tingida pela cor original — não precisa de UV, vale para todas as casas e prédios.
// Desfazer: tools/malha/unity/materiais_desfazer.json (shader + cor). Só fora do Play.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text.RegularExpressions; using Newtonsoft.Json.Linq;
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    const string T = "Assets/PipaVerse/Texturas/";
    Texture2D Tx(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(T + n + ".jpg");
    var tipos = new (string re, string tex, float metros, float desat)[] {
        (@"^(Casa_[0-9a-f]{6}|Predio_[0-9a-f]{6}|Hall_parede|Interior_parede|Pintura_|Parede_|Vestiario|Pavilhao_parede)", "reboco_pintado", 2.5f, 0.15f),
        (@"^(Laje_cinza|Concreto_claro|LN_concreto|Meio_fio|Pavilhao_laje|concreto$|Concreto$)", "concreto", 3f, 0.3f),
        (@"^(Madeira_escura|Madeira_clara|Tronco$)", "madeira", 1.5f, 0.3f),
        (@"^(Pedra_mureta)", "pedra", 1.5f, 0.3f) };
    var tri = Shader.Find("PipaVerse/Triplanar"); if (!tri) return "sem shader triplanar";
    var mats = GameObject.Find("ReeloCityBairros").GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m && AssetDatabase.Contains(m)).Distinct().ToList();
    var desf = new JObject(); var feitos = new System.Collections.Generic.List<string>();
    foreach (var m in mats) {
        if (m.shader.name != "Universal Render Pipeline/Lit" || m.GetTexture("_BaseMap")) continue;
        var t = tipos.FirstOrDefault(x => Regex.IsMatch(m.name, x.re)); if (t.tex == null) continue;
        var cor = m.GetColor("_BaseColor"); Color.RGBToHSV(cor, out var h, out var s, out var v);
        var tinta = Color.HSVToRGB(h, s * (1 - t.desat), Mathf.Min(1f, v * 1.05f)); tinta.a = 1;
        desf[AssetDatabase.GetAssetPath(m) + "#" + m.name] = new JObject { ["shader"] = m.shader.name, ["cor"] = ColorUtility.ToHtmlStringRGBA(cor), ["suav"] = m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness") : 0 };
        m.shader = tri;
        m.SetTexture("_MapaCor", Tx(t.tex + "_cor")); m.SetTexture("_MapaNormal", Tx(t.tex + "_normal")); var rg = Tx(t.tex + "_rugosidade"); if (rg) m.SetTexture("_MapaRugosidade", rg);
        m.SetColor("_Cor", tinta); m.SetFloat("_Metros", t.metros); m.SetFloat("_Rugosidade", 1f); m.SetFloat("_EscalaNormal", 1f); m.SetFloat("_SuavidadeMax", 0.1f);
        m.enableInstancing = true; EditorUtility.SetDirty(m); feitos.Add(m.name + "->" + t.tex);
    }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/malha/unity/materiais_desfazer.json", desf.ToString());
    AssetDatabase.SaveAssets();
    return $"materiais convertidos {feitos.Count}: {string.Join(", ", feitos)}";
} }
