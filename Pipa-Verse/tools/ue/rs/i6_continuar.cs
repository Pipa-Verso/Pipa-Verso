// 11/11/2026 (agente item 6): "Continuar" pelo menu leve (caminho real do jogador), sem gravar o save.
using UnityEngine;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play"; PipaVerse.Demo.EstadoDemo.SemGravar = true; Application.runInBackground = true; PipaVerse.Demo.TelaAbertura.PercursoContinuar(); return "continuar pedido; semGravar=" + PipaVerse.Demo.EstadoDemo.SemGravar; } }
