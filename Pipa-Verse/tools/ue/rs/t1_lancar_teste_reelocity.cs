using System.Reflection;
using UnityEngine;

public static class Script
{
    public static string Run()
    {
        var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
        if (jogo == null || jogo.gameObject.scene.name != "ReeloCity") return "abortado: ReeloCity nao ativa";
        if (!Application.isPlaying || !PipaVerse.Demo.EstadoDemo.SemGravar) return "abortado: Play/saveguard ausente";
        const BindingFlags f = BindingFlags.Instance | BindingFlags.NonPublic;
        var tipo = typeof(PipaVerse.Jogo);
        var pipa = (PipaVerse.Pipa)tipo.GetField("pipa", f).GetValue(jogo);
        var jogador = (PipaVerse.Jogador)tipo.GetField("jogador", f).GetValue(jogo);
        if (pipa.state == PipaVerse.EstadoPipa.Cortada || pipa.state == PipaVerse.EstadoPipa.Perdida) return "abortado: pipa sem estado seguro para lancar";
        if (!pipa.Active) pipa.Lancar(jogador.PosicaoMao());
        tipo.GetField("empinando", f).SetValue(jogo, true);
        return $"scene={jogo.gameObject.scene.name}; SemGravar={PipaVerse.Demo.EstadoDemo.SemGravar}; pipa={pipa.state}; mao={jogador.PosicaoMao()}";
    }
}
