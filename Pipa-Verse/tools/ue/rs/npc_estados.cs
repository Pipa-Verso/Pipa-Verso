using UnityEngine; using System.Linq; using System.Reflection;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "não está em Play";
  var ag = Object.FindObjectsByType<PipaVerse.AndarGenies>(FindObjectsSortMode.None); var f = typeof(PipaVerse.AndarGenies).GetField("estadoAtual", BindingFlags.NonPublic | BindingFlags.Instance);
  var cont = ag.GroupBy(a => (int)f.GetValue(a)).ToDictionary(g => g.Key, g => g.Count());
  var ms = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None);
  int volta = ms.Count(m => m.info != null && m.info.rota != null && m.info.rota.Count > 2), ida = ms.Count(m => m.info != null && m.info.kind == "pedestre" && m.info.rota.Count == 2), par = ms.Count(m => m.Parado);
  return $"AndarGenies {ag.Length}: andar(jogador) {(cont.TryGetValue(1, out var c1) ? c1 : 0)}, parado(idle_peso do jogador) {(cont.TryGetValue(2, out var c2) ? c2 : 0)}, sentado(jogador) {(cont.TryGetValue(3, out var c3) ? c3 : 0)}, clipe do motor {(cont.TryGetValue(0, out var c0) ? c0 : 0)} | moradores {ms.Length}: volta no quarteirão {volta}, ida-e-volta {ida}, parados {par}";
} }
