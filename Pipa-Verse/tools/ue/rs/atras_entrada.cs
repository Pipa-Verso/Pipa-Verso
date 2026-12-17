using UnityEngine; using System.Linq;
public static class Script {
    public static string Run() {
        var sb = new System.Text.StringBuilder(); var raiz = GameObject.Find("ReeloCityBairros");
        foreach (var r in raiz.GetComponentsInChildren<Renderer>(true)) {
            var b = r.bounds; if (r.name.StartsWith("Estatua") || r.transform.parent.name.StartsWith("Estatua")) continue;
            if (b.max.x < 352 || b.min.x > 396 || b.max.z < 149.5f || b.min.z > 190) continue; if (b.size.x > 200 || b.size.z > 200) continue;
            sb.Append($"{r.transform.parent.name}/{r.name} min={b.min:F1} max={b.max:F1} ; ");
        }
        Physics.SyncTransforms();
        foreach (var z in new[] { 152f, 158f, 165f, 172f, 180f }) foreach (var x in new[] { 362f, 374f, 386f }) { bool h = Physics.Raycast(new Vector3(x, 60, z), Vector3.down, out var hit, 90, PipaVerse.Tri.MascaraCenario); sb.Append($"chao ({x},{z}): {(h ? hit.collider.name + " y=" + hit.point.y.ToString("F2") : "nada")} ; "); }
        return sb.ToString();
    }
}
