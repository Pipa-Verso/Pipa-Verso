// item 13: abre o mapa grande centrado no lugar do Digo, com zoom
using UnityEngine;
public static class Script { public static string Run() { var g = Object.FindFirstObjectByType<PipaVerse.UI.GpsMapa>(); if (g == null) return "sem gps";
  g.Abrir(true); g.ZoomNoCentro(3f); g.CentrarEm(new Vector3(8f, 3f, 31f)); return "mapa " + g.open; } }
