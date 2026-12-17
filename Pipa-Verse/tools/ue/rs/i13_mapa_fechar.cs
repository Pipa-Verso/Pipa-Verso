using UnityEngine;
public static class Script { public static string Run() { var g = Object.FindFirstObjectByType<PipaVerse.UI.GpsMapa>(); if (g == null) return "sem gps"; g.Abrir(false); return "mapa " + g.open; } }
