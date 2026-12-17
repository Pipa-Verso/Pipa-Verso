// T7 12/12: no Play, na tela de criação do jogo novo, confirma com o nome "Teste T7" e o avatar que está na tela (sem gravar).
using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  PipaVerse.Demo.EstadoDemo.SemGravar = true;
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo";
  var fl = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic; var t = typeof(PipaVerse.Jogo);
  var g = t.GetMethod("ConfirmarCriacaoGenies", fl);
  if (g != null) { var av = t.GetField("avatarJogador", fl).GetValue(j); var def = (string)av.GetType().GetMethod("Definicao").Invoke(av, null); g.Invoke(j, new object[] { "Teste T7", def }); }
  else t.GetMethod("ConfirmarCriacao", fl).Invoke(j, new object[] { 0, "Teste T7" });
  return "criado: tela=" + t.GetField("tela", fl).GetValue(j) + " EmCena=" + PipaVerse.Jogo.EmCena; } }
