using UnityEngine; using UnityEditor; using System.Text; using System.Linq;
public static class Script {
  static string P(Transform t){ var s=t.name; while(t.parent){t=t.parent; s=t.name+"/"+s;} return s; }
  public static string Run(){
    var sb=new StringBuilder(); var b=new Bounds(); b.SetMinMax(new Vector3(-18,-1,53),new Vector3(4,5,62));
    foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
      if(!r.bounds.Intersects(b)) continue;
      var mf=r.GetComponent<MeshFilter>(); var lg=r.GetComponentInParent<LODGroup>();
      sb.AppendLine($"{P(r.transform)} | act={r.gameObject.activeInHierarchy} en={r.enabled} mesh={(mf&&mf.sharedMesh?mf.sharedMesh.name+" v"+mf.sharedMesh.vertexCount:"-")} b={r.bounds.min.ToString("F2")}..{r.bounds.max.ToString("F2")} mats={string.Join(",",r.sharedMaterials.Select(m=>m?m.name:"null"))} lod={(lg?lg.name:"-")}");
    }
    sb.AppendLine("--- nomes corrimao/guarda/rail:");
    foreach(var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
      var n=t.name.ToLower(); if((n.StartsWith("corrimao")&&!n.Contains("_"))||n.Contains("rampa")||n.Contains("degrau_")||n.Contains("guias_meio")){ var r=t.GetComponent<Renderer>(); var mf=t.GetComponent<MeshFilter>(); sb.AppendLine(P(t)+" act="+t.gameObject.activeInHierarchy+(r?" en="+r.enabled+" b="+r.bounds.min.ToString("F2")+".."+r.bounds.max.ToString("F2"):"")+(mf&&mf.sharedMesh?" mesh="+mf.sharedMesh.name+" v"+mf.sharedMesh.vertexCount:"")); }
    }
    return sb.ToString();
  }
}
