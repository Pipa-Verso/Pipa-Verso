using UnityEngine; using System.Linq; using System.Reflection; using System.Collections;
public static class Script { public static string Run() {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var m = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>(); if (m == null) return "sem Missao";
  var lst = (IList)typeof(PipaVerse.Demo.Missao).GetField("praca_", F).GetValue(m);
  var s = "n=" + lst.Count + "\n";
  var porG = new System.Collections.Generic.Dictionary<int, System.Collections.Generic.List<string>>();
  foreach (var e in lst) { var t = e.GetType(); int g = (int)t.GetField("grupo", F).GetValue(e); var b = t.GetField("bot", F).GetValue(e); var bt = b.GetType();
    float al = (float)bt.GetField("alcance", F).GetValue(b), at = (float)bt.GetField("altura", F).GetValue(b), de = (float)bt.GetField("desvio", F).GetValue(b);
    if (!porG.ContainsKey(g)) porG[g] = new System.Collections.Generic.List<string>(); porG[g].Add(al.ToString("0") + "/" + at.ToString("0") + "/" + de.ToString("0")); }
  foreach (var kv in porG) s += "g" + kv.Key + " (" + kv.Value.Count + "): " + string.Join(" ", kv.Value) + "\n";
  return s; } }
