// 20/10/2026: teste da pílula adaptativa das moedas (só a tela, não grava o save)
using System.Reflection; using UnityEngine;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var hud = (PipaVerse.UI.HudUI)typeof(PipaVerse.Jogo).GetField("hud", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(j);
  hud.Moedas(int.Parse("@ARG@".Split('/')[0]), int.Parse("@ARG@".Split('/')[1])); return "moedas na tela: @ARG@"; } }
