// 17/10/2026: só lê — como o balcão do caixa entrou nas lojas (nomes/filhos de PF_loja_*)
using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() {
    var sb = new StringBuilder(); var raiz = GameObject.Find("Lojas_Rodas"); if (!raiz) return "sem Lojas_Rodas";
    foreach (Transform pf in raiz.transform) {
        sb.AppendLine(pf.name + " filhos " + pf.childCount);
        foreach (var t in pf.GetComponentsInChildren<Transform>(true).Where(t => t.name.ToLower().Contains("balc") || t.name.ToLower().Contains("regis") || t.name.ToLower().Contains("radio") || t.parent == pf).Take(25)) {
            var mf = t.GetComponent<MeshFilter>(); sb.AppendLine($"   {t.name} pai={t.parent.name} local={t.localPosition} malha={(mf && mf.sharedMesh ? mf.sharedMesh.name + " " + mf.sharedMesh.vertexCount : "-")}");
        }
        break;
    }
    return sb.ToString();
} }
