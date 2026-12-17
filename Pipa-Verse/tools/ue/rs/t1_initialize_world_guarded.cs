using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Reflection;

public static class Script
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    public static string Run()
    {
        var scene = SceneManager.GetActiveScene();
        if (!EditorApplication.isPlaying || !scene.IsValid() || scene.name != "ReeloCity") return "ABORT: Play e ReeloCity obrigatórios; nenhuma ação";
        if (SceneManager.GetSceneByName("Quarto").isLoaded) return "ABORT: Quarto carregado; nenhuma ação";
        if (!PipaVerse.Demo.EstadoDemo.SemGravar || !PipaVerse.Demo.EstadoDemo.SemGravarTeste) return "ABORT: save guards ausentes; nenhuma ação";
        var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
        var noQuarto = typeof(PipaVerse.Jogo).GetProperty("NoQuarto", F);
        if (j == null || noQuarto == null || (bool)noQuarto.GetValue(j, null)) return "ABORT: Jogo inválido/NoQuarto; nenhuma ação";
        var missaoField = typeof(PipaVerse.Jogo).GetField("missao", F);
        var missao = missaoField?.GetValue(j) as PipaVerse.Demo.Missao;
        if (missao == null) return "ABORT: missão ausente; nenhuma ação";
        if (missao.fase == PipaVerse.Demo.Missao.Fase.Inativa) missao.IniciarLivre();
        return $"world start invoked in ReeloCity; phase={missao.fase}; building={missao.MontandoMundo}; children={missao.CriancasCriadas}; noQuarto=False; save guards=True; no player kite controls sent";
    }
}
