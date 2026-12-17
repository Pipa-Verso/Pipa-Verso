using UnityEngine; using System.Linq;
public static class Script {
    public static string Run() {
        var sb = new System.Text.StringBuilder(); var raiz = GameObject.Find("ReeloCityBairros/Bairro_Arena");
        if (raiz == null) return "sem Bairro_Arena";
        foreach (var r in raiz.GetComponentsInChildren<Renderer>(true)) {
            var n = r.name; if (!(n.Contains("Plataforma_arena") || n.Contains("Campo") || n.Contains("Anel_passeio") || n.StartsWith("Arquibancada_Dir_Corpo"))) continue;
            sb.Append($"{r.transform.parent.name}/{n} min={r.bounds.min:F1} max={r.bounds.max:F1} ; ");
        }
        return sb.ToString();
    }
}
