using UnityEngine; using System.Text; using System.Collections.Generic;
// Grade de 20 m no Parque: em que colisor o raio de cima bate e a que altura; conta por nome.
public static class Script { public static string Run() {
    var cont = new Dictionary<string, (int n, float ymin, float ymax)>(); var sb = new StringBuilder();
    for (float x = 545; x <= 928; x += 20) for (float z = 297; z <= 581; z += 20)
    {
        if (!Physics.Raycast(new Vector3(x, 80, z), Vector3.down, out var h, 200f)) continue;
        var n = h.collider.name; var c = cont.TryGetValue(n, out var v) ? v : (0, 999f, -999f);
        cont[n] = (c.Item1 + 1, Mathf.Min(c.Item2, h.point.y), Mathf.Max(c.Item3, h.point.y));
    }
    foreach (var kv in cont) sb.AppendLine($"{kv.Key}: {kv.Value.n} pontos, y {kv.Value.ymin:F1}..{kv.Value.ymax:F1}");
    return sb.ToString();
} }
