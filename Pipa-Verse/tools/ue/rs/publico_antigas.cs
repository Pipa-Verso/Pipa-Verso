// 31/10/2026 — abas Masculino/Feminino (ordem do Eduardo): grava o público das peças ANTIGAS do catálogo do avatar nas entradas
// do Catalogo (o que a loja e o guarda-roupa leem). Classificação em tools/roupas/unity/publico_antigas.json, gerada por
// tools/roupas/unity/classificar_antigas.py (relatório publico_antigas.md). Não carrega nenhuma peça (nem textura): só o índice.
using UnityEngine; using UnityEditor; using System; using System.IO; using System.Linq; using System.Text; using System.Collections.Generic;
using Newtonsoft.Json.Linq; using PipaVerse.AvatarProprio;
public static class Script {
  const string T = "D:/Pipa Verse/Pipa-Verse/";
  public static string Run() {
    if (EditorApplication.isPlaying) return "RECUSADO: Unity em Play";
    var j = JObject.Parse(File.ReadAllText(T + "tools/roupas/unity/publico_antigas.json"));
    var cat = AssetDatabase.LoadAssetAtPath<CatalogoAvatar>("Assets/PipaVerse/Resources/AvatarProprio/Catalogo.asset");
    var porId = new Dictionary<string, EntradaCatalogo>();
    foreach (var e in cat.entradas) if (e != null && !string.IsNullOrEmpty(e.id)) porId[e.id] = e;
    var cont = new Dictionary<string, int>(); var falta = new List<string>(); int mud = 0;
    foreach (JObject x in j["catalogo"]) {
      string id = (string)x["id"];
      if (!porId.TryGetValue(id, out var e)) { falta.Add(id); continue; }
      var p = (PublicoPeca)Enum.Parse(typeof(PublicoPeca), (string)x["publico"]);
      if (e.publico != p) { e.publico = p; mud++; }
      var k = e.tipo + "/" + p; cont[k] = cont.TryGetValue(k, out var n) ? n + 1 : 1;
    }
    // entradas antigas que não estão na classificação (não deveria haver)
    var semClasse = cat.entradas.Where(e => e != null && e.tipo != TipoPeca.Base && !e.id.StartsWith("ReeloWear/") && !j["catalogo"].Any(x => (string)x["id"] == e.id)).Select(e => e.id).ToList();
    if (mud > 0) { EditorUtility.SetDirty(cat); AssetDatabase.SaveAssets(); }
    return $"entradas alteradas {mud}; " + string.Join(", ", cont.OrderBy(kv => kv.Key).Select(kv => kv.Key + "=" + kv.Value)) +
           $"\nids da classificação fora do catálogo: {falta.Count} {string.Join(",", falta.Take(10))}\nentradas antigas sem classificação: {semClasse.Count} {string.Join(",", semClasse.Take(10))}";
  }
}
