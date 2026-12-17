// 28/10/2026: as pipas-modelo das crianças estão sem a rabiola de laços (tail) e com a CaudaFisica?
using UnityEngine; using System.Reflection; using System.Linq;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play"; const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var mis = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>(); var l = ((System.Collections.IEnumerable)mis.GetType().GetField("praca_", F).GetValue(mis)).Cast<object>().ToList();
  var ks = l.Select(e => (PipaVerse.Pipa)e.GetType().GetField("kite", F).GetValue(e)).Where(k => k != null).ToList();
  return $"{ks.Count} pipas das crianças; pipa-modelo {ks.Count(k => k.EhModeloRef)}; com rabiola de laços ligada: {ks.Count(k => k.EhModeloRef && k.tail)}"; } }
