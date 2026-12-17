// O12L (16/11): só lê. Diagnóstico: uma casa da Praça (ARG = nome), caixa dos colisores e NavMesh do Praca.asset no meio dela, em alturas.
using UnityEngine; using UnityEngine.AI; using UnityEditor; using Unity.AI.Navigation; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  var h = GameObject.Find("@ARG@")?.transform ?? Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).First(t => t.name == "@ARG@");
  var cols = h.GetComponentsInChildren<Collider>().Where(c => !c.isTrigger && c.enabled && c.bounds.size.y > 2f).ToList(); var bb = cols[0].bounds; foreach (var c in cols) bb.Encapsulate(c.bounds);
  var sb = new StringBuilder($"{h.name}: colisores {cols.Count} caixa {bb.min:F2}..{bb.max:F2}\n");
  var d = AssetDatabase.LoadAssetAtPath<NavMeshData>("Assets/PipaVerse/Resources/NavMeshBairros/Praca.asset"); var sup = Object.FindObjectsByType<NavMeshSurface>(FindObjectsSortMode.None).ToList();
  NavMesh.RemoveAllNavMeshData(); var inst = NavMesh.AddNavMeshData(d);
  try { foreach (var y in new[] { bb.min.y, bb.min.y + 0.3f, 0.1f, 0.3f, 1f, 3f }) { var p = new Vector3(bb.center.x, y, bb.center.z); bool ok = NavMesh.SamplePosition(p, out var hh, 0.4f, NavMesh.AllAreas); sb.Append($"y {y:F2}: {(ok ? "NavMesh " + hh.position.ToString("F2") + " área " + hh.mask : "-")}\n"); }
    var hits = Physics.RaycastAll(new Vector3(bb.center.x, 30, bb.center.z), Vector3.down, 60f).OrderBy(x => x.distance).Select(x => x.collider.name + "@" + x.point.y.ToString("F2")); sb.Append("raio: " + string.Join(" | ", hits)); }
  finally { NavMesh.RemoveNavMeshData(inst); foreach (var s in sup) { s.enabled = false; s.enabled = true; } }
  return sb.ToString(); } }
