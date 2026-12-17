// 22/11/2026 (T23): só leitura em Play — moradores com NavegacaoNpc cujo Personagem está com o grafo inválido (exceção em Tocar)
using UnityEngine; using System.Reflection; using System.Linq;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var F = typeof(PipaVerse.Personagem).GetField("graph", BindingFlags.NonPublic | BindingFlags.Instance); var s = new System.Text.StringBuilder(); int n = 0;
  foreach (var nv in Object.FindObjectsByType<PipaVerse.NavegacaoNpc>(FindObjectsSortMode.None)) {
    if (!nv.enabled) continue; var p = nv.GetComponent<PipaVerse.Personagem>(); if (p == null) continue;
    var g = (UnityEngine.Playables.PlayableGraph)F.GetValue(p); if (g.IsValid()) continue; n++;
    var re = nv.GetComponent<PipaVerse.ReacaoNpc>(); var rv = nv.GetComponent<PipaVerse.RevideNpc>(); var ca = nv.GetComponentInChildren<PipaVerse.GTA4.CorpoAtivo>();
    s.Append($"{nv.name} pers.enabled={p.enabled} reacao={(re != null && re.Ativo)} revide={(rv != null && rv.Ativo)} corpo={(ca != null ? ca.Estado.ToString() : "-")} | ");
  }
  return $"grafos inválidos com navegação ligada: {n} — {s}";
} }
