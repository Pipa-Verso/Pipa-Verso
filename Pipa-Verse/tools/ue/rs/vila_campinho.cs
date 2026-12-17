using UnityEngine; using UnityEngine.AI; using System.Text; using System.Linq;
// Em Play (13/10): o chão em volta do campinho da Vila (BMX_Lilas_campinho) — nome do chão, NavMesh e céu aberto, de 6 em 6 m
public static class Script { public static string Run() {
    var sb = new StringBuilder(); var c = new Vector3(-36f, 0f, 10f);
    var cps = Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Where(x => (x.bounds.center - c).magnitude < 60f && x.bounds.size.x > 8f && x.bounds.size.z > 8f && x.bounds.size.y < 3f).Select(x => $"{x.name} {x.bounds.center:F0} {x.bounds.size:F0}");
    sb.AppendLine(string.Join("\n", cps.Distinct()));
    for (int z = 36; z >= -24; z -= 6) { for (int x = -66; x <= -6; x += 6) {
        var p = new Vector3(x, 80f, z + 0f); string s = "?";
        if (Physics.Raycast(p, Vector3.down, out var h, 120f, ~0, QueryTriggerInteraction.Ignore)) {
            bool nav = NavMesh.SamplePosition(h.point, out var n, 1.5f, NavMesh.AllAreas) && Mathf.Abs(n.position.y - h.point.y) < 0.6f;
            s = (h.collider.name.Length > 8 ? h.collider.name.Substring(0, 8) : h.collider.name) + (nav ? "+" : "-") + h.point.y.ToString("F0"); }
        sb.Append(s.PadRight(13)); } sb.AppendLine($" z{z}"); }
    return sb.ToString();
} }
