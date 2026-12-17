using UnityEngine; using System.Text; using System.Linq;
public static class Script { public static string Run() {
    Physics.SyncTransforms(); var sb = new StringBuilder();
    foreach (var b in Object.FindObjectsByType<PipaVerse.Bicicleta>(FindObjectsSortMode.None)) {
        foreach (var r in b.GetComponentsInChildren<Renderer>().Where(r => r.name.Contains("Wheel"))) {
            var mf = r.GetComponent<MeshFilter>(); var M = r.transform.localToWorldMatrix; float minY = 99f; Vector3 ponto = Vector3.zero;
            foreach (var v in mf.sharedMesh.vertices) { var w = M.MultiplyPoint3x4(v); if (w.y < minY) { minY = w.y; ponto = w; } }
            float chao = float.MinValue; string quem = "-";
            foreach (var h in Physics.RaycastAll(ponto + Vector3.up * 0.5f, Vector3.down, 1.5f, ~0, QueryTriggerInteraction.Ignore))
                if (h.collider.GetComponentInParent<PipaVerse.Bicicleta>() == null && h.point.y > chao) { chao = h.point.y; quem = h.collider.name; }
            sb.AppendLine($"{b.name}/{r.name}: pneu mais baixo y {minY:F3}, chão {chao:F3} ({quem}) → {(minY - chao) * 100f:F1} cm");
        }
    }
    return sb.ToString();
} }
