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
            return "ABORTADO: voo/câmera permitidos apenas em ReeloCity com NoQuarto=false";
        if (!PipaVerse.Demo.EstadoDemo.SemGravar) return "ABORTADO: SemGravar não está ativo";

        var rig = (CameraRig)j.GetType().GetField("rig", flags)?.GetValue(j);
        if (rig == null) return "ABORTADO: CameraRig ausente";
        rig.primeiraPessoa = false;
        rig.yaw = Mathf.PI;
        rig.pitch = 0.3f;
        rig.atrasoAssistencia = 120f;

        var hud = j.GetType().GetField("hud", flags)?.GetValue(j) as PipaVerse.UI.HudUI;
        if (hud != null) hud.EsconderInicio = true;
        return $"OK: ReeloCity, NoQuarto=false, SemGravar=true, câmera voltada para céu aberto (yaw={rig.yaw:0.00}, pitch={rig.pitch:0.00}), cartão inicial oculto em memória";
    }
}
