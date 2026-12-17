using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() { var sb = new System.Text.StringBuilder();
  foreach (var (nome, box) in new[] { ("NO", new Bounds(new Vector3(22.05f, 4.45f, 23.95f), new Vector3(0.8f, 0.5f, 0.8f))), ("SO", new Bounds(new Vector3(22.05f, 4.45f, -7.95f), new Vector3(0.8f, 0.5f, 0.8f))), ("NE", new Bounds(new Vector3(51.95f, 4.45f, 23.95f), new Vector3(0.8f, 0.5f, 0.8f))), ("SE", new Bounds(new Vector3(51.95f, 4.45f, -7.95f), new Vector3(0.8f, 0.5f, 0.8f))) }) {
   foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => r.enabled && r.bounds.Intersects(box) && !r.transform.parent.name.Contains("Vila_Muros_T04"))) {
     var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh || !mf.sharedMesh.isReadable) { sb.AppendLine($"{nome} {r.name}: malha ilegível"); continue; }
     var M = r.transform.localToWorldMatrix; var v = mf.sharedMesh.vertices; var t = mf.sharedMesh.triangles; int n = 0; var bb = new Bounds(); bool pri = true;
     for (int i = 0; i < t.Length; i += 3) { var a = M.MultiplyPoint3x4(v[t[i]]); var b = M.MultiplyPoint3x4(v[t[i+1]]); var c = M.MultiplyPoint3x4(v[t[i+2]]);
       var tb = new Bounds(a, Vector3.zero); tb.Encapsulate(b); tb.Encapsulate(c); if (!tb.Intersects(box)) continue; n++;
       if (pri) { bb = tb; pri = false; } else bb.Encapsulate(tb);
       if (n <= 6) sb.AppendLine($"    {nome} {r.name} tri {a:F3} {b:F3} {c:F3}"); }
     sb.AppendLine($"{nome} {r.name} ({r.transform.parent.name}): {n} triângulos na caixa; limites {bb.min:F3}..{bb.max:F3} col={(r.GetComponent<Collider>()!=null)}"); } }
  return sb.ToString(); } }
