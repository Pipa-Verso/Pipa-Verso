using UnityEngine; using UnityEditor; using System.Text; using System.Linq;
public static class Script { public static string Run() {
  var sb = new StringBuilder();
  foreach (var nome in new[]{"Casa_G124_Paredes_fada75","Casa_G124_Pedras"}) {
  var g = GameObject.Find(nome); var r = g.GetComponent<MeshRenderer>(); var mf = g.GetComponent<MeshFilter>(); var m = mf.sharedMesh;
  sb.AppendLine($"{nome} pos={g.transform.position:F3} rot={g.transform.eulerAngles:F1} esc={g.transform.lossyScale:F3} mesh={m.name} asset={AssetDatabase.GetAssetPath(m)} verts={m.vertexCount} sub={m.subMeshCount} readable={m.isReadable} static={GameObjectUtility.GetStaticEditorFlags(g)}");
  foreach (var mt in r.sharedMaterials) sb.AppendLine($"   mat {mt.name} shader={mt.shader.name} path={AssetDatabase.GetAssetPath(mt)} cull={(mt.HasProperty("_Cull")?mt.GetFloat("_Cull").ToString():"?")} side={(mt.HasProperty("_DoubleSidedEnable")?mt.GetFloat("_DoubleSidedEnable").ToString():"?")}");
  foreach (var c in g.GetComponents<Collider>()) sb.AppendLine($"   COL {c.GetType().Name} {(c is MeshCollider mc && mc.sharedMesh? mc.sharedMesh.name+" "+AssetDatabase.GetAssetPath(mc.sharedMesh):"")} {c.bounds.min:F3}..{c.bounds.max:F3}");
  int usos = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None).Count(f=>f.sharedMesh==m); sb.AppendLine("   usos do mesh na cena: "+usos);
  var v = m.vertices; var M = g.transform.localToWorldMatrix; var tri = m.triangles; int baixo=0;
  for (int i=0;i<tri.Length;i+=3){ var a=M.MultiplyPoint3x4(v[tri[i]]);var b=M.MultiplyPoint3x4(v[tri[i+1]]);var c=M.MultiplyPoint3x4(v[tri[i+2]]); var n=Vector3.Cross(b-a,c-a).normalized;
    if (Mathf.Abs(a.y)<0.06f&&Mathf.Abs(b.y)<0.06f&&Mathf.Abs(c.y)<0.06f&&Mathf.Abs(n.y)>0.9f){ baixo++; sb.AppendLine($"   tri{i/3} ny={n.y:F2} {a:F3} {b:F3} {c:F3}"); } }
  sb.AppendLine($"   tris horizontais no chao: {baixo} de {tri.Length/3}");
  var p = g.transform.parent; sb.AppendLine("   pai="+p.name+" irmaos G124: "+string.Join(",", p.Cast<Transform>().Where(t=>t.name.StartsWith("Casa_G124")).Select(t=>t.name)));
  }
  return sb.ToString(); }}
