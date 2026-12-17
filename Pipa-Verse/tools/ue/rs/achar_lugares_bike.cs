using UnityEngine; using UnityEngine.AI;
public static class Script { public static string Run() {
    var ancoras = new (string, Vector3)[] { ("inicio", new Vector3(-30, 6, -20)), ("praca", new Vector3(26, 6, -26)), ("oficina", new Vector3(7, 0, 56.5f)),
        ("campinho", new Vector3(-37, 3, 8)), ("lajes", new Vector3(62, 6, 0)), ("mirante", new Vector3(0, 13, -88)), ("entrada", new Vector3(-4, 0, 66)), ("beco", new Vector3(-16.5f, 3, 34)) };
    var sb = new System.Text.StringBuilder();
    foreach (var (nome, a) in ancoras)
    {
        string melhor = "nada";
        for (float r = 2f; r <= 16f && melhor == "nada"; r += 2f)
            for (int k = 0; k < 16 && melhor == "nada"; k++)
            {
                float ang = k * Mathf.PI / 8f;
                var p = a + new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * r;
                if (!Physics.Raycast(p + Vector3.up * 30f, Vector3.down, out var hit, 80f, ~0, QueryTriggerInteraction.Ignore)) continue;
                if (hit.normal.y < 0.97f) continue;
                if (!NavMesh.SamplePosition(hit.point, out var nh, 0.3f, NavMesh.AllAreas)) continue;
                // espaço livre: bike 1,1 x 0,5 x 1,0 (e um pouco de folga para montar)
                var c = Physics.OverlapBox(hit.point + Vector3.up * 0.6f, new Vector3(0.7f, 0.5f, 0.9f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
                if (c.Length > 0) continue;
                melhor = $"{hit.point:F2} chão={hit.collider.name}";
            }
        sb.AppendLine($"{nome}: {melhor}");
    }
    return sb.ToString();
} }
