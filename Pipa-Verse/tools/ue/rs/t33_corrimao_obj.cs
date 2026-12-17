using UnityEngine; using System.Text; using System.Globalization;
public static class Script { public static string Run() {
  var sb = new StringBuilder(); var ci = CultureInfo.InvariantCulture;
  foreach (var go in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) {
    if (!go.name.StartsWith("Entrada_Escadaria_1_corrimao_a")) continue;
    var cam = go.name; var tt = go; while (tt.parent != null) { tt = tt.parent; cam = tt.name + "/" + cam; }
    sb.Append(cam + " pos=" + go.position.ToString("F3") + " rot=" + go.eulerAngles.ToString("F1"));
    foreach (var c in go.GetComponents<Collider>()) sb.Append(" | " + c.GetType().Name + " trig=" + c.isTrigger + " bounds=" + c.bounds.center.ToString("F3") + "/" + c.bounds.size.ToString("F3") + (c is MeshCollider mc && mc.sharedMesh != null ? " malha=" + mc.sharedMesh.name + " v=" + mc.sharedMesh.vertexCount : "") + (c is BoxCollider b ? " box=" + b.size.ToString("F3") : ""));
    var mf = go.GetComponent<MeshFilter>(); var mr = go.GetComponent<MeshRenderer>();
    if (mr != null) sb.Append(" | render bounds=" + mr.bounds.center.ToString("F3") + "/" + mr.bounds.size.ToString("F3") + " ativo=" + mr.enabled + " mesh=" + (mf != null && mf.sharedMesh != null ? mf.sharedMesh.name + " v" + mf.sharedMesh.vertexCount : "-"));
    sb.Append("\n");
  }
  var g = GameObject.Find("Grind_Cidade/Grind_rail_Entrada_Escadaria_1_corrimao_a_87");
  if (g != null) { var bc = g.GetComponent<BoxCollider>(); sb.Append("gatilho bounds=" + bc.bounds.center.ToString("F3") + "/" + bc.bounds.size.ToString("F3") + "\n"); }
  return sb.ToString().Replace("\"", "'").Replace("\n", " ## ");
} }
