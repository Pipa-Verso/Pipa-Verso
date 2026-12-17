// 29/10/2026: Play de teste — depois do sol_volta.cs, pede ao PRÓPRIO jogo para refazer a foto aérea do mapa (zera o contador
// mapCaptures do Jogo: o AtualizarMapa tira a foto de novo como no começo da sessão). Não cria câmera nem RenderTexture.
using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
  typeof(PipaVerse.Jogo).GetField("mapCaptures", F).SetValue(j, 0); typeof(PipaVerse.Jogo).GetField("mapCaptureAt", F).SetValue(j, 0.2f);
  var s = RenderSettings.sun; return "foto do mapa pedida de novo; sol ligado=" + (s != null && s.isActiveAndEnabled) + " hora=" + PipaVerse.CicloDiaNoite.Hora.ToString("F1"); } }
