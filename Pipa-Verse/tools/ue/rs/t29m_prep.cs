// T11/T17/T27 (29/10/2026): Play de teste — fecha diálogo do Prólogo, tira o cartão "Clique para jogar", liga HUD do mundo e minimapa.
using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  foreach (var d in Object.FindObjectsByType<PipaVerse.Demo.Dialogo>(FindObjectsSortMode.None)) d.Cancelar();
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
  typeof(PipaVerse.Jogo).GetField("everLocked", F)?.SetValue(j, true);
  typeof(PipaVerse.Jogo).GetMethod("HudDoMundo", F).Invoke(j, new object[] { true });
  Object.FindFirstObjectByType<PipaVerse.UI.GpsMapa>().MostrarMini(true);
  return "pronto"; } }
