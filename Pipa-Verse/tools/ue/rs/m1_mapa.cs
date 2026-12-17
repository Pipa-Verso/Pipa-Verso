using UnityEngine; using System.Text;
public static class Script { public static string Run() {
    var sb = new StringBuilder();
    var r = GameObject.Find("ReeloCityBairros");
    if (r) foreach (Transform c in r.transform) { var b = new Bounds(c.position, Vector3.zero); foreach (var mr in c.GetComponentsInChildren<Renderer>()) b.Encapsulate(mr.bounds); sb.AppendLine($"{c.name} pos={c.position} bounds c={b.center} ext={b.extents}"); }
    var bk = GameObject.Find("Bicicletas"); if (bk) foreach (Transform c in bk.transform) sb.AppendLine($"bike {c.name} {c.position}");
    var p = GameObject.Find("Pontos"); if (p) foreach (Transform c in p.transform) sb.AppendLine($"ponto {c.name} {c.position}");
    return sb.ToString();
} }
