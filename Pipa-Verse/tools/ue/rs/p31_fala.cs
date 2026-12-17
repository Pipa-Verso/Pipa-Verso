using System.Reflection; using UnityEngine;
// 21/10/2026: só avança a fala (não chega perto de nada) — para ver a fuga do cão
public static class Script { public static string Run() {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var dlg = (PipaVerse.Demo.Dialogo)typeof(PipaVerse.Jogo).GetField("dialogo", F).GetValue(j);
  if (dlg.Ativo) { var TD = typeof(PipaVerse.Demo.Dialogo); TD.GetMethod("Avancar", F).Invoke(dlg, null); TD.GetMethod("Avancar", F).Invoke(dlg, null); return "avancou"; }
  return "-"; } }
