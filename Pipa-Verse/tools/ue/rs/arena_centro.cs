using UnityEngine; using System.Linq;
public static class Script {
    public static string Run() {
        var sb = new System.Text.StringBuilder(); var raiz = GameObject.Find("ReeloCityBairros/Bairro_Arena");
        foreach (var r in raiz.GetComponentsInChildren<Renderer>(true)) {
            var b = r.bounds; if (b.center.x < 295 || b.center.x > 447 || b.center.z < -10 || b.center.z > 108 || b.size.x > 100) continue;
            sb.Append($"{r.transform.parent.name}/{r.name} min={b.min:F1} max={b.max:F1} ; ");
        }
        return sb.ToString();
    }
}
