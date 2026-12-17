using UnityEngine; using System.Reflection;
// Pula o diálogo, abre a ajuda (H) e tira foto da câmera do jogo.
public static class Script { public static string Run() {
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var m = (PipaVerse.Demo.Missao)typeof(PipaVerse.Jogo).GetField("missao", F).GetValue(j);
    var av = typeof(PipaVerse.Demo.Dialogo).GetMethod("Avancar", F);
    for (int i = 0; i < 20 && m.dialogo.Ativo; i++) av.Invoke(m.dialogo, null);
    m.hud.AlternarAjuda();
    ScreenCapture.CaptureScreenshot("D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_tutorial/ajuda_disputa.png");
    return "fase=" + m.fase;
} }
