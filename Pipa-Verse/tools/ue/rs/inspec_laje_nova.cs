// inspeciona ReeloCityBairros/Bairro_LajeNova antes da troca (só leitura)
using UnityEngine; using UnityEditor; using UnityEngine.SceneManagement; using System.Linq; using System.Collections.Generic;
public static class Script {
    public static string Run() {
        var cena = SceneManager.GetActiveScene(); var s = new System.Text.StringBuilder();
        s.AppendLine($"play={EditorApplication.isPlaying} cena={cena.path} suja={cena.isDirty}");
        var raiz = cena.GetRootGameObjects().FirstOrDefault(r => r.name == "ReeloCityBairros"); if (raiz == null) return s + "sem raiz";
        var b = raiz.transform.Find("Bairro_LajeNova"); if (b == null) return s + "sem Bairro_LajeNova";
        var ts = b.GetComponentsInChildren<Transform>(true);
        s.AppendLine($"Bairro_LajeNova pos {b.position} filhos diretos {b.childCount} total {ts.Length - 1}");
        var comps = new Dictionary<string, int>();
        foreach (var t in ts) foreach (var c in t.GetComponents<Component>()) { var n = c.GetType().Name; comps[n] = comps.TryGetValue(n, out var k) ? k + 1 : 1; }
        s.AppendLine("componentes: " + string.Join(", ", comps.Select(kv => kv.Key + "=" + kv.Value)));
        s.AppendLine("nomes com escada/mao: " + string.Join(", ", ts.Where(t => t.name.ToLower().Contains("mao") || t.name.ToLower().Contains("agarr")).Select(t => t.name).Take(20)));
        s.AppendLine("primeiros filhos: " + string.Join(", ", Enumerable.Range(0, Mathf.Min(15, b.childCount)).Select(i => b.GetChild(i).name)));
        return s.ToString();
    }
}
