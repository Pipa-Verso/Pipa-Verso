using UnityEngine; using System.Text; using System.Linq;
public static class Script { public static string Run() { var sb = new StringBuilder();
  foreach (var n in "@ARG@".Split('|')) { var g = GameObject.Find(n); if (!g) { sb.AppendLine("NAO " + n); continue; }
    sb.AppendLine("## " + n + " pos=" + g.transform.position.ToString("F2"));
    foreach (var r in g.GetComponentsInChildren<Renderer>(false)) { var b = r.bounds; var mf = r.GetComponent<MeshFilter>();
      var cs = r.GetComponents<Collider>().Select(c => c.GetType().Name + (c is MeshCollider m ? (m.convex ? "cvx" : "") + "(" + (m.sharedMesh ? m.sharedMesh.name : "-") + ")" : "") + (c.enabled ? "" : "OFF")).ToArray();
      sb.AppendLine($"  R {r.name} tri={(mf && mf.sharedMesh ? mf.sharedMesh.triangles.Length / 3 : 0)} tam=({b.size.x:F2},{b.size.y:F2},{b.size.z:F2}) min=({b.min.x:F2},{b.min.y:F2},{b.min.z:F2}) col=[{string.Join(",", cs)}]"); }
    foreach (var c in g.GetComponentsInChildren<Collider>(false)) if (!c.GetComponent<Renderer>()) { var b = c.bounds; sb.AppendLine($"  C {c.name} {c.GetType().Name}{(c is MeshCollider m && m.convex ? "cvx" : "")} tam=({b.size.x:F2},{b.size.y:F2},{b.size.z:F2}) min=({b.min.x:F2},{b.min.y:F2},{b.min.z:F2}) en={c.enabled} trig={c.isTrigger}"); }
  }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/predios/ver2.txt", sb.ToString()); return "ok"; } }
