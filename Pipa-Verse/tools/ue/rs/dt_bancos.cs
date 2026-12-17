using System.Linq; using UnityEngine; using PipaVerse;
public static class Script { public static string Run() {
  var L = Object.FindFirstObjectByType<PipaVerse.LugaresCidade>(); if (!L) return "sem LugaresCidade";
  string s = $"lugares {L.lugares.Count}: " + string.Join(",", L.lugares.GroupBy(l => l.tipo).Select(g => g.Key + "=" + g.Count()));
  foreach (var (nome, c) in new[] { ("centro", new Vector3(371f, 0, 371.5f)), ("praca", new Vector3(771f, 0, 40f)), ("cida", new Vector3(-45.8f, 0, 56f)) }) {
    var b = L.lugares.Where(l => l.tipo == PipaVerse.LugaresCidade.Tipo.Banco).OrderBy(l => (new Vector3(l.pos.x, 0, l.pos.z) - c).sqrMagnitude).Take(3);
    s += $" | {nome}: " + string.Join("; ", b.Select(l => $"{l.nome} {l.pos:F0} a {Vector3.Distance(new Vector3(l.pos.x, 0, l.pos.z), c):F0} m ocup {l.ocupado}/{l.cap}"));
  }
  return s; } }
