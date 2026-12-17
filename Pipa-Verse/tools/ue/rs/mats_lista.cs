using UnityEngine; using UnityEditor; using System.Linq; using System.Text.RegularExpressions;
public static class Script { public static string Run() {
  var usados = GameObject.Find("ReeloCityBairros").GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m).Distinct().ToList();
  string L(string pat) => string.Join(", ", usados.Where(m => Regex.IsMatch(m.name + " " + (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") ? m.GetTexture("_BaseMap").name : ""), pat, RegexOptions.IgnoreCase)).Select(m => $"{m.name}[{(m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") ? m.GetTexture("_BaseMap").name : "-")}]"));
  var sm = usados.Where(m => m.HasProperty("_Smoothness")).Select(m => m.GetFloat("_Smoothness")).ToList();
  return $"total {usados.Count}; smooth médio {sm.Average():F2} >0.4: {sm.Count(x => x > 0.4f)}\nASFALTO: {L("asfalt|asphalt")}\nTIJOLO: {L("tijol|brick|muro|bloco")}\nTERRA: {L("terra|dirt|barro|ground|solo")}";
} }
