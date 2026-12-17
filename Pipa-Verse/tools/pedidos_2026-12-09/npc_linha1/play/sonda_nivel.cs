using UnityEngine; using System.Linq; using System.Reflection; using System.Collections.Generic; using PipaVerse;
public static class Script { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() {
    var mis = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>(); var npc = new List<Pipa>(); var listas = "";
    foreach (var fi in mis.GetType().GetFields(F)) {
      if (!(fi.GetValue(mis) is System.Collections.IEnumerable en) || fi.FieldType == typeof(string)) continue; int n = 0;
      foreach (var e in en) { if (e == null) continue; var kf = e.GetType().GetField("kite", F); if (kf == null || kf.FieldType != typeof(Pipa)) break; var k = (Pipa)kf.GetValue(e); if (k != null) { npc.Add(k); n++; } }
      if (n > 0) listas += $" {fi.Name}={n}"; }
    var hist = string.Join(" ", npc.GroupBy(p => p.nivelLinha).OrderBy(g => g.Key).Select(g => $"n{g.Key}={g.Count()}"));
    var aj = AjustesCorteLinha.Atual;
    return $"t={Time.time:0} listas:{listas} | pipas de NPC={npc.Count} no ar={npc.Count(p => p.Active)} | níveis: {hist} | fora do 1: {npc.Count(p => p.nivelLinha != 1)} | ajustes criança {aj.nivelCriancaMin}-{aj.nivelCriancaMax} arena {aj.nivelArenaMin}-{aj.nivelArenaMax} | " + string.Join(" ", npc.Take(6).Select(p => $"{p.owner}:n{p.nivelLinha}"));
  } }
