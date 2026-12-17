using UnityEngine; using UnityEditor; using System.Text; using System.Collections.Generic;
// Triângulos de cada peça das casas G121/G122/G124 que ficam na frente da parede (z > frente + 0,03), agrupados por caixa.
public static class Script { public static string Run() {
    var sb = new StringBuilder();
    var frente = new Dictionary<string, float> { { "Casa_G121", 55.0f }, { "Casa_G122", 55.0f }, { "Casa_G124", 54.61f } };
    foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
        string casa = null; foreach (var k in frente.Keys) if (r.name.StartsWith(k)) casa = k;
        if (casa == null || r.name.Contains("CaixaDagua") || r.name.Contains("EscadaMao")) continue;
        var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
        var m = mf.sharedMesh; var v = m.vertices; var t = m.triangles; var M = r.transform.localToWorldMatrix;
        int n = 0, nFrente = 0; var b = new Bounds(); bool ini = false; var bf = new Bounds(); bool inif = false;
        for (int i = 0; i < t.Length; i += 3) {
            Vector3 a = M.MultiplyPoint3x4(v[t[i]]), c = M.MultiplyPoint3x4(v[t[i + 1]]), d = M.MultiplyPoint3x4(v[t[i + 2]]);
            var cen = (a + c + d) / 3f; var nor = Vector3.Cross(c - a, d - a).normalized;
            if (cen.z > frente[casa] + 0.03f) { n++; if (!ini) { b = new Bounds(cen, Vector3.zero); ini = true; } b.Encapsulate(a); b.Encapsulate(c); b.Encapsulate(d); }
            if (Mathf.Abs(cen.z - frente[casa]) < 0.03f && nor.z > 0.9f) { nFrente++; if (!inif) { bf = new Bounds(cen, Vector3.zero); inif = true; } bf.Encapsulate(a); bf.Encapsulate(c); bf.Encapsulate(d); }
        }
        if (n > 0 || nFrente > 0) sb.AppendLine($"{r.name}: salientes={n} x {b.min.x:F2}..{b.max.x:F2} y {b.min.y:F2}..{b.max.y:F2} z {b.min.z:F2}..{b.max.z:F2} | face_frente={nFrente} x {bf.min.x:F2}..{bf.max.x:F2} y {bf.min.y:F2}..{bf.max.y:F2}");
    }
    return sb.ToString();
} }
