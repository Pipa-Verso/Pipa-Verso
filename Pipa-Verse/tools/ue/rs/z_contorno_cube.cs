// 05/11/2026 agente Z — SÓ LEITURA: arestas de contorno (1 triângulo) e lados verticais da malha Cube_Mat.2_0 do Predio_137, por faixa de x/z.
using UnityEngine; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var go = GameObject.Find("ReeloCityBairros/Bairro_Centro/PrediosNovos/Predio_137_pr_dio_para_sketchfab"); var sb = new StringBuilder();
  var mf = go.GetComponentsInChildren<MeshFilter>(false).First(m => m.name == "Cube_Mat.2_0"); var M = mf.transform.localToWorldMatrix; var v = mf.sharedMesh.vertices.Select(x => M.MultiplyPoint3x4(x)).ToArray(); var t = mf.sharedMesh.triangles;
  sb.AppendLine($"tri={t.Length/3} sub={mf.sharedMesh.subMeshCount} bounds={mf.GetComponent<Renderer>().bounds}");
  string K(Vector3 p) => Mathf.RoundToInt(p.x*200)+","+Mathf.RoundToInt(p.y*200)+","+Mathf.RoundToInt(p.z*200);
  var uso = new Dictionary<string,int>(); var arest = new Dictionary<string,(Vector3,Vector3,float)>();
  for (int k=0;k+2<t.Length;k+=3){ var nr=Vector3.Cross(v[t[k+1]]-v[t[k]],v[t[k+2]]-v[t[k]]).normalized; for(int e=0;e<3;e++){var a=v[t[k+e]];var b=v[t[k+(e+1)%3]]; string ka=K(a),kb=K(b); string kk=string.CompareOrdinal(ka,kb)<0?ka+"|"+kb:kb+"|"+ka; uso[kk]=uso.TryGetValue(kk,out var c)?c+1:1; arest[kk]=(a,b,nr.y);} }
  var cont = arest.Where(kv => uso[kv.Key]==1).Select(kv=>kv.Value).ToList();
  sb.AppendLine("contorno="+cont.Count);
  foreach (var g in cont.GroupBy(c => $"y={Mathf.Round(((c.Item1.y+c.Item2.y)/2)*20)/20:F2} ny={c.Item3:F1}")) sb.AppendLine(g.Key+" n="+g.Count()+" ex "+string.Join(" ", g.Take(4).Select(c => ((c.Item1+c.Item2)/2).ToString("F1"))));
  var vert = new List<Vector3>(); for (int k=0;k+2<t.Length;k+=3){ var nr=Vector3.Cross(v[t[k+1]]-v[t[k]],v[t[k+2]]-v[t[k]]).normalized; if (Mathf.Abs(nr.y)<0.3f && Mathf.Min(v[t[k]].y,v[t[k+1]].y,v[t[k+2]].y)<0.45f) vert.Add((v[t[k]]+v[t[k+1]]+v[t[k+2]])/3);}
  sb.AppendLine("lados_verticais_baixos="+vert.Count+" x="+(vert.Count>0?vert.Min(p=>p.x).ToString("F1")+".."+vert.Max(p=>p.x).ToString("F1"):"")+" z="+(vert.Count>0?vert.Min(p=>p.z).ToString("F1")+".."+vert.Max(p=>p.z).ToString("F1"):""));
  return sb.ToString();
} }
