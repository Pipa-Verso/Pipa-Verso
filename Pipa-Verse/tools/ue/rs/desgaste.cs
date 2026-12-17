using UnityEngine; using UnityEditor; using System.Linq; using System.Text.RegularExpressions;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  AssetDatabase.Refresh();
  var mats = GameObject.Find("ReeloCityBairros").GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m && AssetDatabase.Contains(m)).Distinct().ToList();
  int n = 0, nt = 0; var tel = "";
  foreach (var m in mats) {
    if (m.shader.name == "PipaVerse/Triplanar" && Regex.IsMatch(m.name, "^(Casa_|Predio_|Hall_parede|Interior_parede|Pintura_|tri_reboco|tri_concreto|tri_muro|tri_bloco|Laje_cinza|Concreto_claro|LN_concreto|tri_tijolo)")) {
      float d = m.name.StartsWith("tri_tijolo") ? 0.5f : 0.85f; m.SetFloat("_Desgaste", d);
      if (Regex.IsMatch(m.name, "^(Casa_|Predio_|Hall_parede|Pintura_)")) { var c = m.GetColor("_Cor"); Color.RGBToHSV(c, out var h, out var s, out var v); var c2 = Color.HSVToRGB(h, s * 0.8f, v * 0.97f); c2.a = 1; m.SetColor("_Cor", c2); }
      EditorUtility.SetDirty(m); n++;
    }
    if (Regex.IsMatch(m.name, "^(Telha_ceramica|LN_Telha|telha)", RegexOptions.IgnoreCase) && m.HasProperty("_BaseColor")) {
      var c = m.GetColor("_BaseColor"); Color.RGBToHSV(c, out var h, out var s, out var v); var c2 = Color.HSVToRGB(h, s * 0.7f, v * 0.85f); c2.a = 1; m.SetColor("_BaseColor", c2); EditorUtility.SetDirty(m); nt++; tel += m.name + " ";
    }
  }
  AssetDatabase.SaveAssets(); return $"desgaste em {n} materiais; telhados menos saturados: {nt} ({tel})";
} }
