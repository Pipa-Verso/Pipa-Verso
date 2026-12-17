// Só leitura: nomes/limites dos objetos de rua/calçada/chão e da mata, para escolher onde os animais andam.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
    public static string Run() {
        var sb = new StringBuilder(); var cont = new Dictionary<string, int>(); var lim = new Dictionary<string, Bounds>();
        foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
            if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
            string n = System.Text.RegularExpressions.Regex.Replace(r.name, @"[_\.\s]?\d+$", "");
            string ln = n.ToLower();
            if (!(ln.Contains("rua") || ln.Contains("cal") || ln.Contains("chao") || ln.Contains("asfalt") || ln.Contains("pra") || ln.Contains("campo") || ln.Contains("mata") || ln.Contains("morro") || ln.Contains("arv") || ln.Contains("tree") || ln.Contains("beco") || ln.Contains("viela") || ln.Contains("grama"))) continue;
            string k = (r.transform.parent ? r.transform.parent.name + "/" : "") + n;
            if (cont.ContainsKey(k)) { cont[k]++; var b = lim[k]; b.Encapsulate(r.bounds); lim[k] = b; } else { cont[k] = 1; lim[k] = r.bounds; }
        }
        foreach (var kv in cont.OrderByDescending(k => k.Value).Take(60)) sb.AppendLine($"{kv.Key} n={kv.Value} min={lim[kv.Key].min.ToString("F0")} max={lim[kv.Key].max.ToString("F0")}");
        var j = GameObject.Find("Jogador") ?? GameObject.FindWithTag("Player"); if (j) sb.AppendLine("jogador " + j.name + " " + j.transform.position);
        sb.AppendLine("camadas: " + string.Join(",", Enumerable.Range(0, 32).Select(i => LayerMask.LayerToName(i)).Where(s => s != "")));
        return sb.ToString();
    }
}
