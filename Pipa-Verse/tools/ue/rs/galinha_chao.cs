// Só leitura: em grade de 3 m nos dois bairros, pontos do NavMesh e o nome do chão (malha) embaixo; agrupa por nome.
using UnityEngine; using UnityEngine.AI; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script { public static string Run() {
    var sb = new StringBuilder();
    foreach (var (nome, x0, x1, z0, z1) in new[]{("LajeNova", -180f, 160f, 175f, 406f)}) {
        var cont = new Dictionary<string, List<Vector3>>();
        for (float x = x0; x <= x1; x += 3) for (float z = z0; z <= z1; z += 3) {
            if (!Physics.Raycast(new Vector3(x, 60, z), Vector3.down, out var h, 80f, ~(1 << 8 | 1 << 9 | 1 << 10 | 1 << 11 | 1 << 13), QueryTriggerInteraction.Ignore)) continue;
            var nh = new NavMeshHit(); nh.position = h.point; if (h.normal.y < 0.97f) continue;
            string k = System.Text.RegularExpressions.Regex.Replace(h.collider.name, @"[_\.]?\d+$", "");
            if (!cont.ContainsKey(k)) cont[k] = new List<Vector3>(); cont[k].Add(nh.position);
        }
        sb.AppendLine($"== {nome}");
        foreach (var kv in cont.OrderByDescending(k => k.Value.Count).Take(25)) {
            var ys = kv.Value.Select(p => p.y); sb.AppendLine($"  {kv.Key}: {kv.Value.Count} pts y {ys.Min():F1}..{ys.Max():F1} ex {kv.Value[kv.Value.Count / 2].ToString("F1")}");
        }
    }
    return sb.ToString();
} }
