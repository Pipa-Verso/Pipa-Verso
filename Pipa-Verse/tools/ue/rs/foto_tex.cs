using UnityEngine; using System.Collections;
// Foto lendo a imagem no fim do quadro (CaptureScreenshotAsTexture), sem câmera extra. Nome em m1_nome.txt.
public static class Script { public static string Run() {
    var n = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/rs/m1_nome.txt").Trim();
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    IEnumerator F() { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture();
        System.IO.File.WriteAllBytes("D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_lojas/" + n + ".png", t.EncodeToPNG());
        float s = 0; var px = t.GetPixels(0, 0, t.width, t.height); for (int i = 0; i < px.Length; i += 997) s += px[i].grayscale;
        System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_lojas/" + n + ".txt", $"{t.width}x{t.height} brilho {s / (px.Length / 997f):F3}"); Object.Destroy(t); }
    j.StartCoroutine(F()); return "foto_tex " + n;
} }
