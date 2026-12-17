// o12b: foto da tela do jogo (Game view, sem câmera extra) em production/qa/evidence
using UnityEngine;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var nome = "o12b_" + System.DateTime.Now.ToString("HHmmss") + ".png";
  var p = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/" + nome;
  ScreenCapture.CaptureScreenshot(p); return "foto pedida " + p; } }
