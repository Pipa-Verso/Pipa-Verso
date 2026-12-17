// foto da Game view como está (sem câmera temporária) em production/qa/evidence/pedido-2026-12-11/ARG.png; esconde o cartão "Clique para jogar" (Jogo.revisaoFotos)
using UnityEngine; using System.Reflection;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); typeof(PipaVerse.Jogo).GetField("revisaoFotos", BindingFlags.Instance|BindingFlags.NonPublic).SetValue(j, true);
  ScreenCapture.CaptureScreenshot("D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedido-2026-12-11/cq/@ARG@.png"); return "foto @ARG@"; } }
