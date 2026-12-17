using UnityEngine; using UnityEditor; using System.Linq; using Newtonsoft.Json.Linq;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (!j) return "sem Jogo";
  var m = JObject.Parse(j.manifesto.text); var p = m["pontos"];
  string s = "manifesto=" + AssetDatabase.GetAssetPath(j.manifesto) + "\nicones=" + string.Join(",", j.icones.Select(t => t ? t.name + "@" + AssetDatabase.GetAssetPath(t) : "null")) + "\npontos chaves=" + string.Join(",", ((JObject)p).Properties().Select(x => x.Name)) + "\n";
  foreach (var q in p["pois"]) s += q.ToString(Newtonsoft.Json.Formatting.None) + "\n";
  return s;
} }
