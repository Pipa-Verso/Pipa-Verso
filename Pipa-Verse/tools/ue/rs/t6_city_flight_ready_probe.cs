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
        if (j == null || scene.name != "ReeloCity" || j.gameObject.scene != scene || noQuarto == null || (bool)noQuarto.GetValue(j))
            return "ABORTADO: exige ReeloCity e NoQuarto=false";
        if (!PipaVerse.Demo.EstadoDemo.SemGravar) return "ABORTADO: SemGravar não está ativo";
        var pipa = j.GetType().GetField("pipa", flags)?.GetValue(j) as Pipa;
        if (pipa == null || pipa.state != EstadoPipa.Guardada) return $"ABORTADO: estado da pipa={pipa?.state}";

        var path = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedido-2026-12-12b/t6/voo_charuto_03_preflight_20261214.png";
        ScreenCapture.CaptureScreenshot(path);
        return $"OK: ReeloCity, NoQuarto=false, SemGravar=true, pipa={pipa.state}; captura={path}; sem ação de pipa";
    }
}
