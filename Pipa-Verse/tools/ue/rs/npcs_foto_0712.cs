// 07/12/2026 (sessão 0f182f76): print da tela do jogo (Game view) para a prova dos NPCs.
using UnityEngine;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var p = @"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-12-07\npcs\prova\npcs_" + System.DateTime.Now.ToString("HHmmss") + ".png";
  System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(p)); ScreenCapture.CaptureScreenshot(p); return "foto " + p;
} }
