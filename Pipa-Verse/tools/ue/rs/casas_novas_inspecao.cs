// [16/10/2026] Casas novas: só LÊ a cena — o que existe das casas genéricas (quadras, Praça, Laje Nova) e o que depende delas.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script { public static string Run() {
    var sb = new StringBuilder();
    var cidade = GameObject.Find("ReeloCityBairros");
    var q = cidade.transform.Find("CasasQuadrasNovas");
    sb.Append($"CasasQuadrasNovas: {(q ? q.childCount : -1)} filhos, renderers {(q ? q.GetComponentsInChildren<MeshRenderer>(true).Length : 0)}; ");
    if (q) sb.Append("ex: " + string.Join(",", Enumerable.Range(0, Mathf.Min(4, q.childCount)).Select(i => q.GetChild(i).name)) + "; ");
    foreach (var b in new[] { "Bairro_Praca", "Bairro_LajeNova" }) {
        var t = cidade.transform.Find(b); if (!t) { sb.Append($"{b} NÃO ACHADO; "); continue; }
        sb.Append($"\n{b} pos={t.position} filhos={t.childCount}: ");
        sb.Append(string.Join(",", t.Cast<Transform>().Take(40).Select(c => c.name + "(" + c.childCount + ")")));
    }
    var pr = cidade.transform.Find("Bairro_Praca");
    var casas = pr.GetComponentsInChildren<Transform>(true).Where(x => System.Text.RegularExpressions.Regex.IsMatch(x.name, @"^Casa_\d+$")).ToList();
    sb.Append($"\nPraça Casa_###: {casas.Count}; ex pais: {string.Join(",", casas.Take(3).Select(c => c.parent.name + "/" + c.name + "@" + c.position))}");
    var ln = cidade.transform.Find("Bairro_LajeNova");
    var pred = ln.GetComponentsInChildren<Transform>(true).Where(x => x.name.StartsWith("Predio_")).ToList();
    sb.Append($"\nLaje Predio_*: {pred.Count}; ex: {string.Join(",", pred.Take(5).Select(c => c.parent.name + "/" + c.name + "@" + c.position))}");
    var ram = ln.GetComponentsInChildren<Transform>(true).Where(x => x.name.StartsWith("Ramal_LN") || x.name.StartsWith("Fios_LN")).ToList();
    sb.Append($"\nLaje ramais/fios: {ram.Count} ex {string.Join(",", ram.Take(3).Select(r => r.parent.name + "/" + r.name))}");
    // componentes que instanciam peças (janelas dos assets) e LODGroups
    foreach (var comp in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(c => c && (c.GetType().Name == "AberturasInstanciadas")))
        sb.Append($"\nAberturasInstanciadas em {comp.transform.parent?.name}/{comp.name}");
    int lods = Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None).Count(l => l.transform.IsChildOf(pr) || l.transform.IsChildOf(ln) || (q && l.transform.IsChildOf(q)));
    sb.Append($"\nLODGroups nos alvos: {lods}");
    // nomes que parecem combinados por material (aberturas_combinar)
    var comb = cidade.GetComponentsInChildren<Transform>(true).Where(x => x.name.Contains("Combin") || x.name.Contains("_LOD")).Take(10).Select(x => x.parent.name + "/" + x.name);
    sb.Append("\ncombinados: " + string.Join(",", comb));
    return sb.ToString();
} }
