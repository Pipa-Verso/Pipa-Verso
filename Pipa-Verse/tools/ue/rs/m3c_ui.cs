using UnityEngine; using System.Reflection;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
  typeof(PipaVerse.Jogo).GetField("everLocked", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(j, true);
  var dlg = Object.FindFirstObjectByType<PipaVerse.Demo.Dialogo>(); string s = "";
  for (int i = 0; i < 40 && dlg != null && dlg.Ativo; i++) { if (dlg.Perguntando) dlg.TesteEscolher(0); else dlg.TesteAvancar(); }
  s += $"dialogo ativo={(dlg != null && dlg.Ativo)} everLocked={typeof(PipaVerse.Jogo).GetField("everLocked", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(j)}";
  return s; } }
