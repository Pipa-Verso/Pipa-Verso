// 30/10/2026 — em Play: escala do Digo da cena, do motor e do visual novo, e altura real (bounds das malhas visíveis).
using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
    var orig = GameObject.Find("Moradores/Digo") ?? GameObject.Find("Digo"); if (orig == null) return "sem Digo";
    var dv = orig.GetComponent<PipaVerse.Avatares.DigoNovoVisual>();
    string s = $"Digo raiz escala={orig.transform.lossyScale.y:F3} local={orig.transform.localScale.y:F3} pai={(orig.transform.parent ? orig.transform.parent.name + " " + orig.transform.parent.lossyScale.y.ToString("F3") : "-")}";
    if (dv?.Motor) s += $" | motor {dv.Motor.name} escala={dv.Motor.lossyScale.y:F3} local={dv.Motor.localScale.y:F3}";
    if (dv?.Visual) {
        s += $" | visual escala={dv.Visual.lossyScale.y:F3}";
        var rs = dv.Visual.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r.enabled && r.gameObject.activeInHierarchy).ToArray();
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        s += $" | altura visual {b.size.y:F3} (chão {b.min.y:F2})";
        var an = dv.Visual.GetComponent<Animator>(); var h = an.GetBoneTransform(HumanBodyBones.Hips); var hd = an.GetBoneTransform(HumanBodyBones.Head);
        s += $" | hips local {h.localPosition} cabeça-quadril {(hd.position.y - h.position.y):F3}";
    }
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    if (j) { var rj = j.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r.enabled).ToArray(); if (rj.Length > 0) { var b = rj[0].bounds; foreach (var r in rj) b.Encapsulate(r.bounds); s += $" | jogador altura {b.size.y:F3}"; } }
    return s;
} }
