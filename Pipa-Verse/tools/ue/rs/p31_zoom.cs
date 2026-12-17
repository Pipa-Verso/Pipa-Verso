using UnityEngine; using PipaVerse.UI;
public static class Script { public static string Run() {
  var g = Object.FindFirstObjectByType<GpsMapa>(); if (g == null) return "sem GpsMapa";
  if (!g.open) g.Abrir(true);
  g.ZoomNoCentro(3f); return "zoom=" + g.Zoom; } }
