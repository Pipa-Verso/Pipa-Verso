using UnityEngine; using UnityEditor; using System.Text; using System.Linq;
public static class Script {
  public static string Run(){
    var sb=new StringBuilder(); Physics.SyncTransforms();
    foreach(float x in new[]{-14f,-11.5f,-8.5f,-6f,-3.5f,-0.5f,2f}){
      sb.Append($"x={x}: ");
      for(float z=55.4f; z<=60.01f; z+=0.2f){
        var hs=Physics.RaycastAll(new Vector3(x,5,z),Vector3.down,10).OrderBy(h=>h.distance).ToArray();
        if(hs.Length==0){sb.Append($"[{z:F1} -] ");continue;}
        sb.Append($"[{z:F1} {hs[0].point.y:F3} {hs[0].collider.name}] ");
      }
      sb.AppendLine();
    }
    // renders (sem colisor): Calcadas/Asfalto vertices perto
    foreach(var nome in new[]{"ReeloCityBairros/MalhaViaria/Calcadas","ReeloCityBairros/MalhaViaria/Asfalto","ReeloCityBairros/MalhaViaria/Preenchimento_frestas","ReeloCityBairros/MalhaViaria/Quadras_novas_lotes"}){
      var go=GameObject.Find(nome); var mf=go.GetComponent<MeshFilter>(); var M=go.transform.localToWorldMatrix; var v=mf.sharedMesh.vertices;
      var ps=v.Select(p=>M.MultiplyPoint3x4(p)).Where(p=>p.x>-14&&p.x<1&&p.z>55&&p.z<61).ToArray();
      sb.AppendLine(nome+": "+ps.Length+" verts; ys="+string.Join(",",ps.Select(p=>p.y.ToString("F2")).Distinct().OrderBy(s=>s))+" zs="+string.Join(",",ps.Select(p=>p.z.ToString("F2")).Distinct().OrderBy(s=>s).Take(40)));
    }
    return sb.ToString();
  }
}
