using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var sb = new System.Text.StringBuilder();
  var raiz = GameObject.Find("ReeloCityBairros/Bairro_Arena/Muros");
  foreach (Transform c in raiz.transform) {
    var mf=c.GetComponent<MeshFilter>(); if(!mf) { sb.AppendLine($"{c.name} sem MF filhos={c.childCount}"); continue; }
    var m=mf.sharedMesh; var M=c.localToWorldMatrix; var v=m.vertices.Select(p=>M.MultiplyPoint3x4(p)).ToArray(); var t=m.triangles;
    var area=new Dictionary<Vector3Int,float>(); for(int i=0;i<t.Length;i+=3){ var cr=Vector3.Cross(v[t[i+1]]-v[t[i]],v[t[i+2]]-v[t[i]]); var n=cr.normalized; if(Mathf.Abs(n.y)>0.7f) continue; var k=Vector3Int.RoundToInt(new Vector3(Mathf.Abs(n.x),0,Mathf.Abs(n.z))*20); area[k]=(area.TryGetValue(k,out var a)?a:0)+cr.magnitude/2; }
    string esp="?"; if(area.Count>0){ var k=area.OrderByDescending(x=>x.Value).First().Key; var n=((Vector3)k).normalized; var pr=v.Select(p=>Vector3.Dot(p,n)); esp=(pr.Max()-pr.Min()).ToString("F3"); }
    var col=c.GetComponent<Collider>(); var mr=c.GetComponent<Renderer>();
    sb.AppendLine($"{c.name} v={m.vertexCount} tris={t.Length/3} esp={esp} h={mr.bounds.size.y:F2} col={(col?col.GetType().Name+(col is BoxCollider bc? " box="+bc.size.ToString("F2"):""):"-")} mat={mr.sharedMaterial.name} c={mr.bounds.center.ToString("F1")} mesh={AssetDatabase.GetAssetPath(m)}");
  }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T04_muros/arena_muros.txt", sb.ToString());
  return "ok";
}}
