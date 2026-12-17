using UnityEngine;
public static class Script { public static string Run() {
    var p = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    var c = $"D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_barbearia/{p.PoseClipe}_q{p.PoseQuadro:000}_{Time.frameCount}.png";
    ScreenCapture.CaptureScreenshot(c); return "foto " + c;
} }
