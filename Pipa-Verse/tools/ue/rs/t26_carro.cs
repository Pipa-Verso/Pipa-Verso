// T26 (23/11): como é um carro do tráfego (colisor, Rigidbody, renderers), para a pipa pousada sair de baixo dele.
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script {
  public static string Run() {
    var t = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).FirstOrDefault(x => x.name.StartsWith("Trafego_") && x.GetComponentInChildren<Collider>() != null);
    if (t == null) return "sem carro";
    var sb = new System.Text.StringBuilder($"{t.name} pai={(t.parent ? t.parent.name : "-")} static={t.gameObject.isStatic} rb={(t.GetComponentInChildren<Rigidbody>() != null)} comps={string.Join(",", t.GetComponents<Component>().Select(c => c.GetType().Name))} | ");
    foreach (var c in t.GetComponentsInChildren<Collider>()) sb.Append($"col {c.name} {c.GetType().Name} b={c.bounds.size} layer={LayerMask.LayerToName(c.gameObject.layer)} na mascara={((PipaVerse.Tri.MascaraCenario >> c.gameObject.layer) & 1)} | ");
    var rs = t.GetComponentsInChildren<Renderer>(); var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
    sb.Append($"renderers {rs.Length} caixa {bb.size} min.y {bb.min.y:0.00} centro {bb.center}");
    return sb.ToString();
  }
}
