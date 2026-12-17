using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using PipaVerse;

public static class Script
{
    public static object Run()
    {
        if (!EditorApplication.isPlaying) return "ABORTADO: fora do Play";
        var scene = SceneManager.GetActiveScene();
        var j = Object.FindFirstObjectByType<Jogo>();
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var noQuarto = j?.GetType().GetProperty("NoQuarto", flags);
        if (scene.name != "Quarto" || j == null || j.gameObject.scene != scene || noQuarto == null || !(bool)noQuarto.GetValue(j))
            return "ABORTADO: a captura exige Jogo ativo no Quarto e NoQuarto=true";
        if (!PipaVerse.Demo.EstadoDemo.SemGravar) return "ABORTADO: SemGravar não está ativo";

        var path = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedido-2026-12-12b/t6/quarto_sem_opcao_pipa_20261214.png";
        ScreenCapture.CaptureScreenshot(path);
        return $"captured={path}; scene=Quarto; NoQuarto=true; SemGravar=true; nenhum comando de pipa enviado";
    }
}
