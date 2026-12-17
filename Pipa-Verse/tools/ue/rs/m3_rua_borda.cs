using UnityEngine; using System.Text;
// Bordas do asfalto da Rua_Vila_Laje logo antes do degrau (z 170..174.9) e o chão logo depois (z 175.2), x −75..−45
public static class Script { public static string Run() {
    var sb = new StringBuilder();
    foreach (var z in new[] { 168f, 172f, 174.8f, 175.3f })
    {
        float x0 = float.NaN, x1 = float.NaN, y = 0; string nome = "";
        for (float x = -80; x <= -40; x += 0.1f)
            if (Physics.Raycast(new Vector3(x, 20, z), Vector3.down, out var h, 40f) && h.collider.name.StartsWith("Rua_Vila_Laje")) { if (float.IsNaN(x0)) x0 = x; x1 = x; y = h.point.y; }
        Physics.Raycast(new Vector3(-60, 20, z), Vector3.down, out var hc, 40f); nome = hc.collider ? hc.collider.name + " " + hc.point.y.ToString("F3") : "-";
        sb.AppendLine($"z {z}: asfalto x {x0:F1}..{x1:F1} y {y:F3} | em x −60: {nome}");
    }
    var r = GameObject.Find("Rua_Vila_Laje"); var mr = r ? r.GetComponent<Renderer>() : null;
    sb.AppendLine("material da rua: " + (mr ? mr.sharedMaterial.name : "-"));
    return sb.ToString();
} }
