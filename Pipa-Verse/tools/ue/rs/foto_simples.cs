// Tira uma foto da tela do jogo agora.
using UnityEngine; public static class Script { public static string Run() { if (!Application.isPlaying) return "fora";
  ScreenCapture.CaptureScreenshot("D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_luta/foto_simples.png", 1); return "ok " + Screen.width + "x" + Screen.height + " ts " + Time.timeScale; } }
