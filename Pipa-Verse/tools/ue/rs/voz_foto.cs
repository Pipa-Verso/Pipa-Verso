// 09/10: foto da tela do jogo (conferir o texto da saudação do Digo)
using UnityEngine;
public static class Script { public static string Run() {
    var p = "D:/Pipa Verse/Pipa-Verse/tools/voz_digo/saida/foto_saudacao.png";
    ScreenCapture.CaptureScreenshot(p, 1);
    return "foto " + p + " t=" + Time.time.ToString("F1");
} }
