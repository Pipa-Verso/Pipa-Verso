// Sobe o modelo dos 4 prefabs de gato 3 mm (no jogo a malha chegava a −2,7 mm do chão nas misturas de animação).
using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "em Play: nada feito"; string r = "";
    foreach (var cor in new[]{ "Laranjado", "Branco", "Preto", "Siames" }) {
        var cam = $"Assets/PipaVerse/Resources/Animais/Gatos/Gato_{cor}.prefab"; var raiz = PrefabUtility.LoadPrefabContents(cam);
        var mod = raiz.transform.Find("Modelo"); var p = mod.localPosition; p.y = 0.003f; mod.localPosition = p;
        PrefabUtility.SaveAsPrefabAsset(raiz, cam, out bool ok); PrefabUtility.UnloadPrefabContents(raiz); r += $"{cor}: y={p.y} salvo={ok}\n";
    }
    return r;
} }
