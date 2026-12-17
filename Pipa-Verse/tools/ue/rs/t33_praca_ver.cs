using UnityEngine; using System.Text;
public static class Script { public static string Run() {
  var sb = new StringBuilder();
  foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) {
    if (!t.name.StartsWith("Skate_") || t.name.StartsWith("Skate_Jnt") || t.name.StartsWith("Skate_BMX") || t.name.StartsWith("Skate_do")) continue;
    var cam = t.name; var tt = t; while (tt.parent != null) { tt = tt.parent; cam = tt.name + "/" + cam; }
    sb.Append(cam + " pos=" + t.position.ToString("F2") + " rot=" + t.eulerAngles.ToString("F0") + " esc=" + t.lossyScale.ToString("F2"));
    var r = t.GetComponent<Renderer>(); if (r != null) sb.Append(" rb=" + r.bounds.center.ToString("F2") + "/" + r.bounds.size.ToString("F2"));
    var mf = t.GetComponent<MeshFilter>(); if (mf != null && mf.sharedMesh != null) sb.Append(" mesh=" + mf.sharedMesh.name + " v" + mf.sharedMesh.vertexCount + " leg=" + mf.sharedMesh.isReadable);
    foreach (var c in t.GetComponentsInChildren<Collider>()) { sb.Append(" col=" + c.GetType().Name + (c.isTrigger ? "(trig)" : "") + c.bounds.size.ToString("F2")); if (c is MeshCollider mc && mc.sharedMesh != null) sb.Append(" cm=" + mc.sharedMesh.name + " v" + mc.sharedMesh.vertexCount + " leg=" + mc.sharedMesh.isReadable); }
    sb.Append(" ## ");
  }
  return sb.Length == 0 ? "nada carregado" : sb.ToString().Replace("\"", "'");
} }
