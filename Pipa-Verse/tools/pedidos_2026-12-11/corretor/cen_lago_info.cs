using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var sb=new System.Text.StringBuilder();
  var g=GameObject.Find("ReeloCityBairros/Chao_grama_cidade"); var mf=g.GetComponent<MeshFilter>(); var m=mf.sharedMesh;
  sb.Append($"grama: mesh={m.name} v={m.vertexCount} sub={m.subMeshCount} readable={m.isReadable} path={UnityEditor.AssetDatabase.GetAssetPath(m)} col={(g.GetComponent<MeshCollider>()?.sharedMesh?.name)} | ");
  var v=m.vertices; var t=m.triangles; var W=g.transform.localToWorldMatrix; int n=0; float area=0;
  for(int i=0;i<t.Length;i+=3){ var a=W.MultiplyPoint3x4(v[t[i]]); if(Mathf.Abs(a.x-876)<30&&Mathf.Abs(a.z-276)<22){ n++; var b=W.MultiplyPoint3x4(v[t[i+1]]); var c=W.MultiplyPoint3x4(v[t[i+2]]); area+=Vector3.Cross(b-a,c-a).magnitude/2; } }
  sb.Append($"tris perto do lago={n} area media={(n>0?area/n:0):F2} | ");
  var gb=GameObject.Find("ReeloCityBairros/Bairro_Parque/Terreno_borda_lago"); var mb=gb.GetComponent<MeshFilter>().sharedMesh;
  sb.Append($"borda: mesh={mb.name} v={mb.vertexCount} readable={mb.isReadable} path={UnityEditor.AssetDatabase.GetAssetPath(mb)} mats={string.Join(",",gb.GetComponent<Renderer>().sharedMaterials.Select(x=>x.name))} comps={string.Join(",",gb.GetComponents<Component>().Select(c=>c.GetType().Name))} | ");
  var vb=mb.vertices.Select(x=>gb.transform.TransformPoint(x)).ToArray(); sb.Append($"borda y min={vb.Min(x=>x.y):F2} max={vb.Max(x=>x.y):F2} ; ");
  // histograma de alturas
  foreach (var lim in new[]{-0.9f,-0.6f,-0.3f,-0.1f,-0.05f,0f}) sb.Append($"<{lim}:{vb.Count(x=>x.y<lim)} ");
  var gp=GameObject.Find("ReeloCityBairros/Bairro_Parque/Passeio_lago"); var mp=gp.GetComponent<MeshFilter>().sharedMesh; var vp=mp.vertices.Select(x=>gp.transform.TransformPoint(x)).ToArray();
  sb.Append($" | passeio v={mp.vertexCount} y {vp.Min(x=>x.y):F3}..{vp.Max(x=>x.y):F3} comps={string.Join(",",gp.GetComponents<Component>().Select(c=>c.GetType().Name))}");
  return sb.ToString(); } }
