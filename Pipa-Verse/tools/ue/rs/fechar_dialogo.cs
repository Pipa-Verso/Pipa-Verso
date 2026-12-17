// Fecha a caixa de diálogo aberta (avança até o fim), sem disparar nada.
using System.Reflection; using UnityEngine; using PipaVerse.Demo;
public static class Script { public static string Run() { var d = Object.FindFirstObjectByType<Dialogo>(); if (d == null) return "sem diálogo";
  var av = typeof(Dialogo).GetMethod("Avancar", BindingFlags.NonPublic | BindingFlags.Instance); for (int i = 0; i < 10 && d.Ativo; i++) av.Invoke(d, null); return "aberto=" + d.Ativo; } }
