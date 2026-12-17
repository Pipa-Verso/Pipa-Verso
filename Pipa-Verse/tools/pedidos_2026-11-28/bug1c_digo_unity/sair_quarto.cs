// BUG1C (2º): no quarto, sai pela porta pelo mesmo código da porta (Jogo.TesteSairDoQuarto -> SairParaORuaDepoisDoVideo -> IrParaCidadeDoQuarto -> cidade com PrologoNaRua + estado do quarto)
using System.Reflection; using UnityEngine;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play"; var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo";
  if (j.gameObject.scene.name != PipaVerse.Demo.TelaAbertura.QUARTO) return "não está no quarto: " + j.gameObject.scene.name;
  typeof(PipaVerse.Jogo).GetMethod("TesteSairDoQuarto", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(j, null); return "saindo do quarto pela porta"; } }
