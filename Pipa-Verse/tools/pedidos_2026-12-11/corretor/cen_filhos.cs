using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var t = Resources.FindObjectsOfTypeAll<Transform>().FirstOrDefault(q => q.name=="@ARG@" && q.gameObject.scene.IsValid());
  if (t==null) return "nao achei"; var sb=new System.Text.StringBuilder();
  foreach (Transform c in t) { var r=c.GetComponent<Renderer>(); var mf=c.GetComponent<MeshFilter>();
    sb.Append(c.name+"("+c.childCount+(c.gameObject.activeSelf?"":" off")+(r?" b="+r.bounds.center.ToString("F0")+"/"+r.bounds.size.ToString("F0")+" m="+string.Join(",",r.sharedMaterials.Select(m=>m?m.name:"-")):"")+(mf&&mf.sharedMesh?" mesh="+mf.sharedMesh.name+" v="+mf.sharedMesh.vertexCount:"")+") | "); }
  return sb.ToString(); } }
