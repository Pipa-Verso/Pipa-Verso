// 17/10/2026: só lê — fichas Genies dos vendedores das lojas de rodas importadas?
using UnityEngine; using System.Text;
public static class Script { public static string Run() {
    var sb = new StringBuilder();
    foreach (var l in new[] { "bikes", "skate" }) foreach (var b in new[] { "vila", "laje", "centro" }) {
        var s = $"vendedor_da_reelo_{l}_{b}"; sb.Append($"{s}={(Resources.Load<TextAsset>("GeniesNpcs/" + s) != null && Resources.Load<TextAsset>("GeniesNpcs/" + s + "_visual") != null ? "ok" : "falta")} ");
    }
    return sb.ToString();
} }
