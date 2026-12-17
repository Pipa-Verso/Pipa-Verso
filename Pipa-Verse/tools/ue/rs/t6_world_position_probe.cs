using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Reflection;
using PipaVerse;
using PipaVerse.Demo;

public static class Script
{
    public static object Run()
    {
        if (!EditorApplication.isPlaying || SceneManager.GetActiveScene().name != "ReeloCity") return "ABORTADO: fora de ReeloCity Play";
        var j = Object.FindFirstObjectByType<Jogo>();
        var jog = Object.FindFirstObjectByType<Jogador>();
        var noQuarto = j?.GetType().GetProperty("NoQuarto", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (j == null || jog == null || noQuarto == null || (bool)noQuarto.GetValue(j) || !EstadoDemo.SemGravar) return "ABORTADO: guarda de cena/save";
        var points = Interativo.Todos.Where(i => i != null && i.name.Contains("casa_entrar"))
            .Select(i => $"{i.name}@{i.transform.position:F2}");
        return $"player={jog.transform.position:F2} forward={jog.transform.forward:F2} | {string.Join("; ", points)}";
    }
}
