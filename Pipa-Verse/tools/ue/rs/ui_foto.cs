using UnityEngine;
public static class Script { public static string Run() {
    var n = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/rs/m1_nome.txt").Trim();
    ScreenCapture.CaptureScreenshot("D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_ui/" + n + ".png");
    return "foto " + n + " t=" + Time.realtimeSinceStartup.ToString("F0");
} }
