using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var sb = new System.Text.StringBuilder();
  var caixas = new Bounds[]{ new Bounds(new Vector3(37,3.8f,-8.3f), new Vector3(10,1.4f,1.6f)), new Bounds(new Vector3(37,3.8f,24.2f), new Vector3(10,1.4f,1.6f)), new Bounds(new Vector3(21.8f,3.8f,8), new Vector3(1.6f,1.4f,10)), new Bounds(new Vector3(52.2f,3.8f,8), new Vector3(1.6f,1.4f,10)) };
  foreach (var cx in caixas) {
    sb.AppendLine($"== caixa {cx.center} {cx.size}");
    foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
      var r = mf.GetComponent<Renderer>(); if (!r || !r.enabled || !r.bounds.Intersects(cx) || !mf.sharedMesh) continue;
      var m = mf.sharedMesh; if (!m.isReadable) { sb.AppendLine($"  (nao legivel) {P(mf.transform)}"); continue; }
      var v = m.vertices; var t = m.triangles; var M = mf.transform.localToWorldMatrix; int n=0; Bounds bb=new Bounds(); var normais=new Dictionary<string,int>();
      for (int i=0;i<t.Length;i+=3){ var a=M.MultiplyPoint3x4(v[t[i]]); var b=M.MultiplyPoint3x4(v[t[i+1]]); var c=M.MultiplyPoint3x4(v[t[i+2]]); var ce=(a+b+c)/3; if(!cx.Contains(ce)) continue;
        if(n==0) bb=new Bounds(ce,Vector3.zero); bb.Encapsulate(a); bb.Encapsulate(b); bb.Encapsulate(c); n++;
        var no=Vector3.Cross(b-a,c-a).normalized; var k=$"({Mathf.Round(no.x)},{Mathf.Round(no.y)},{Mathf.Round(no.z)})"; normais[k]=normais.TryGetValue(k,out var q)?q+1:1; }
      if (n>0) { var col=mf.GetComponent<Collider>(); sb.AppendLine($"  {P(mf.transform)} tris={n} {bb.min}..{bb.max} normais={string.Join(" ",normais.Select(kv=>kv.Key+":"+kv.Value))} col={(col?col.GetType().Name+(col.enabled?"":"(off)")+(col is MeshCollider mc && mc.sharedMesh? " cm="+mc.sharedMesh.name:""):"-")} mesh={m.name} subm={m.subMeshCount}"); }
    }
  }
  // raios
  foreach (var (o,d) in new (Vector3,Vector3)[]{ (new Vector3(37,3.6f,-5),Vector3.back),(new Vector3(30,3.6f,-5),Vector3.back),(new Vector3(37,3.6f,21),Vector3.forward),(new Vector3(26,3.6f,8),Vector3.left),(new Vector3(48,3.6f,8),Vector3.right),(new Vector3(37,3.6f,-9.5f),Vector3.forward) }) {
    var hs = Physics.RaycastAll(o,d,10f,~0,QueryTriggerInteraction.Ignore).OrderBy(h=>h.distance);
    sb.AppendLine($"raio {o}->{d}: " + string.Join(" | ", hs.Select(h=>$"{P(h.collider.transform)} d={h.distance:F2} p={h.point}")));
  }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T04_muros/tri.txt", sb.ToString());
  return "ok";
}
static string P(Transform t){ var s=t.name; while(t.parent){t=t.parent; s=t.name+"/"+s;} return s; }
}
