// 18/11/2026 tarefa 3, só TESTE em Play (SemGravar): marca a intro como concluída em memória, para o Jogo mostrar a dica das lojas.
using UnityEngine; using System.Reflection;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 public static string Run() { if (!Application.isPlaying) return "fora do Play"; PipaVerse.Demo.EstadoDemo.SemGravar = true;
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var e = (PipaVerse.Demo.EstadoDemo)typeof(PipaVerse.Jogo).GetField("estado", F).GetValue(j);
  var f = typeof(PipaVerse.Demo.EstadoDemo).GetField("introConcluida", F); if (f != null) f.SetValue(e, true); else typeof(PipaVerse.Demo.EstadoDemo).GetProperty("introConcluida", F).SetValue(e, true);
  return "intro=" + e.introConcluida; } }
