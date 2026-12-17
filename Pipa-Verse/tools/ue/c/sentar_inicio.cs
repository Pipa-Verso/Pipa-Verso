using System.Reflection;
using UnityEngine;
using PipaVerse;
// Play: entra na barbearia e abre o painel (o jogador senta na cadeira).
public static class Script
{
    public static string Run()
    {
        var j = Object.FindFirstObjectByType<Jogo>();
        var t = typeof(Jogo);
        var entrar = t.GetMethod("EntrarInterior", BindingFlags.NonPublic | BindingFlags.Instance);
        entrar.Invoke(j, new object[] { "barbearia" });
        var cena = t.GetField("cenaPonto", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(j) as Transform;
        return "cenaPonto=" + (cena != null ? cena.position.ToString("F2") + " pai=" + cena.parent.name : "null");
    }
}
