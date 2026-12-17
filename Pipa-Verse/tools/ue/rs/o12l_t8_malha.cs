// O12L (16/11): só lê. Malha da T8_Recepcao (vértices por faixa de z e altura) e peças da T8 na frente (z < 366, y < 8).
using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  var t = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(x => x.name == "T8_Recepcao");
  var mf = t.GetComponent<MeshFilter>(); var mc = t.GetComponent<MeshCollider>(); var m = mf.sharedMesh;
  var w = m.vertices.Select(v => t.TransformPoint(v)).ToArray(); var sb = new StringBuilder($"malha {m.name} {AssetDatabase.GetAssetPath(m)} v {w.Length} sub {m.subMeshCount} col {(mc ? mc.sharedMesh.name + " " + AssetDatabase.GetAssetPath(mc.sharedMesh) : "-")} prefab {PrefabUtility.IsPartOfPrefabInstance(t)} pai {t.parent.name} lossy {t.lossyScale}\n");
  foreach (var g in w.GroupBy(v => Mathf.Floor(v.z * 4f) / 4f).OrderBy(g => g.Key).Take(30)) sb.Append($"z {g.Key:F2}: {g.Count()} v, y {g.Min(v => v.y):F2}..{g.Max(v => v.y):F2}, x {g.Min(v => v.x):F2}..{g.Max(v => v.x):F2}\n");
  sb.Append($"y>10: {w.Count(v => v.y > 10)} vértices, z {w.Where(v => v.y > 10).DefaultIfEmpty().Min(v => v.z):F2}..{w.Where(v => v.y > 10).DefaultIfEmpty().Max(v => v.z):F2}\n");
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) { var b = r.bounds; if (b.min.z < 366 && b.max.z > 362 && b.min.x < 455 && b.max.x > 442 && b.min.y < 8 && r.transform != t) sb.Append($"frente: {r.name} pai {r.transform.parent?.name} {b.min:F2}..{b.max:F2}\n"); }
  return sb.ToString(); } }
