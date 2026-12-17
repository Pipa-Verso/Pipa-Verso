using UnityEngine; using System.Reflection;
public static class Script { public static string Run() { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var d = typeof(PipaVerse.Jogo).GetField("dialogo", F).GetValue(j);
  bool a = (bool)d.GetType().GetProperty("Ativo").GetValue(d); if (a) d.GetType().GetMethod("Avancar", F).Invoke(d, null);
  return $"diálogo estava ativo={a}; agora={d.GetType().GetProperty("Ativo").GetValue(d)}"; } }
