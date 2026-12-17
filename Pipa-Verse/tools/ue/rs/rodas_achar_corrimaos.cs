// 17/10/2026 (grind): só lê — objetos da cena com cara de corrimão/grade/guarda-corpo/ponte (para virar trilho de grind)
using UnityEngine; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script { public static string Run() {
    var sb = new StringBuilder(); var cont = new Dictionary<string, int>(); var ex = new Dictionary<string, string>();
    foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
        string n = t.name.ToLower();
        if (!(n.Contains("corrim") || n.Contains("grade") || n.Contains("guarda") || n.Contains("rail") || n.Contains("ponte") || n.Contains("handrail") || n.Contains("railing") || n.Contains("parapeito") || n.Contains("escada"))) continue;
        string k = System.Text.RegularExpressions.Regex.Replace(t.name, @"[\d\.\(\)_ -]+$", "");
        var r = t.GetComponent<Renderer>();
        cont[k] = cont.TryGetValue(k, out var c) ? c + 1 : 1;
        if (!ex.ContainsKey(k)) ex[k] = $"{t.name} pai={(t.parent ? t.parent.name : "-")} pos={t.position} {(r ? "tam=" + r.bounds.size : "")}";
    }
    foreach (var kv in cont.OrderByDescending(x => x.Value).Take(60)) sb.AppendLine($"{kv.Value}× {kv.Key} | {ex[kv.Key]}");
    return sb.ToString();
} }
