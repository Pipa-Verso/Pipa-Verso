// item 4: abre (1) ou fecha (0) o mapa grande no Play
using UnityEngine; public static class Script { public static string Run() { var g = Object.FindFirstObjectByType<PipaVerse.UI.GpsMapa>(); g.Abrir(@ARG@ == 1); return "mapa " + g.open; } }
