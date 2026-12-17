using UnityEngine; using System.Linq;
public static class Script {
    public static string Run() {
        var raiz = GameObject.Find("FaunaCidade"); if (raiz == null) return "sem FaunaCidade";
        var sb = new System.Text.StringBuilder($"t={Time.time:F1} ");
        foreach (var g in new[] { "Passaros", "Insetos", "Peixes" }) {
            var bichos = raiz.transform.Find(g).GetComponentsInChildren<MeshRenderer>(false).Concat<Renderer>(raiz.transform.Find(g).GetComponentsInChildren<SkinnedMeshRenderer>(false)).ToArray();
            var shaders = string.Join("/", bichos.SelectMany(r => r.sharedMaterials).Where(m => m).Select(m => m.shader.name).Distinct());
            sb.Append($"{g}: {bichos.Length} bichos, shaders [{shaders}]; ");
            if (g == "Peixes") { int fora = bichos.Count(r => r.bounds.max.y > -0.42f); float maxY = bichos.Max(r => r.bounds.max.y); sb.Append($"peixes acima da agua: {fora}, y max {maxY:F2}; "); }
            if (g == "Insetos") { sb.Append($"altura media borboletas {bichos.Average(r => r.transform.position.y):F1}; "); }
        }
        var um = raiz.transform.Find("Passaros").GetComponentsInChildren<Transform>().Skip(5).First();
        return sb + $"exemplo passaro pos {um.position:F1}";
    }
}
