using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var b = new Bounds(); b.SetMinMax(new Vector3(@A@), new Vector3(@B@)); var s = "";
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.enabled && r.gameObject.activeInHierarchy && r.bounds.Intersects(b) && r.bounds.size.magnitude < 400)) {
    string cam = r.name; for (var p = r.transform.parent; p; p = p.parent) cam = p.name + "/" + cam; var mf = r.GetComponent<MeshFilter>();
    s += $"{cam} | {r.bounds.center} {r.bounds.size} | {(mf && mf.sharedMesh ? mf.sharedMesh.name : "-")} | {string.Join(",", r.sharedMaterials.Select(m => m ? m.name : "null"))}\n"; }
  return s; } }
