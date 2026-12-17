using UnityEngine;
public static class Script { public static string Run() { var h = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); if (h) h.EsconderInicio = true; return "inicio escondido"; } }
