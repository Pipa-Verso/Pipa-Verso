using UnityEngine;
using UnityEngine.SceneManagement;

public static class Script
{
    public static string Run()
    {
        var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
        if (jogo == null) return $"scene={SceneManager.GetActiveScene().name}; Jogo=ausente";
        var pipa = typeof(PipaVerse.Jogo).GetField("pipa", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.GetValue(jogo) as PipaVerse.Pipa;
        var noQuarto = typeof(PipaVerse.Jogo).GetProperty("NoQuarto", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
        return $"scene={SceneManager.GetActiveScene().name}; jogoScene={jogo.gameObject.scene.name}; NoQuarto={noQuarto?.GetValue(jogo)}; MundoLivre={jogo.MundoLivrePerseguicao}; pipa={(pipa != null ? pipa.state.ToString() : "ausente")}; SemGravar={PipaVerse.Demo.EstadoDemo.SemGravar}";
    }
}
