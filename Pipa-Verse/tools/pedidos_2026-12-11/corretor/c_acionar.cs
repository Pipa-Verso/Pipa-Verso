// aciona o aoInteragir do interativo cujo nome contém ARG (o mesmo que o E faz)
using UnityEngine; using System.Linq;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var it = PipaVerse.Demo.Interativo.Todos.FirstOrDefault(i => i != null && i.ativo && i.name.Contains("@ARG@"));
  if (it == null) return "não achei @ARG@"; it.aoInteragir?.Invoke(); return "acionado " + it.name + " (" + it.rotulo + ")"; } }
