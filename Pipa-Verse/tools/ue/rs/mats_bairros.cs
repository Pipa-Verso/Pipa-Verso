using UnityEngine; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var s = "";
  foreach (var b in new[]{"Bairro_LajeNova","Bairro_Praca","Bairro_Parque","Bairro_Centro","Bairro_Arena"}) {
    var t = GameObject.Find("ReeloCityBairros/" + b).transform; var cont = new Dictionary<string,int>(); var ex = new Dictionary<string,string>();
    foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true)) foreach (var m in r.sharedMaterials) { if (!m) continue; var k = m.name; cont[k] = cont.TryGetValue(k, out var c) ? c + 1 : 1; if (!ex.ContainsKey(k)) ex[k] = r.name; }
    s += b + ": " + string.Join(", ", cont.Where(k => System.Text.RegularExpressions.Regex.IsMatch(k.Key, "vidro|janel|glass|caixil|porta|door|esquadr|window|enrolar|persiana|grade", System.Text.RegularExpressions.RegexOptions.IgnoreCase)).OrderByDescending(k => k.Value).Select(k => $"{k.Key}={k.Value}({ex[k.Key]})")) + "\n";
  }
  return s;
} }
