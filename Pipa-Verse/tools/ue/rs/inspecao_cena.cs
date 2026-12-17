// Lista o que existe na cena ReeloCity fora da área da Vila (|x| > 165 ou z > 140 ou z < -250), sem alterar nada.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script {
    public static string Run() {
        var sb = new System.Text.StringBuilder(); var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); sb.AppendLine("cena " + cena.path);
        foreach (var raiz in cena.GetRootGameObjects()) {
            var rs = raiz.GetComponentsInChildren<Renderer>(false); var cs = raiz.GetComponentsInChildren<Collider>(false);
            sb.AppendLine($"RAIZ {raiz.name} ativo={raiz.activeSelf} renderers={rs.Length} colliders={cs.Length}");
            var porPai = new Dictionary<string, Bounds>(); var n = new Dictionary<string, int>();
            foreach (var r in rs) {
                var b = r.bounds; if (Mathf.Abs(b.center.x) < 165 && b.center.z < 140 && b.center.z > -250 && b.size.x < 340 && b.size.z < 400) continue;
                var t = r.transform; string chave = t.parent != null ? (t.parent.parent != null ? t.parent.parent.name + "/" + t.parent.name : t.parent.name) : t.name;
                if (porPai.ContainsKey(chave)) { var bb = porPai[chave]; bb.Encapsulate(b); porPai[chave] = bb; n[chave]++; } else { porPai[chave] = b; n[chave] = 1; }
            }
            foreach (var kv in porPai.OrderByDescending(k => n[k.Key]).Take(25)) sb.AppendLine($"   fora: {kv.Key} n={n[kv.Key]} min={kv.Value.min} max={kv.Value.max}");
        }
        return sb.ToString();
    }
}
