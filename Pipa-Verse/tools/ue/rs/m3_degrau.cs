using UnityEngine; using System.Text;
// Perfil do chão na junção Rua_Vila_Laje → Laje Nova (z 168..180) em 5 faixas de x; e as bordas sul do bairro (z 170..180) de x −180 a 160.
public static class Script { public static string Run() {
    var sb = new StringBuilder();
    foreach (var x in new[] { -38f, -35.5f, -33.5f, -31.5f, -29f })
    {
        sb.Append($"x {x}:");
        for (float z = 170; z <= 178.01f; z += 0.5f) sb.Append(Physics.Raycast(new Vector3(x, 30, z), Vector3.down, out var h, 60f) ? $" {h.point.y:F2}" : " --");
        sb.AppendLine();
    }
    // outras entradas: onde o chão do bairro encontra rua/grama ao longo da borda sul, degrau > 0,2
    for (float x = -180; x <= 160; x += 2f)
    {
        float ant = float.NaN; string nAnt = "";
        for (float z = 166; z <= 182; z += 0.25f)
        {
            if (!Physics.Raycast(new Vector3(x, 30, z), Vector3.down, out var h, 60f)) continue;
            if (!float.IsNaN(ant) && h.point.y - ant > 0.2f && h.point.y - ant < 0.6f && h.collider.name.StartsWith("Chao_Nivel")) { sb.AppendLine($"degrau {h.point.y - ant:F2} em x {x} z {z} ({nAnt} → {h.collider.name})"); break; }
            ant = h.point.y; nAnt = h.collider.name;
        }
    }
    return sb.ToString();
} }
