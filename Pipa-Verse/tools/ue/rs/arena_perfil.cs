using UnityEngine; using System.Text;
public static class Script { public static string Run() {
    var sb = new StringBuilder();
    // perfil norte-sul em várias linhas x (de 300 a 445): onde a altura sobe da praça (0,15) para a plataforma (3,15)
    for (float x = 300; x <= 445; x += 7.5f)
    {
        float ant = float.NaN, zIni = float.NaN, zFim = float.NaN; string nome = "";
        for (float z = -140; z <= -20; z += 0.25f)
        {
            if (!Physics.Raycast(new Vector3(x, 60, z), Vector3.down, out var h, 120f)) continue;
            float y = h.point.y;
            if (float.IsNaN(zIni) && y > 0.4f && y < 3.3f && !float.IsNaN(ant) && ant < 0.4f) { zIni = z; nome = h.collider.name; }
            if (!float.IsNaN(zIni) && float.IsNaN(zFim) && y >= 3.1f) zFim = z;
            ant = y;
        }
        sb.AppendLine($"x {x}: sobe em z {zIni} ({nome}) e chega a 3,15 em z {zFim}");
    }
    return sb.ToString();
} }
