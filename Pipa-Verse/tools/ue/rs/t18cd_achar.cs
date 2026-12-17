// t18 (12/11/2026): SÓ LÊ. Lista as casas Praca_Casa1 (raízes em ReeloCityBairros/CasasNovas/*) com posição e giro, ordenadas pela
// distância ao centro dos prédios do Centro; e conta onde estão.
using UnityEngine; using System.Linq; using System.Text;
public static class Script {
  public static string Run() {
    if (Application.isPlaying) PipaVerse.CicloDiaNoite.DefinirHora(10.5f);
    var casas = Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None).Select(g => g.transform).Where(t => t.GetComponentsInChildren<MeshRenderer>(true).Any(r => r.sharedMaterials.Any(m => m && (m.name.StartsWith("Praca_Casa1") || m.name.StartsWith("Wall_001"))))).ToList();
    var centro = GameObject.Find("ReeloCityBairros/Centro") ?? GameObject.Find("Centro");
    Vector3 c = centro ? centro.transform.position : Vector3.zero;
    if (centro) { var rs = centro.GetComponentsInChildren<Renderer>(true); if (rs.Length > 0) { var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); c = b.center; } }
    var sb = new StringBuilder($"{casas.Count} LODGroups com material da Praca_Casa1; centro={c}\n");
    foreach (var t in casas.OrderBy(t => (t.position - c).sqrMagnitude).Take(25)) sb.AppendLine($"{t.parent?.name}/{t.name} pos={t.position} rotY={t.eulerAngles.y:0} d={(t.position - c).magnitude:0}");
    return sb.ToString();
  }
}
