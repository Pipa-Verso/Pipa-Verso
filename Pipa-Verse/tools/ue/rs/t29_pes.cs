using UnityEngine; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() { string s = "";
  foreach (var n in new[]{"Criança na amarelinha 1","Criança na amarelinha 2"}) {
    var t = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).First(m => m.name == n).transform;
    s += $"{n}: raiz={t.position.ToString("F2")} esc={t.lossyScale.x:F2}\n";
    foreach (var r in t.GetComponentsInChildren<SkinnedMeshRenderer>()) { if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
      var bm = new Mesh(); r.BakeMesh(bm, true); var M = r.transform.localToWorldMatrix; var w = bm.vertices.Select(v => M.MultiplyPoint3x4(v)).ToList(); Object.Destroy(bm);
      float ymin = w.Min(p => p.y); var low = w.Where(p => p.y < ymin + 0.25f).ToList();
      s += $"  {r.name} verts={w.Count} y={ymin:F2}..{w.Max(p=>p.y):F2} baixos={low.Count} x={low.Min(p=>p.x):F2}..{low.Max(p=>p.x):F2} z={low.Min(p=>p.z):F2}..{low.Max(p=>p.z):F2} bounds={r.bounds.center.ToString("F2")} {r.bounds.size.ToString("F2")}\n"; }
  }
  return s; } }
