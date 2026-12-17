using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
    var m = Object.FindFirstObjectByType<PipaVerse.Demo.MenuInicial>(); m.Mostrar(true, true, true); return "pausa aberta";
} }
