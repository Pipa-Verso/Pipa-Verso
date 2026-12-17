using UnityEngine; using UnityEditor; using System.Linq;
public static class Script {
    public static string Run() {
        var sb = new System.Text.StringBuilder(); int ok = 0, n = 0;
        var m = GameObject.Find("Moradores");
        foreach (Transform t in m.transform) { n++; bool s = UnityEngine.AI.NavMesh.SamplePosition(t.position, out var h, 1.0f, ~0); if (s) ok++; else sb.AppendLine($"fora: {t.name} {t.position:F1}"); }
        var tri = UnityEngine.AI.NavMesh.CalculateTriangulation(); var b = new Bounds(tri.vertices[0], Vector3.zero); foreach (var v in tri.vertices) b.Encapsulate(v);
        float area = 0; for (int i = 0; i < tri.indices.Length; i += 3) area += Vector3.Cross(tri.vertices[tri.indices[i + 1]] - tri.vertices[tri.indices[i]], tri.vertices[tri.indices[i + 2]] - tri.vertices[tri.indices[i]]).magnitude * 0.5f;
        sb.Insert(0, $"moradores {ok}/{n} na navegacao; area navegavel {area:F0} m2; limites {b.min:F0}..{b.max:F0}\n");
        return sb.ToString();
    }
}
