using UnityEngine; using System.Text; using System.Linq;
public static class Script { public static string Run() {
    var sb = new StringBuilder();
    // entrada da Laje Nova vinda da Vila: ao longo do eixo x -33,5 (Rua_Vila_Laje) e em volta
    foreach (var z in new[] { 175f, 185f, 195f, 205f, 215f }) { sb.Append($"z {z}:"); foreach (var x in new[] { -45f, -38f, -33.5f, -29f, -22f }) { var ok = Physics.Raycast(new Vector3(x, 60, z), Vector3.down, out var h, 120f); sb.Append(ok ? $" [{x}: {h.point.y:F1} {h.collider.name}]" : $" [{x}: --]"); } sb.AppendLine(); }
    // fundo do lago em volta do ponto testado (-112,-232): todas as batidas do raio, a mais baixa que não é água
    foreach (var p in new[] { new Vector2(-112, -232), new Vector2(-105, -220), new Vector2(-118, -245), new Vector2(-100, -240) })
    {
        var hs = Physics.RaycastAll(new Vector3(p.x, 40, p.y), Vector3.down, 80f).OrderBy(h => h.point.y).ToArray();
        sb.AppendLine($"lago ({p.x},{p.y}): " + string.Join(" | ", hs.Select(h => $"{h.point.y:F2} {h.collider.name}")));
    }
    return sb.ToString();
} }
