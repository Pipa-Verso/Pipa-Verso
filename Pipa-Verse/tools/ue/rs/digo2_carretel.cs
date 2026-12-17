// 30/10/2026 — em Play: o carretel do Digo (se existir) mede a mão do visual novo? Mostra de quem é o osso da mão.
using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
    var orig = GameObject.Find("Moradores/Digo") ?? GameObject.Find("Digo"); if (orig == null) return "sem Digo";
    var cs = orig.GetComponentsInChildren<PipaVerse.CarretelNaMao>(true);
    if (cs.Length == 0) return "Digo sem CarretelNaMao agora";
    string s = "";
    foreach (var c in cs) {
        var mao = typeof(PipaVerse.CarretelNaMao).GetField("mao", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(c);
        var osso = mao?.GetType().GetField("osso")?.GetValue(mao) as Transform;
        string cam = ""; for (var t = osso; t != null && t != orig.transform; t = t.parent) cam = t.name + "/" + cam;
        s += $"[{c.gameObject.name}] mão: {cam} ";
    }
    return s;
} }
