// 03/12/2026 (ep. 6): conta as pipas das crianças da praça por estado/altura (só leitura).
using System.Linq; using System.Reflection; using UnityEngine;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
  public static string Run() { var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var pe = ((PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador",F).GetValue(j)).Posicao;
    var es = Object.FindObjectsByType<PipaVerse.Demo.Missao>(FindObjectsSortMode.None).SelectMany(m => ((System.Collections.IEnumerable)m.GetType().GetField("praca_",F).GetValue(m)).Cast<object>()).ToList();
    var ks = es.Select(e => (PipaVerse.Pipa)e.GetType().GetField("kite",F).GetValue(e)).Where(k => k != null).ToList();
    var s = string.Join(" ", ks.GroupBy(k => k.Active ? (k.position.y - pe.y > 8 ? "alto" : "baixo") : "inativa").Select(g => g.Key + "=" + g.Count()));
    var perto = ks.Where(k => k.Active && (k.position - pe).magnitude < 120f).Select(k => $"{(k.position - pe).x:0},{k.position.y - pe.y:0},{(k.position - pe).z:0}");
    return $"empinadores {es.Count}; {s}; perto(<120m): {string.Join(" | ", perto)}"; }
}
