// [20/10 T10] Só LÊ: perfil do chão (colisores e malhas visíveis) entre a parede (z 55) e a calçada, na frente da mecânica.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
    public static string Run() {
        var sb = new StringBuilder();
        foreach (float x in new[] { -12.9f, -12.68f, -12.4f, -11.08f, -10.48f }) {
            sb.Append($"x={x}: ");
            for (float z = 55.0f; z <= 55.75f; z += 0.05f) {
                var hs = Physics.RaycastAll(new Vector3(x, 3, z), Vector3.down, 5f).Where(h => !h.collider.name.StartsWith("Collider_")).OrderBy(h => h.distance).ToArray();
                sb.Append($"[{z:F2} {(hs.Length > 0 ? hs[0].collider.name.Substring(0, Mathf.Min(10, hs[0].collider.name.Length)) + " " + hs[0].point.y.ToString("F3") : "-")}] ");
            }
            sb.AppendLine();
        }
        // malhas visíveis com bounds cobrindo a área
        var area = new Bounds(new Vector3(-11.7f, 0.1f, 55.3f), new Vector3(2.8f, 0.6f, 0.6f));
        foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            if (r.enabled && r.bounds.Intersects(area) && r.bounds.size.magnitude < 400) sb.AppendLine($"renderer {r.name} bounds {r.bounds.min}..{r.bounds.max} pai {(r.transform.parent ? r.transform.parent.name : "")}");
        return sb.ToString();
    }
}
