using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Script
{
    public static string Run()
    {
        var t = typeof(PipaVerse.Demo.TelaAbertura);
        object Read(string name) => t.GetField(name, BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null);
        var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
        return $"scene={SceneManager.GetActiveScene().name}; opening={Read("atual") != null}; indo={Read("indo")}; alvo={Read("alvo")}; pedido={Read("pedido")}; loadProgress={Read("progressoEntregue")}; Jogo={(jogo != null ? jogo.gameObject.scene.name : "ausente")}; play={Application.isPlaying}";
    }
}
