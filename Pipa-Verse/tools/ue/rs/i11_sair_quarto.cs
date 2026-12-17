// item 11 (teste, só no Play descartável): faz o que a saída do Prólogo faz com a luz (LuzDeDentro(false) + CameraInterior.Sair),
// para fotografar a rua de verdade depois do teleporte
using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem jogo";
  typeof(PipaVerse.Jogo).GetMethod("LuzDeDentro", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(j, new object[] { false });
  var m = typeof(PipaVerse.CameraInterior).GetMethod("Sair", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic); if (m != null) m.Invoke(null, null);
  return $"sol ligado={RenderSettings.sun != null && RenderSettings.sun.enabled}";
} }
