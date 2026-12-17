// t01 (12/11): diagnóstico só-leitura das pistas de skate: hierarquia, malhas, bordas abertas (após soldar posições) por objeto.
using UnityEngine; using UnityEditor; using System.Text; using System.Collections.Generic; using System.Linq;
public static class Script {
  static string Cam(Transform t){ var s=t.name; while(t.parent!=null){t=t.parent;s=t.name+"/"+s;} return s; }
  public static string Run() {
    var sb = new StringBuilder();
    sb.AppendLine("play=" + EditorApplication.isPlaying + " cenas=" + string.Join(",", Enumerable.Range(0, UnityEngine.SceneManagement.SceneManager.sceneCount).Select(i=>UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).name)));
    var raizes = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => (t.name.ToLower().Contains("pista_skate") || t.name.Contains("PISTA_Skate")) && (t.parent==null || !(t.parent.name.ToLower().Contains("pista_skate")||t.parent.name.Contains("PISTA_Skate")))).ToList();
    foreach (var r in raizes) {
      sb.AppendLine("RAIZ " + Cam(r) + " pos=" + r.position.ToString("F2") + " rot=" + r.eulerAngles.ToString("F0") + " esc=" + r.lossyScale.ToString("F3"));
      foreach (var mf in r.GetComponentsInChildren<MeshFilter>(true)) {
        var m = mf.sharedMesh; if (!m) { sb.AppendLine("  " + mf.name + " sem malha"); continue; }
        var mr = mf.GetComponent<MeshRenderer>(); var mc = mf.GetComponent<MeshCollider>();
        sb.AppendLine($"  {Cam(mf.transform).Substring(Cam(r).Length)} malha={m.name} v={m.vertexCount} sub={m.subMeshCount} mats=[{(mr? string.Join(",", mr.sharedMaterials.Select(x=>x?x.name:"null")):"")}] col={(mc&&mc.sharedMesh?mc.sharedMesh.name:"-")} path={AssetDatabase.GetAssetPath(m)}");
        // bordas abertas por submalha (soldando posições a 1 mm)
        var v = m.vertices; var key = new Dictionary<Vector3Int,int>(); var id = new int[v.Length];
        for (int i=0;i<v.Length;i++){ var k=new Vector3Int(Mathf.RoundToInt(v[i].x*1000),Mathf.RoundToInt(v[i].y*1000),Mathf.RoundToInt(v[i].z*1000)); if(!key.TryGetValue(k,out int q)){q=key.Count;key[k]=q;} id[i]=q; }
        var cont = new Dictionary<long,int>(); var tris = m.triangles;
        for (int i=0;i<tris.Length;i+=3) for(int e=0;e<3;e++){ int a=id[tris[i+e]], b=id[tris[i+(e+1)%3]]; if(a==b)continue; long kk = a<b? ((long)a<<32)|(uint)b : ((long)b<<32)|(uint)a; cont[kk]=cont.TryGetValue(kk,out int c)?c+1:1; }
        int abertas = cont.Values.Count(c=>c==1);
        sb.AppendLine($"    tri={tris.Length/3} posUnicas={key.Count} bordasAbertas={abertas}");
      }
    }
    return sb.ToString();
  }
}
