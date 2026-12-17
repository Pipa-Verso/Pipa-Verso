using UnityEngine;
public static class Script {
    public static string Run() {
        var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
        var c = $"D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_afundar/{j.PoseClipe}_q{j.PoseQuadro:00}_{Time.frameCount}.png";
        ScreenCapture.CaptureScreenshot(c); return "foto " + c;
    }
}
