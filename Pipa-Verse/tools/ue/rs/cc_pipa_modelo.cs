// 29/10/2026 (pipa-verse-cc): o que tem dentro de Pipa/Corpo/Modelo (só lê)
using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var p = GameObject.Find("Pipa"); if (p == null) return "sem Pipa"; var m = p.transform.Find("Corpo/Modelo"); if (m == null) return "sem Modelo";
  var s = new System.Text.StringBuilder($"filhos={m.childCount} ativo={m.gameObject.activeInHierarchy} pos={m.position} ");
  foreach (Transform c in m) { var rs = c.GetComponentsInChildren<Renderer>(); long tri = 0; int vis = 0; foreach (var r in rs) { if (r.isVisible && r.enabled) vis++; var f = r.GetComponent<MeshFilter>(); if (f && f.sharedMesh) for (int k = 0; k < f.sharedMesh.subMeshCount; k++) tri += f.sharedMesh.GetIndexCount(k) / 3; }
    s.Append($"| {c.name} ativo={c.gameObject.activeSelf} r={rs.Length} vis={vis} tri={tri / 1000}k lod={(c.GetComponentInChildren<LODGroup>() != null)} "); }
  return s.ToString(); } }
