using UnityEngine; using System.Linq;
public static class Script {
    public static string Run() {
        var sb = new System.Text.StringBuilder(); var raiz = GameObject.Find("ReeloCityBairros/Bairro_Arena");
        foreach (Transform g in raiz.GetComponentsInChildren<Transform>(true)) {
            if (g.parent == null || g.childCount == 0) continue;
            var rs = g.GetComponentsInChildren<Renderer>(true); if (rs.Length == 0) continue; var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            if (g.parent.name == "Bairro_Arena" || g.parent.parent?.name == "Bairro_Arena") sb.Append($"{g.name} n={rs.Length} min={b.min:F0} max={b.max:F0} ; ");
        }
        return sb.ToString();
    }
}
