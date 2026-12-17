using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Script
{
    public static string Run()
    {
        var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
        if (j == null) return $"scene={SceneManager.GetActiveScene().name}; Jogo=ausente";
        var f = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        var hud = typeof(PipaVerse.Jogo).GetField("hud", f)?.GetValue(j);
        if (hud == null) return "HUD=ausente";
        var hf = hud.GetType().GetField("podeEmpinar", f);
        var bf = hud.GetType().GetField("kiteToggleButton", f);
        var btn = bf?.GetValue(hud) as GameObject;
        var pipa = typeof(PipaVerse.Jogo).GetField("pipa", f)?.GetValue(j) as PipaVerse.Pipa;
        var nq = typeof(PipaVerse.Jogo).GetProperty("NoQuarto", f)?.GetValue(j);
        return $"scene={j.gameObject.scene.name}; NoQuarto={nq}; podeEmpinar={hf?.GetValue(hud)}; botao={(btn != null ? btn.activeSelf + "/" + btn.activeInHierarchy : "ausente")}; pipa={(pipa != null ? pipa.state.ToString() : "ausente")}; SemGravar={PipaVerse.Demo.EstadoDemo.SemGravar}";
    }
}
