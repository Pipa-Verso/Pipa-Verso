// 17/10/2026 (pistas): só lê — superfícies de NavMesh da cena e se o meio de cada pista está no NavMesh
using UnityEngine; using UnityEngine.AI; using System.Text; using Unity.AI.Navigation;
public static class Script { public static string Run() {
    var sb = new StringBuilder();
    foreach (var s in Object.FindObjectsByType<NavMeshSurface>(FindObjectsSortMode.None))
        sb.AppendLine($"superfície {s.name} agente={NavMesh.GetSettingsNameFromID(s.agentTypeID)} coleta={s.collectObjects} camadas={s.layerMask.value} dados={(s.navMeshData ? s.navMeshData.name : "nenhum")} usar={s.useGeometry}");
    foreach (var n in new[] { "pista_skate_vila", "pista_skate_laje", "pista_skate_centro" }) {
        var t = GameObject.Find("Pontos/" + n); if (!t) continue;
        foreach (var off in new[] { Vector3.zero, new Vector3(-14f, 0, 0), new Vector3(14f, 0, 0), new Vector3(0, 0, 0) }) {
            var p = t.transform.TransformPoint(off); bool ok = NavMesh.SamplePosition(p, out var h, 1.5f, NavMesh.AllAreas);
            sb.AppendLine($"{n} {off}: navmesh {(ok ? "SIM y=" + h.position.y.ToString("0.00") + " dist " + Vector3.Distance(h.position, p).ToString("0.00") : "não")}");
        }
    }
    return sb.ToString();
} }
