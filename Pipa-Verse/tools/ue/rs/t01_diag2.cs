// t01 (12/11): só-leitura — malhas do FBX da pista: bordas abertas e normais da lateral do quarter.
using UnityEngine; using UnityEditor; using System.Text; using System.Collections.Generic; using System.Linq;
public static class Script {
  public static string Run() {
    var sb = new StringBuilder();
    var p = "Assets/PipaVerse/Environment/SkateParks/PISTA_SkateReelo/Models/SM_Pista_PISTA_SkateReelo.fbx";
    var imp = AssetImporter.GetAtPath(p) as ModelImporter;
    sb.AppendLine($"import: scale={imp.globalScale} weld={imp.weldVertices} keepQuads={imp.keepQuads} normals={imp.importNormals} angle={imp.normalSmoothingAngle} readable={imp.isReadable} optMesh={imp.optimizeMeshVertices}");
    var go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
    foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true)) {
      var m = mf.sharedMesh; var mr = mf.GetComponent<MeshRenderer>();
      var t = mf.transform; string cam = t.name; while (t.parent != null && t.parent != go.transform) { t = t.parent; cam = t.name + "/" + cam; }
      var v = m.vertices; var key = new Dictionary<Vector3Int,int>(); var id = new int[v.Length];
      for (int i=0;i<v.Length;i++){ var k=new Vector3Int(Mathf.RoundToInt(v[i].x*1000),Mathf.RoundToInt(v[i].y*1000),Mathf.RoundToInt(v[i].z*1000)); if(!key.TryGetValue(k,out int q)){q=key.Count;key[k]=q;} id[i]=q; }
      sb.AppendLine($"{cam} malha={m.name} v={m.vertexCount} tri={m.triangles.Length/3} sub={m.subMeshCount} mats=[{string.Join(",", mr.sharedMaterials.Select(x=>x?x.name:"null"))}] pos={mf.transform.position.ToString("F2")} rot={mf.transform.eulerAngles.ToString("F0")} bounds={m.bounds.size.ToString("F2")}");
      for (int s=0;s<m.subMeshCount;s++){
        var tris = m.GetTriangles(s); var cont = new Dictionary<long,int>();
        for (int i=0;i<tris.Length;i+=3) for(int e=0;e<3;e++){ int a=id[tris[i+e]], b=id[tris[i+(e+1)%3]]; if(a==b)continue; long kk = a<b? ((long)a<<32)|(uint)b : ((long)b<<32)|(uint)a; cont[kk]=cont.TryGetValue(kk,out int c)?c+1:1; }
        int ab = cont.Values.Count(c=>c==1), ov = cont.Values.Count(c=>c>2);
        sb.AppendLine($"   sub{s} tri={tris.Length/3} bordasAbertas={ab} arestas>2={ov}");
      }
    }
    return sb.ToString();
  }
}
