// 17/10/2026 (grind): só lê — nomes (agrupados) dentro do Bairro_LajeNova e onde há "Ponte"/"Passarela" na cena
using UnityEngine; using System.Linq; using System.Text; using System.Collections.Generic; using System.Text.RegularExpressions;
public static class Script { public static string Run() {
    var sb = new StringBuilder(); var cont = new Dictionary<string, int>(); var ex = new Dictionary<string, string>();
    foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
        string n = t.name.ToLower(); bool ln = t.GetComponentsInParent<Transform>().Any(p => p.name.Contains("LajeNova") || p.name.Contains("Laje_Nova"));
        if (!(n.Contains("ponte") || n.Contains("passarela") || n.Contains("bridge") || (ln && (n.Contains("guard") || n.Contains("grade") || n.Contains("corrim") || n.Contains("escad") || n.Contains("viad") || n.Contains("rampa"))))) continue;
        string k = Regex.Replace(t.name, @"[\d\.\(\)_ -]+$", ""); var r = t.GetComponent<Renderer>();
        cont[k] = cont.TryGetValue(k, out var c) ? c + 1 : 1;
        if (!ex.ContainsKey(k)) ex[k] = $"{t.name} pai={(t.parent ? t.parent.name : "-")} pos={t.position} {(r ? "b=" + r.bounds.center + " tam=" + r.bounds.size : "")} filhos={t.childCount}";
    }
    foreach (var kv in cont.OrderByDescending(x => x.Value).Take(50)) sb.AppendLine($"{kv.Value}× {kv.Key} | {ex[kv.Key]}");
    return sb.ToString();
} }
