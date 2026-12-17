using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var sb = new System.Text.StringBuilder();
  var go = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Rua/Guias_meio_fio");
  var mf = go.GetComponent<MeshFilter>(); var m = mf.sharedMesh; var M = go.transform.localToWorldMatrix;
  sb.AppendLine($"pos={go.transform.position} rot={go.transform.eulerAngles} esc={go.transform.lossyScale} verts={m.vertexCount} tris={m.triangles.Length/3} path={AssetDatabase.GetAssetPath(m)} static={GameObjectUtility.GetStaticEditorFlags(go)} mat={go.GetComponent<Renderer>().sharedMaterial.name}");
  var v = m.vertices.Select(p=>M.MultiplyPoint3x4(p)).ToArray(); var t = m.triangles;
  // união por posição de vértice (soldar 1 mm)
  int n=v.Length; var pai=Enumerable.Range(0,n).ToArray(); System.Func<int,int> F=null; F=x=>pai[x]==x?x:(pai[x]=F(pai[x]));
  var chave=new Dictionary<Vector3Int,int>(); for(int i=0;i<n;i++){ var k=Vector3Int.RoundToInt(v[i]*1000); if(chave.TryGetValue(k,out var j)) pai[F(i)]=F(j); else chave[k]=i; }
  for(int i=0;i<t.Length;i+=3){ pai[F(t[i+1])]=F(t[i]); pai[F(t[i+2])]=F(t[i]); }
  var grupos=new Dictionary<int,List<int>>(); for(int i=0;i<t.Length;i+=3){ int g=F(t[i]); if(!grupos.ContainsKey(g)) grupos[g]=new List<int>(); grupos[g].Add(i); }
  foreach(var kv in grupos){ var b=new Bounds(v[t[kv.Value[0]]],Vector3.zero); var nor=new Dictionary<string,int>();
    foreach(var i in kv.Value){ b.Encapsulate(v[t[i]]);b.Encapsulate(v[t[i+1]]);b.Encapsulate(v[t[i+2]]); var no=Vector3.Cross(v[t[i+1]]-v[t[i]],v[t[i+2]]-v[t[i]]).normalized; var k=$"({no.x:F1},{no.y:F1},{no.z:F1})"; nor[k]=nor.TryGetValue(k,out var q)?q+1:1; }
    sb.AppendLine($"tris={kv.Value.Count} min={b.min.ToString("F2")} max={b.max.ToString("F2")} sz={b.size.ToString("F2")} normais={string.Join(" ",nor.Select(x=>x.Key+":"+x.Value))}"); }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T04_muros/guias.txt", sb.ToString());
  return "ok";
}}
