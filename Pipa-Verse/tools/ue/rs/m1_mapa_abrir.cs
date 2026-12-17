using UnityEngine;
public static class Script { public static string Run() { var g = Object.FindFirstObjectByType<PipaVerse.UI.GpsMapa>(); g.Abrir(!g.open); return "mapa aberto=" + g.open; } }
