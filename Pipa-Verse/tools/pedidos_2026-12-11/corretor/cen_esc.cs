using UnityEngine; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script { public static string Run() { var sb=new StringBuilder(); Physics.SyncTransforms();
  foreach (var nome in "@ARG@".Split('|')) { var g=GameObject.Find(nome); if(!g){ sb.Append(nome+" nao || "); continue; }
    var mf=g.GetComponent<MeshFilter>(); var m=mf.sharedMesh; var W=g.transform.localToWorldMatrix; var v=m.vertices; var r=g.GetComponent<Renderer>();
    sb.Append($"{g.name} mesh={m.name} path={UnityEditor.AssetDatabase.GetAssetPath(m)} readable={m.isReadable} pos={g.transform.position:F2} rot={g.transform.eulerAngles:F1} esc={g.transform.lossyScale:F2} v={v.Length} ");
    for(int s=0;s<m.subMeshCount;s++){ var t=m.GetTriangles(s); var ys=new SortedDictionary<float,int>();
      // faces horizontais para cima: alturas (degraus)
      var hs=new List<string>();
      for(int i=0;i<t.Length;i+=3){ var A=W.MultiplyPoint3x4(v[t[i]]); var B=W.MultiplyPoint3x4(v[t[i+1]]); var C=W.MultiplyPoint3x4(v[t[i+2]]); var n=Vector3.Cross(B-A,C-A).normalized; if(n.y>0.95f){ float y=Mathf.Round(A.y*100)/100f; ys[y]=ys.TryGetValue(y,out int c)?c+1:1; } }
      var pts=t.Select(i=>W.MultiplyPoint3x4(v[i])).ToList(); var b=new Bounds(pts[0],Vector3.zero); foreach(var p in pts) b.Encapsulate(p);
      sb.Append($"[sub{s} {r.sharedMaterials[s].name} tris={t.Length/3} min={b.min:F2} max={b.max:F2} topos={string.Join(",",ys.Select(k=>k.Key.ToString("F2")+"x"+k.Value))}] "); }
    sb.Append(" || "); }
  foreach (var p in new[]{new Vector2(-55.3f,366f),new Vector2(-55.3f,369f),new Vector2(-55.3f,377f),new Vector2(-55.3f,380f),new Vector2(-59f,372f),new Vector2(-51f,372f)}) { var hits=Physics.RaycastAll(new Vector3(p.x,40,p.y),Vector3.down,60).OrderBy(h=>h.distance).Take(3); sb.Append($"({p.x},{p.y}): "+string.Join(" ; ",hits.Select(h=>h.collider.name+"@"+h.point.y.ToString("F2")))+" | "); }
  return sb.ToString(); } }
