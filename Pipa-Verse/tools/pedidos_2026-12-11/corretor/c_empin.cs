// empinadores de um grupo (ARG = número do grupo): posto, estado da pipa, distância mínima entre eles; e as linhas replanejadas na parede
using UnityEngine; using System.Reflection; using System.Linq; using System.Collections;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 public static string Run() { var m = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>(); var l = (IList)typeof(PipaVerse.Demo.Missao).GetField("praca_", F).GetValue(m);
  int g = int.Parse("@ARG@"); var ps = new System.Collections.Generic.List<Vector3>(); string s = "";
  foreach (var e in l) { var t = e.GetType(); if ((int)t.GetField("grupo", F).GetValue(e) != g) continue; var p = (Vector3)t.GetField("posto", F).GetValue(e); ps.Add(p);
    var k = (PipaVerse.Pipa)t.GetField("kite", F).GetValue(e); var bot = (PipaVerse.Rival)t.GetField("bot", F).GetValue(e); s += $"{p:F0} {k.state} esperar={bot.esperarCeu} kite={k.position:F0} desc={k.Descarregada}; "; }
  float min = 1e9f; for (int i = 0; i < ps.Count; i++) for (int j = i + 1; j < ps.Count; j++) min = Mathf.Min(min, Vector3.Distance(ps[i], ps[j]));
  return $"grupo {g}: {ps.Count} — dist mín {min:F1} m — {s} | linhas replanejadas na parede: {m.LinhasReplanejadasNaParede}"; } }
