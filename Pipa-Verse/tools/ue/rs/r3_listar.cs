// R3 20/10: só leitura — lista peças das casas da Vila (Pedras e afins)
using UnityEngine; using UnityEditor; using System.Text; using System.Linq;
public static class Script {
  static string P(Transform t){ var s=t.name; while(t.parent){t=t.parent; s=t.name+"/"+s;} return s; }
  public static string Run(){
    var sb=new StringBuilder();
    foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
      var p=P(r.transform); if(!p.Contains("Bairro_Vila")) continue;
      var n=r.name; if(!(n.Contains("Pedra")||n.Contains("pedra")||n.Contains("G125")||n.Contains("G126")||n.Contains("Florei")||n.Contains("Mureta")||n.Contains("Soleira")||n.Contains("Degrau"))) continue;
      var mf=r.GetComponent<MeshFilter>();
      sb.AppendLine($"{p} | act={r.gameObject.activeInHierarchy} en={r.enabled} mesh={(mf&&mf.sharedMesh?mf.sharedMesh.name+" v"+mf.sharedMesh.vertexCount+" sm"+mf.sharedMesh.subMeshCount:"-")} b={r.bounds.min.ToString("F2")}..{r.bounds.max.ToString("F2")} mats={string.Join(",",r.sharedMaterials.Select(m=>m?m.name:"null"))} static={GameObjectUtility.GetStaticEditorFlags(r.gameObject)} col={(r.GetComponent<Collider>()?r.GetComponent<Collider>().GetType().Name:"-")} lp={r.transform.localPosition.ToString("F2")} lr={r.transform.localEulerAngles.ToString("F1")} ls={r.transform.localScale.ToString("F2")}");
    }
    return sb.ToString();
  }
}
