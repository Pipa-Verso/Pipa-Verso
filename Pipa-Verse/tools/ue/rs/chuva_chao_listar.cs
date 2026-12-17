// 19/10/2026 (chuva etapa 3) — SÓ LEITURA, fora do Play: materiais da cena por área de chão (faces pra cima não dá sem ler
// malha; aqui usa a caixa do renderer: área XZ dos renderers "achatados" ou nomeados como chão/rua/calçada/laje/telhado).
// Lista shader, propriedades de brilho, textura e quantos renderers. Grava tools/chuva/chao_materiais.txt.
using System.Collections.Generic; using System.Linq; using System.Text; using System.Text.RegularExpressions; using UnityEngine; using UnityEditor.SceneManagement;
public static class Script {
  class Info { public Material m; public int n; public float area; public float areaNome; public List<string> exemplos = new List<string>(); public int estatico; }
  public static string Run() {
    var rx = new Regex("asfalt|rua|calcad|calçad|laje|telhad|telha|piso|chao|chão|concret|via|pista|passeio|meio_fio|meiofio|road|street|sidewalk|roof|ground|floor|pavim|paralelep|cimento|estrada|avenida|viela|escada|degrau|praca|praça", RegexOptions.IgnoreCase);
    var d = new Dictionary<Material, Info>();
    int total = 0;
    foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
      if (!r.enabled || !r.gameObject.activeInHierarchy) continue; total++;
      var b = r.bounds; float area = b.size.x * b.size.z; bool achatado = b.size.y < 0.6f * Mathf.Max(0.5f, Mathf.Min(b.size.x, b.size.z));
      string nome = r.name + " " + (r.transform.parent ? r.transform.parent.name : "");
      foreach (var m in r.sharedMaterials) {
        if (m == null) continue;
        if (!d.TryGetValue(m, out var i)) { i = new Info { m = m }; d[m] = i; }
        i.n++; if (r.isPartOfStaticBatch) i.estatico++;
        if (achatado) i.area += area;
        if (rx.IsMatch(nome) || rx.IsMatch(m.name)) i.areaNome += area;
        if (i.exemplos.Count < 3) i.exemplos.Add(nome);
      } }
    var sb = new StringBuilder(); sb.AppendLine($"renderers ativos={total} materiais={d.Count} cena suja={EditorSceneManager.GetActiveScene().isDirty}");
    foreach (var i in d.Values.OrderByDescending(x => x.area + x.areaNome).Take(120)) {
      var m = i.m; string props = "";
      foreach (var p in new[] { "_Smoothness", "_Glossiness", "_Metallic", "_Rugosidade", "_SuavidadeMax", "_BaseColor", "_Cor" }) if (m.HasProperty(p)) props += p + (p.Contains("Color") || p == "_Cor" ? "=" + m.GetColor(p) : "=" + m.GetFloat(p).ToString("0.00")) + " ";
      string tex = m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") ? m.GetTexture("_BaseMap").name : (m.HasProperty("_MapaCor") && m.GetTexture("_MapaCor") ? m.GetTexture("_MapaCor").name : "-");
      string gl = m.HasProperty("_MetallicGlossMap") && m.GetTexture("_MetallicGlossMap") ? " glossMap" : "";
      sb.AppendLine($"{m.name} | {m.shader.name} | n={i.n} estat={i.estatico} areaAchatada={i.area:0} areaNome={i.areaNome:0} | {props}| tex={tex}{gl} | kw={string.Join(",", m.shaderKeywords)} | ex: {string.Join(" ; ", i.exemplos)}");
    }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/chuva/chao_materiais.txt", sb.ToString());
    return $"ok materiais={d.Count}";
  }
}
