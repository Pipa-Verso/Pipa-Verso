using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var s = ""; var l = new Vector3(671f, 0.6f, 70.2f);
  foreach (var c in Physics.OverlapBox(l, new Vector3(1.2f, 0.6f, 0.8f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) {
    if (c.bounds.size.x > 6f) continue;
    var mc = c as MeshCollider; var mf = c.GetComponent<MeshFilter>();
    s += $"{c.name} tipo={c.GetType().Name} convexo={(mc != null && mc.convex)} malhaColisor={(mc != null && mc.sharedMesh != null ? mc.sharedMesh.name + " v" + mc.sharedMesh.vertexCount + " legível=" + mc.sharedMesh.isReadable : "-")} visual={(mf != null && mf.sharedMesh != null ? mf.sharedMesh.name + " v" + mf.sharedMesh.vertexCount : "-")} caixa={c.bounds.size:F2} on={c.enabled}\n";
  } return s; } }
