using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var g=GameObject.Find("@ARG@"); if(!g) return "nao";
  var r=g.GetComponent<Renderer>(); var m=g.GetComponent<MeshFilter>().sharedMesh; var W=g.transform.localToWorldMatrix; string s="mesh="+m.name+" readable="+m.isReadable+" path="+UnityEditor.AssetDatabase.GetAssetPath(m)+" ";
  Vector3[] v; try { v=m.vertices; } catch(System.Exception e){ return s+"erro "+e.Message; } s+="nv="+v.Length+" ";
  for(int k=0;k<m.subMeshCount;k++){ var t=m.GetTriangles(k); if(t.Length==0) continue; var ps=t.Select(i=>W.MultiplyPoint3x4(v[i])).ToList(); var b=new Bounds(ps[0],Vector3.zero); foreach(var p in ps) b.Encapsulate(p);
    s+=$"[{k}:{r.sharedMaterials[k].name} tris={t.Length/3} min={b.min:F3} max={b.max:F3}] "; }
  return s; } }
