using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using PipaVerse;

public static class Script
{
    public static object Run()
    {
        if (!EditorApplication.isPlaying || SceneManager.GetActiveScene().name != "ReeloCity") return "ABORTADO: fora de ReeloCity Play";
        var j = Object.FindFirstObjectByType<Jogo>();
        var jog = Object.FindFirstObjectByType<Jogador>();
        var noQuarto = j?.GetType().GetProperty("NoQuarto", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (j == null || jog == null || noQuarto == null || (bool)noQuarto.GetValue(j) || !PipaVerse.Demo.EstadoDemo.SemGravar)
            return "ABORTADO: guarda de cena/save";
        var pipa = j.GetType().GetField("pipa", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.GetValue(j) as Pipa;
        if (pipa == null || pipa.state != EstadoPipa.Guardada) return $"ABORTADO: pipa={pipa?.state}";

        // Move 8 m da porta para a rua; calcula o piso com raycast para evitar altura inventada.
        var alvo = new Vector3(-34.51f, 0f, 64.9f);
        if (!Physics.Raycast(alvo + Vector3.up * 8f, Vector3.down, out var hit, 20f)) return "ABORTADO: sem piso no ponto externo";
        jog.Teleportar(new Vector3(alvo.x, hit.point.y + 0.05f, alvo.z));
        return $"pos={jog.transform.position:F2}; piso={hit.collider.name}; distância da porta≈{Vector3.Distance(jog.transform.position, new Vector3(-34.51f, hit.point.y, 55.4f)):F1}m; ReeloCity; NoQuarto=false; SemGravar=true; pipa guardada";
    }
}
