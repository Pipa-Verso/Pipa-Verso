using UnityEngine; using System.Reflection;
public static class Script {
    public static string Run() {
        if (!Application.isPlaying) return "ERRO: fora do Play";
        var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var mg = j.GetComponent<PipaVerse.Mergulho>();
        int m = PipaVerse.Tri.MascaraCenario; var c = new Vector3(-112f, 0f, -232f); var sb = new System.Text.StringBuilder();
        for (int a = 0; a < 16; a++) {
            var d = Quaternion.Euler(0, a * 22.5f, 0) * Vector3.forward;
            for (float s = 2f; s < 60f; s += 0.1f) {
                var p = c + d * s;
                if (PipaVerse.AguaMundo.Nivel(p) != null) continue;
                // primeiro ponto sem água: chão da borda; jogador 0,25 m para dentro da terra, olhando para a água
                if (!Physics.Raycast(p + Vector3.up * 20f, Vector3.down, out var h, 40f, m)) break;
                var pe = h.point - d * 0.0f + d * 0.25f;
                if (!Physics.Raycast(pe + Vector3.up * 20f, Vector3.down, out var h2, 40f, m)) break;
                j.Teleportar(h2.point); j.facing = PipaVerse.Tri.YawDe(-d); j.transform.rotation = PipaVerse.Tri.Rot(j.facing);
                Physics.SyncTransforms();
                bool ok = mg.PodeDaBorda(out var o, out var ag);
                sb.Append($"dir{a}: borda a {s:F1} m, chão {h2.point.y:F2}, água {ag:F2} pode={ok}; ");
                if (ok) return "PRONTO " + sb + $" origem {o:F2}";
                break;
            }
        }
        return "nenhuma borda boa: " + sb;
    }
}
