// T09 só leitura: geometria da borda (talude) do campão — normais, UV e o que o raio acerta
using UnityEngine; using UnityEditor; using System.Text; using System.Collections.Generic;
public static class Script { public static string Run() {
  var sb = new StringBuilder();
  var go = GameObject.Find("ReeloCityBairros/Bairro_Praca/Campao_grama_terra"); var mf = go.GetComponent<MeshFilter>(); var m = mf.sharedMesh;
  var V = m.vertices; var N = m.normals; var U = m.uv; var T = m.triangles; var M = go.transform.localToWorldMatrix;
  sb.AppendLine($"mesh {m.name} v={V.Length} t={T.Length/3} normals={N.Length} tangents={m.tangents.Length} sub={m.subMeshCount} escala={go.transform.lossyScale} rot={go.transform.eulerAngles}");
  int[] hist = new int[6]; float minY=99,maxY=-99; var alturas = new SortedDictionary<float,int>();
  for (int i=0;i<T.Length;i+=3){ Vector3 a=M.MultiplyPoint3x4(V[T[i]]),b=M.MultiplyPoint3x4(V[T[i+1]]),c=M.MultiplyPoint3x4(V[T[i+2]]);
    var n=Vector3.Cross(b-a,c-a).normalized; float ny=Mathf.Abs(n.y); int k= ny>0.999f?0: ny>0.98f?1: ny>0.9f?2: ny>0.7f?3: ny>0.3f?4:5; hist[k]++; }
  sb.AppendLine($"tris por |normal.y|: >0.999={hist[0]} 0.98-0.999={hist[1]} 0.9-0.98={hist[2]} 0.7-0.9={hist[3]} 0.3-0.7={hist[4]} <0.3={hist[5]}");
  foreach (var v in V){ var w=M.MultiplyPoint3x4(v); float y=Mathf.Round(w.y*100)/100; alturas[y]=alturas.ContainsKey(y)?alturas[y]+1:1; }
  sb.Append("alturas dos vértices (y:qtd): "); foreach (var kv in alturas) sb.Append($"{kv.Key}:{kv.Value} "); sb.AppendLine();
  int vn=0; for(int i=0;i<N.Length;i++) if (N[i].y<0.99f) vn++; sb.AppendLine($"vértices com normal.y<0.99: {vn}");
  // corte em linha descendo do centro até fora pela borda sul (z decrescendo) em x=760
  foreach (var x in new float[]{700f,760f,830f}) {
    sb.Append($"x={x}: ");
    for (float z = -5f; z >= -30f; z -= 0.5f) {
      if (Physics.Raycast(new Vector3(x, 30, z), Vector3.down, out var h, 60f)) sb.Append($"[{z:F1} {h.collider.name.Substring(0,Mathf.Min(14,h.collider.name.Length))} y={h.point.y:F2} ny={h.normal.y:F2}] ");
    }
    sb.AppendLine();
  }
  // renderers perto da borda sul (objetos de borda)
  var c0 = new Vector3(760,0.3f,-14f);
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) { if (!r.bounds.Contains(new Vector3(760, r.bounds.center.y, -15f)) && !r.bounds.Contains(new Vector3(700, r.bounds.center.y, -10f))) continue; if (r.bounds.size.x>400) continue;
    sb.AppendLine($"renderer {AnimationUtility.CalculateTransformPath(r.transform,null)} b={r.bounds.center} {r.bounds.size} mats={string.Join(",", System.Array.ConvertAll(r.sharedMaterials, q=>q?q.name:"null"))}"); }
  return sb.ToString();
}}
