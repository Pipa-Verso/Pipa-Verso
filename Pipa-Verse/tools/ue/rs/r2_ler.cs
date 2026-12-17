// [20/10/2026] R2 — SÓ LEITURA: objetos e perfil (raios) da frente da mecânica (G129) e da G131. Não altera nada.
using UnityEngine; using UnityEditor; using System.Text; using System.Linq;
public static class Script {
  static string P(Transform t){ var s=t.name; while(t.parent){t=t.parent; s=t.name+"/"+s;} return s; }
  public static string Run(){
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    Physics.SyncTransforms(); var sb=new StringBuilder();
    foreach (var (nome,x0,x1) in new[]{("MEC",-18f,4f),("G131",-47f,-31f)}){
      var b=new Bounds(); b.SetMinMax(new Vector3(x0,-1,54.5f),new Vector3(x1,1.2f,60.5f));
      sb.AppendLine("### "+nome);
      foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
        if(!r.bounds.Intersects(b)) continue; if (r.bounds.size.x>60||r.bounds.size.z>60) { sb.AppendLine("GRANDE "+P(r.transform)+" act="+r.gameObject.activeInHierarchy); continue; }
        var mf=r.GetComponent<MeshFilter>(); var col=r.GetComponent<Collider>();
        sb.AppendLine($"{P(r.transform)}|act={r.gameObject.activeInHierarchy} en={r.enabled}|mesh={(mf&&mf.sharedMesh?mf.sharedMesh.name+" v"+mf.sharedMesh.vertexCount:"-")}|b={r.bounds.min.ToString("F2")}..{r.bounds.max.ToString("F2")}|mats={string.Join(",",r.sharedMaterials.Select(m=>m?m.name:"null"))}|col={(col?col.GetType().Name:"-")}");
      }
      for (float x=x0; x<=x1+0.01f; x+=1f){
        sb.Append($"PERFIL x={x:F1}:");
        string ult=""; float uy=-9;
        for (float z=54.6f; z<=60.4f; z+=0.02f){
          var h=Physics.RaycastAll(new Vector3(x,3,z),Vector3.down,5).OrderByDescending(q=>q.point.y).FirstOrDefault();
          string n=h.collider?h.collider.name:"nada"; float y=h.collider?h.point.y:-9;
          if(n!=ult||Mathf.Abs(y-uy)>0.015f){ sb.Append($" {z:F2}:{n}@{y:F3}"); ult=n; uy=y; }
        }
        sb.AppendLine();
      }
    }
    foreach(var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
      if(t.name.StartsWith("Casa_G131_Porta")||t.name.StartsWith("Casa_G131_Garagem")||t.name.Contains("Portao_")&&P(t).Contains("Mecanica")){ var r=t.GetComponentInChildren<Renderer>(); sb.AppendLine("PORTA "+P(t)+" pos="+t.position.ToString("F2")+(r?" b="+r.bounds.min.ToString("F2")+".."+r.bounds.max.ToString("F2"):"")); }
    }
    return sb.ToString();
  }
}
