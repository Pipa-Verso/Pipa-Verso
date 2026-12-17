using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() { var sb = new System.Text.StringBuilder(); Physics.SyncTransforms();
  var mk = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Rua/Objeto_1_Marcas").GetComponent<MeshFilter>(); var m = mk.sharedMesh; var v = m.vertices; var M = mk.transform.localToWorldMatrix;
  sb.AppendLine($"Objeto_1_Marcas readable={m.isReadable} subs={m.subMeshCount} tris={m.triangles.Length/3}");
  int n = 0; var t = m.triangles;
  for (int i = 0; i < t.Length; i += 3) { var a = M.MultiplyPoint3x4(v[t[i]]); var b = M.MultiplyPoint3x4(v[t[i+1]]); var c = M.MultiplyPoint3x4(v[t[i+2]]); var g = (a+b+c)/3;
    if (g.y < 3.3f || g.y > 4.6f) continue; if (!(g.x > 21.0f && g.x < 53f && g.z > -9f && g.z < 25f)) continue;
    bool perto = Mathf.Abs(g.x-22.05f)<0.6f || Mathf.Abs(g.x-51.95f)<0.6f || Mathf.Abs(g.z+7.95f)<0.6f || Mathf.Abs(g.z-23.95f)<0.6f; if (!perto) continue;
    n++; if (n <= 25) sb.AppendLine($"  tri {a:F3} {b:F3} {c:F3}"); }
  sb.AppendLine($"  triângulos de Marcas a até 0,6 m do eixo dos muros (y 3,3..4,6): {n}");
  foreach (float z in new[] { -6f, 0f, 10f, 16f, 23.5f, 24.5f, 25.5f }) { var o = new Vector3(21.80f, 3.6f, z);
    sb.AppendLine($"  raio p/ oeste de {o:F2}: " + string.Join(", ", Physics.RaycastAll(o, Vector3.left, 6f).OrderBy(h => h.distance).Select(h => $"{h.collider.name}@x={h.point.x:F3}"))); }
  foreach (float z in new[] { 0f, 16f, 23.9f }) { var o = new Vector3(21.4f, 8f, z); sb.AppendLine($"  chão em {o.x};{z}: " + string.Join(", ", Physics.RaycastAll(o, Vector3.down, 7f).OrderBy(h => h.distance).Select(h => $"{h.collider.name}@y={h.point.y:F3}"))); }
  return sb.ToString(); } }
