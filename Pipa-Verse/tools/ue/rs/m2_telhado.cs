using UnityEngine; using System.Text;
// Mede o telhado em volta do topo da escada mais alta (raios de cima) — modo edição serve (colisores da cena).
public static class Script { public static string Run() {
    PipaVerse.EscadaMaoDef e = null; foreach (var x in PipaVerse.EscadasMao.Todas) if (e == null || x.topo > e.topo) e = x;
    var sb = new StringBuilder($"escada {e.id} predio={e.predio} pe=({e.px},{e.pz}) n=({e.nx},{e.nz}) topo={e.topo} mureta='{e.mureta}'\n");
    var n = e.Normal; var lado = new Vector3(-n.z, 0, n.x);
    for (float d = 1; d <= 13; d += 2) { sb.Append($"dentro {d,2} m:"); for (float s = -6; s <= 6; s += 3) { var p = e.Pe - n * d + lado * s; p.y = e.topo + 20; sb.Append(Physics.Raycast(p, Vector3.down, out var h, 60f) ? $" {h.point.y:F2}({h.collider.name})" : " --"); } sb.AppendLine(); }
    return sb.ToString();
} }
