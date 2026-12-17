// 06/12 teste (sem gravar): sai do quarto pela mesma rotina da porta (cidade continua o save na calçada)
using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  PipaVerse.Demo.EstadoDemo.SemGravar = true;
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem jogo";
  var m = typeof(PipaVerse.Jogo).GetMethod("IrParaCidadeDoQuarto", BindingFlags.Instance | BindingFlags.NonPublic);
  var e = (System.Collections.IEnumerator)m.Invoke(j, new object[] { PipaVerse.Demo.TelaAbertura.Escolha.SaiuDoQuarto });
  j.StartCoroutine(e); return "saindo do quarto";
} }
