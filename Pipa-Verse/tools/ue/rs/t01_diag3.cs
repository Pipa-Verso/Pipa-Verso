// t01 (12/11): só-leitura — onde ficam as bordas abertas da submalha 0 (concreto liso) do LOD0/1/2 da pista.
using UnityEngine; using UnityEditor; using System.Text; using System.Collections.Generic; using System.Linq;
public static class Script {
  public static string Run() {
    var sb = new StringBuilder();
    var p = "Assets/PipaVerse/Environment/SkateParks/PISTA_SkateReelo/Models/SM_Pista_PISTA_SkateReelo.fbx";
    var go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
    foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true)) {
      var m = mf.sharedMesh; if (!m.name.StartsWith("SM_Concreto")) continue;
      var v = m.vertices; var key = new Dictionary<Vector3Int,int>(); var id = new int[v.Length]; var pos = new List<Vector3>();
      for (int i=0;i<v.Length;i++){ var k=new Vector3Int(Mathf.RoundToInt(v[i].x*1000),Mathf.RoundToInt(v[i].y*1000),Mathf.RoundToInt(v[i].z*1000)); if(!key.TryGetValue(k,out int q)){q=key.Count;key[k]=q;pos.Add(v[i]);} id[i]=q; }
      var tris = m.GetTriangles(0); var cont = new Dictionary<long,int>();
      for (int i=0;i<tris.Length;i+=3) for(int e=0;e<3;e++){ int a=id[tris[i+e]], b=id[tris[i+(e+1)%3]]; if(a==b)continue; long kk = a<b? ((long)a<<32)|(uint)b : ((long)b<<32)|(uint)a; cont[kk]=cont.TryGetValue(kk,out int c)?c+1:1; }
      var ab = cont.Where(kv=>kv.Value==1).Select(kv=>((int)(kv.Key>>32),(int)(kv.Key&0xffffffff))).ToList();
      // agrupa por proximidade (componentes conexas das bordas)
      var adj = new Dictionary<int,List<int>>(); foreach(var (a,b) in ab){ if(!adj.ContainsKey(a))adj[a]=new List<int>(); if(!adj.ContainsKey(b))adj[b]=new List<int>(); adj[a].Add(b); adj[b].Add(a);} 
      var vis = new HashSet<int>(); sb.AppendLine(m.name + " bordas abertas=" + ab.Count);
      foreach (var s in adj.Keys) { if (vis.Contains(s)) continue; var pilha = new Stack<int>(); pilha.Push(s); var comp = new List<int>();
        while (pilha.Count>0){ var x=pilha.Pop(); if(!vis.Add(x))continue; comp.Add(x); foreach(var y in adj[x]) pilha.Push(y);} 
        var b = new Bounds(pos[comp[0]], Vector3.zero); foreach (var c in comp) b.Encapsulate(pos[c]);
        float per = 0; foreach(var c in comp) foreach(var y in adj[c]) per += (pos[c]-pos[y]).magnitude; per/=2;
        sb.AppendLine($"  laço {comp.Count} vértices perímetro={per:F2} m min={b.min.ToString("F2")} max={b.max.ToString("F2")}"); }
    }
    return sb.ToString();
  }
}
