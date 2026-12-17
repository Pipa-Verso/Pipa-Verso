using UnityEngine;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play"; PipaVerse.Demo.EstadoDemo.SemGravar = true; string s = "";
  foreach (var m in Object.FindObjectsByType<PipaVerse.Demo.MenuInicial>(FindObjectsSortMode.None)) { s += $"{m.name} aberto={m.Aberto} cont={(m.aoContinuar!=null)}; "; if (m.Aberto && m.aoContinuar != null) { m.aoContinuar(); s += "continuou "; } }
  return s; } }
