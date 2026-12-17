// T11 (29/10/2026): Play de teste que saiu do Prólogo por script — devolve o HUD do mundo e o minimapa (como no fim do Prólogo).
using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
  typeof(PipaVerse.Jogo).GetMethod("HudDoMundo", F).Invoke(j, new object[] { true });
  Object.FindFirstObjectByType<PipaVerse.UI.GpsMapa>().MostrarMini(true);
  return "HUD do mundo e minimapa ligados"; } }
