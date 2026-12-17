using UnityEngine; using System.Linq;
public static class Script {
    public static string Run() {
        var sb = new System.Text.StringBuilder(); var raiz = GameObject.Find("ReeloCityBairros/Bairro_Arena");
        foreach (var r in raiz.GetComponentsInChildren<Renderer>(true)) {
            var b = r.bounds; if (r.name.StartsWith("Estatua") || r.transform.parent.name.StartsWith("Estatua")) continue;
            if (b.max.x < 355 || b.min.x > 387 || b.max.z < 102.5f || b.min.z > 146) continue; if (b.size.x > 150) continue;
            sb.Append($"{r.transform.parent.name}/{r.name} min={b.min:F1} max={b.max:F1} ; ");
        }
        Physics.SyncTransforms();
        foreach (var z in new[] { 106f, 112f, 118f, 124f, 130f, 136f }) { bool h = Physics.Raycast(new Vector3(371, 40, z), Vector3.down, out var hit, 60, PipaVerse.Tri.MascaraCenario); sb.Append($"chao z={z}: {(h ? hit.collider.name + " y=" + hit.point.y.ToString("F2") : "nada")} ; "); }
        return sb.ToString();
    }
}
