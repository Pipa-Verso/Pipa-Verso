using UnityEngine; using UnityEditor; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
    var sb = new StringBuilder();
    string Caminho(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
    var raiz = GameObject.Find("ReeloCityBairros");
    if (raiz) foreach (Transform b in raiz.transform) sb.AppendLine($"BAIRRO {b.name} ativo={b.gameObject.activeInHierarchy} filhos={b.childCount}");
    foreach (var g in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()) sb.AppendLine($"RAIZ {g.name} ativo={g.activeSelf}");
    var chaves = new[] { "loja", "barb", "pipa", "roupa", "wear", "shop", "store", "moda", "placa", "letreiro", "sign", "kite", "vitrine" };
    var cont = new Dictionary<string, int>();
    foreach (var t in Resources.FindObjectsOfTypeAll<Transform>().Where(t => t.gameObject.scene.IsValid()))
    {
        var n = t.name.ToLowerInvariant();
        if (!chaves.Any(k => n.Contains(k))) continue;
        var c = Caminho(t); var pai = t.parent ? Caminho(t.parent) : "";
        var chave = pai + " :: " + System.Text.RegularExpressions.Regex.Replace(t.name, @"[\._ ]?\d+$", "");
        cont[chave] = cont.TryGetValue(chave, out var v) ? v + 1 : 1;
        if (cont[chave] <= 2) sb.AppendLine($"  {c} ativo={t.gameObject.activeInHierarchy} pos={t.position}");
    }
    sb.AppendLine("--- contagem"); foreach (var kv in cont.OrderByDescending(k => k.Value).Take(60)) sb.AppendLine($"{kv.Value,4} {kv.Key}");
    return sb.ToString();
} }
