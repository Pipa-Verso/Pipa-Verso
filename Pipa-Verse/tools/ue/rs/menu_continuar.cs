// 16/10/2026: aperta "Continuar" no menu inicial (como o jogador)
using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  var m = Object.FindFirstObjectByType<PipaVerse.Demo.MenuInicial>(); if (m == null) return "sem menu";
  var f = typeof(PipaVerse.Demo.MenuInicial).GetField("aoContinuar", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
  var a = (System.Action)f.GetValue(m); if (a == null) return "sem aoContinuar"; a(); return "continuar"; } }
