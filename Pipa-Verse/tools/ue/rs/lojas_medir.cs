using UnityEngine; using System.Text; using System.Collections.Generic;
// Em volta das 3 lojas (pontos do jogo): objetos perto, a parede da frente (raio vindo da rua) e alturas.
public static class Script { public static string Run() {
    var sb = new StringBuilder();
    var lojas = new Dictionary<string, Vector3> { { "pipas", new Vector3(25f, 0f, 56.5f) }, { "roupas", new Vector3(14f, 0f, 56.5f) }, { "barbearia", new Vector3(36f, 0f, 56.5f) } };
    foreach (var kv in lojas)
    {
        var p = kv.Value; sb.AppendLine($"== {kv.Key} {p}");
        // parede: da rua (z menor? maior?) para os dois lados
        foreach (var d in new[] { Vector3.forward, Vector3.back })
            if (Physics.Raycast(p + Vector3.up * 1.5f - d * 3f, d, out var h, 12f)) sb.AppendLine($"  raio {d}: bate em {h.collider.name} a {h.distance - 3f:F2} m, normal {h.normal}, ponto {h.point}");
        var perto = new SortedDictionary<float, string>();
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            var c = r.bounds.ClosestPoint(p + Vector3.up * 2f); float dd = Vector3.Distance(c, p + Vector3.up * 2f);
            if (dd < 4.5f && r.bounds.size.magnitude < 40f) { while (perto.ContainsKey(dd)) dd += 0.0001f; perto[dd] = $"{r.name} (pai {(r.transform.parent ? r.transform.parent.name : "-")}) c={r.bounds.center} tam={r.bounds.size}"; }
        }
        int n = 0; foreach (var e in perto) { if (n++ > 14) break; sb.AppendLine($"  {e.Key:F1} m: {e.Value}"); }
    }
    return sb.ToString();
} }
