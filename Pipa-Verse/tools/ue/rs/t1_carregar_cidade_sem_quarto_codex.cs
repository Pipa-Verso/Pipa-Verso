using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Script
{
    public static string Run()
    {
        if (!Application.isPlaying) return "abortado: Play não está ativo";
        if (SceneManager.GetActiveScene().name != PipaVerse.Demo.TelaAbertura.CENA)
            return "abortado: cena ativa=" + SceneManager.GetActiveScene().name;

        PipaVerse.Demo.EstadoDemo.SemGravar = true;
        PipaVerse.ModoJogo.Atual = PipaVerse.ModoJogo.Tipo.Historia;
        var tipo = typeof(PipaVerse.Demo.TelaAbertura);
        var atual = tipo.GetField("atual", BindingFlags.Static | BindingFlags.NonPublic)?.GetValue(null);
        var ir = tipo.GetMethod("Ir", BindingFlags.Instance | BindingFlags.NonPublic, null,
            new[] { typeof(PipaVerse.Demo.TelaAbertura.Escolha), typeof(string) }, null);
        if (atual == null || ir == null) return "abortado: TelaAbertura.Ir indisponível";

        ir.Invoke(atual, new object[] { PipaVerse.Demo.TelaAbertura.Escolha.Continuar, PipaVerse.Demo.TelaAbertura.CIDADE });
        return "carregamento solicitado para ReeloCity pelo fluxo Continuar; Quarto ignorado; SemGravar ativo";
    }
}
