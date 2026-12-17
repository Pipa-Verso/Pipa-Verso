using UnityEngine; public static class Script { public static string Run() { var i = Object.FindFirstObjectByType<PipaVerse.Demo.Inventario>(); if (i.Aberto) i.Fechar(); return "fechado"; } }
