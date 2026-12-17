using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() { var sb=new StringBuilder();
  foreach (var g in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(m=>m.name.Contains("@ARG@"))) {
    var m=g.sharedMesh; var v=m.vertices; var t=m.triangles; var n=m.normals; sb.Append($"{g.transform.parent.name}/{g.name} mesh={m.name} v={v.Length} tris={t.Length/3} sub={m.subMeshCount} ");
    var keys=new System.Collections.Generic.Dictionary<string,int>(); int dup=0, opostos=0;
    for(int i=0;i<t.Length;i+=3){ var ps=new[]{v[t[i]],v[t[i+1]],v[t[i+2]]}.Select(p=>$"{p.x:F2},{p.y:F2},{p.z:F2}").OrderBy(s=>s).ToArray(); var k=string.Join("|",ps); if(keys.ContainsKey(k)){ dup++; var j=keys[k]; var n1=Vector3.Cross(v[t[i+1]]-v[t[i]],v[t[i+2]]-v[t[i]]); var n2=Vector3.Cross(v[t[j+1]]-v[t[j]],v[t[j+2]]-v[t[j]]); if(Vector3.Dot(n1,n2)<0) opostos++; } else keys[k]=i; }
    var nm = n.Length>0? string.Join(";", n.Select(x=>x.ToString("F1")).Distinct().Take(4)):"";
    sb.Append($"tris duplicados={dup} (opostos={opostos}) normais={nm} || "); }
  return sb.ToString(); } }
