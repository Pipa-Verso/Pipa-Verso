using UnityEngine;
// Foto da câmera do jogo: nome no arquivo m1_nome.txt
public static class Script { public static string Run() {
    var n = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/rs/m1_nome.txt").Trim();
    ScreenCapture.CaptureScreenshot("D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_missao1/" + n + ".png");
    return "foto " + n;
} }
