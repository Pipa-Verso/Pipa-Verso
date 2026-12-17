// [20/10/2026] R2 — SÓ LEITURA: ilhas de malha (peças) perto da guia da mecânica e da G131, para achar a peça preta solta.
using UnityEngine; using UnityEditor; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script {
  static string P(Transform t){ var s=t.name; while(t.parent){t=t.parent; s=t.name+"/"+s;} return s; }
  public static string Run(){
    if (EditorApplication.isPlaying) return "ERRO: em Play"; var sb=new StringBuilder();
    foreach(var (zn,x0,x1) in new[]{("MEC",-12.5f,0.5f),("G131",-44.5f,-35f)}){
      var caixa=new Bounds(); caixa.SetMinMax(new Vector3(x0,0.0f,57.0f),new Vector3(x1,0.6f,59.0f)); sb.AppendLine("### "+zn);
      foreach(var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude,FindObjectsSortMode.None)){
        if(!mr.enabled||!mr.bounds.Intersects(caixa)) continue; var mf=mr.GetComponent<MeshFilter>(); if(!mf||!mf.sharedMesh) continue; var m=mf.sharedMesh; if(!m.isReadable){ sb.AppendLine("ilegivel "+P(mr.transform)); continue; }
        var V=m.vertices; var M=mr.transform.localToWorldMatrix; var W=V.Select(v=>M.MultiplyPoint3x4(v)).ToArray();
        // soldar por posição para ilhas
        var key=new Dictionary<Vector3Int,int>(); var id=new int[W.Length]; for(int i=0;i<W.Length;i++){ var k=Vector3Int.RoundToInt(W[i]*1000); if(!key.TryGetValue(k,out var j)){ j=key.Count; key[k]=j;} id[i]=j; }
        var par=Enumerable.Range(0,key.Count).ToArray(); int R(int a){ while(par[a]!=a) a=par[a]=par[par[a]]; return a; }
        var tris=new List<(int s,int a,int b,int c)>();
        for(int s=0;s<m.subMeshCount;s++){ var t=m.GetTriangles(s); for(int i=0;i<t.Length;i+=3){ var a=W[t[i]];var b=W[t[i+1]];var c=W[t[i+2]]; var ce=(a+b+c)/3; if(!caixa.Contains(ce)) continue; tris.Add((s,t[i],t[i+1],t[i+2])); par[R(id[t[i]])]=R(id[t[i+1]]); par[R(id[t[i+1]])]=R(id[t[i+2]]); } }
        if(tris.Count==0) continue;
        var grupos=tris.GroupBy(q=>R(id[q.a]));
        sb.AppendLine($"# {P(mr.transform)} tri_na_caixa={tris.Count} ilhas={grupos.Count()}");
        foreach(var g in grupos.OrderBy(g=>g.Count()).Take(40)){ var pts=g.SelectMany(q=>new[]{W[q.a],W[q.b],W[q.c]}).ToList(); var mn=new Vector3(pts.Min(p=>p.x),pts.Min(p=>p.y),pts.Min(p=>p.z)); var mx=new Vector3(pts.Max(p=>p.x),pts.Max(p=>p.y),pts.Max(p=>p.z));
          int baixo=g.Count(q=>Vector3.Cross(W[q.b]-W[q.a],W[q.c]-W[q.a]).normalized.y < -0.5f); int cima=g.Count(q=>Vector3.Cross(W[q.b]-W[q.a],W[q.c]-W[q.a]).normalized.y > 0.5f);
          var mats=string.Join(",",g.Select(q=>q.s).Distinct().Select(s=>mr.sharedMaterials.Length>s&&mr.sharedMaterials[s]?mr.sharedMaterials[s].name:"?"));
          sb.AppendLine($"   ilha tri={g.Count()} {mn.ToString("F3")}..{mx.ToString("F3")} cima={cima} baixo={baixo} mats={mats}"); }
      }
    }
    return sb.ToString();
  }
}
