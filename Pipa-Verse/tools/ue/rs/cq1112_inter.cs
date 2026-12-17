using UnityEngine; using System.Linq;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  return string.Join(" | ", PipaVerse.Demo.Interativo.Todos.Where(i => i != null && i.ativo).Select(i => $"{i.name}:'{i.rotulo}'@{i.transform.position:F0}")); } }
