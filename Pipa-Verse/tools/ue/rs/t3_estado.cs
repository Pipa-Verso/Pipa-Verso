using UnityEngine; using System.Reflection;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 public static string Run() { var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem jogo"; var t = typeof(PipaVerse.Jogo);
  var e = (PipaVerse.Demo.EstadoDemo)t.GetField("estado", F).GetValue(j);
  return $"tela={t.GetField("tela",F).GetValue(j)} intro={e?.introConcluida} pos={Object.FindFirstObjectByType<PipaVerse.Jogador>()?.transform.position} sem_gravar={PipaVerse.Demo.EstadoDemo.SemGravar} tam={Screen.width}x{Screen.height}"; } }
