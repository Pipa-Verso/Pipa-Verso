using UnityEngine; using System.Reflection; using System.Linq; using System.Collections;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 public static string Run() { var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var gps = typeof(PipaVerse.Jogo).GetField("gps", F).GetValue(j);
  var pois = (IList)gps.GetType().GetField("pois", F).GetValue(gps); var ic = (IDictionary)gps.GetType().GetField("icones", F).GetValue(gps);
  var oc = (System.Collections.Generic.HashSet<string>)gps.GetType().GetField("ocultos", F).GetValue(gps);
  string r = ""; foreach (var p in pois) { var id = (string)p.GetType().GetField("id", F).GetValue(p); if (id.Contains("@ARG@")) r += $"{id} pos={p.GetType().GetField("pos",F).GetValue(p)} icone={(ic.Contains(id) ? "sim" : "NÃO")} oculto={oc.Contains(id)}; "; }
  return "pois " + pois.Count + ": " + r + " chaves com 'pipa': " + string.Join(",", ic.Keys.Cast<string>().Where(k => k.Contains("pipa"))); } }
