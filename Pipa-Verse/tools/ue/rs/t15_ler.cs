// T15 20/10: lista objetos de Bairro_LajeNova (leitura)
using UnityEngine; using System.Text; using System.Linq;
public static class Script { public static string Run() {
  var sb = new StringBuilder();
  foreach (var t in Resources.FindObjectsOfTypeAll<Transform>()) {
    if (t.gameObject.scene.name == null || !t.gameObject.scene.IsValid()) continue;
    var n = t.name;
    if (!(n.Contains("LajeNova") || n.Contains("Laje_Nova"))) continue;
    if (t.parent != null && (t.parent.name.Contains("LajeNova"))) continue;
    sb.Append(Path(t)).Append(" filhos=").Append(t.childCount).Append(" pos=").Append(t.position).Append("\n");
    foreach (Transform c in t) { var r = c.GetComponent<Renderer>(); sb.Append("  ").Append(c.name).Append(" ativo=").Append(c.gameObject.activeSelf).Append(" filhos=").Append(c.childCount);
      if (r) sb.Append(" b=").Append(r.bounds.center).Append(r.bounds.size); sb.Append("\n"); }
  }
  return sb.ToString(); }
  static string Path(Transform t){ return t.parent==null? t.name : Path(t.parent)+"/"+t.name; }
}
