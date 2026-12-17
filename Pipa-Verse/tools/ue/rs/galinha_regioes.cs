// Só leitura: raízes da cena e limites dos bairros (Vila / Laje Nova), ponto de nascer do jogador.
using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() {
    var sb = new StringBuilder(); var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); sb.AppendLine("cena " + cena.path + " suja=" + cena.isDirty);
    foreach (var r in cena.GetRootGameObjects()) {
        sb.AppendLine($"RAIZ {r.name} ativo={r.activeSelf} filhos={r.transform.childCount}");
        if (r.name.Contains("Reelo") || r.name.Contains("Bairro") || r.name.Contains("Cidade"))
            foreach (Transform c in r.transform) {
                var rs = c.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) { sb.AppendLine($"   {c.name} (sem renderer) pos={c.position}"); continue; }
                var b = rs[0].bounds; foreach (var x in rs) b.Encapsulate(x.bounds);
                sb.AppendLine($"   {c.name} n={rs.Length} min={b.min.ToString("F0")} max={b.max.ToString("F0")}");
            }
    }
    return sb.ToString();
} }
