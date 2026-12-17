using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Script
{
    public static string Run()
    {
        var active = SceneManager.GetActiveScene();
        var game = Object.FindFirstObjectByType<PipaVerse.Jogo>();
        string loaded = "";
        for (int i = 0; i < SceneManager.sceneCount; i++)
        { if (i > 0) loaded += ","; loaded += SceneManager.GetSceneAt(i).name; }
        var noQuarto = game != null ? typeof(PipaVerse.Jogo).GetProperty("NoQuarto", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic) : null;
        bool noQuartoAtivo = noQuarto != null && (bool)noQuarto.GetValue(game, null);
        return $"play={EditorApplication.isPlaying}; compiling={EditorApplication.isCompiling}; active={active.name}; activeValid={active.IsValid()}; loaded={loaded}; Jogo={(game != null)}; noQuarto={noQuartoAtivo}; SemGravar={PipaVerse.Demo.EstadoDemo.SemGravar}; SemGravarTeste={PipaVerse.Demo.EstadoDemo.SemGravarTeste}; pilot={PipaVerse.Jogo.PilotoTeste}; reel={PipaVerse.Jogo.RecolherSegurandoTeste.HasValue}";
    }
}
