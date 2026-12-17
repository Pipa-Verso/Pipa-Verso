// T7 12/12: no Play, aperta "Começar" do menu da cidade (jogo novo) SEM gravar o save.
using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  PipaVerse.Demo.EstadoDemo.SemGravar = true; Application.runInBackground = true;
  var m = Object.FindFirstObjectByType<PipaVerse.Demo.MenuInicial>(); if (m == null) return "sem menu";
  var f = typeof(PipaVerse.Demo.MenuInicial).GetField("aoComecar", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
  var a = (System.Action)f.GetValue(m); if (a == null) return "sem aoComecar"; a(); return "Começar (sem gravar)"; } }
