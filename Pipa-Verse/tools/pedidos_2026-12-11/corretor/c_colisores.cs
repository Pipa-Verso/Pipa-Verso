// Pedido 11/12 item 9 (guia nova): para as malhas da esquina da img07, diz qual malha o MeshCollider usa (a do visual ou outra) e onde fica.
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() { var sb = new System.Text.StringBuilder();
  foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) { var b = mr.bounds; if (b.max.x < 262 || b.min.x > 292 || b.max.z < 462 || b.min.z > 492 || b.min.y > 1f) continue; var mf = mr.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
    var n = mr.name; if (!(n.Contains("Calcad") || n.Contains("Asfalt") || n.Contains("Guia") || n.Contains("Meio"))) continue; var t = mr.transform; string cam = t.name; for (var p = t.parent; p; p = p.parent) cam = p.name + "/" + cam;
    var cs = mr.GetComponents<Collider>(); sb.Append(cam).Append(" | visual=").Append(AssetDatabase.GetAssetPath(mf.sharedMesh)).Append(" mats=").Append(string.Join(",", mr.sharedMaterials.Select(m => m ? m.name : "?")));
    foreach (var c in cs) { sb.Append(" | ").Append(c.GetType().Name); if (c is MeshCollider mc) sb.Append(mc.sharedMesh == mf.sharedMesh ? "=MESMA" : "=" + AssetDatabase.GetAssetPath(mc.sharedMesh) + ":" + (mc.sharedMesh ? mc.sharedMesh.name : "null")); }
    sb.Append(" || "); }
  return sb.ToString(); } }
