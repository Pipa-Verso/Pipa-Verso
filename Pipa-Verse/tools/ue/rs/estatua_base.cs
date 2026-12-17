using UnityEngine; using System.Linq;
public static class Script {
    public static string Run() {
        var e = GameObject.Find("ReeloCityBairros/Bairro_Arena/Estatua_Digo"); var mf = e.GetComponentInChildren<MeshFilter>(); var T = mf.transform.localToWorldMatrix;
        var V = mf.sharedMesh.vertices.Select(v => T.MultiplyPoint3x4(v)).ToArray(); float y0 = V.Min(v => v.y), y1 = V.Max(v => v.y);
        string faixa(float a, float b) { var s = V.Where(v => v.y >= y0 + a * (y1 - y0) && v.y < y0 + b * (y1 - y0)).ToArray(); return $"{a:P0}-{b:P0}: x {s.Min(v => v.x):F1}..{s.Max(v => v.x):F1} z {s.Min(v => v.z):F1}..{s.Max(v => v.z):F1}"; }
        return string.Join(" ; ", new[] { faixa(0f, 0.08f), faixa(0.08f, 0.5f), faixa(0.5f, 1f) });
    }
}
