using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var g=GameObject.Find("@ARG@"); if(!g) return "nao";
  var m=g.GetComponent<MeshFilter>().sharedMesh; var W=g.transform.localToWorldMatrix; var v=m.vertices; var n=m.normals; var t=m.triangles;
  return "v: "+string.Join(" ",v.Select((p,i)=>W.MultiplyPoint3x4(p).ToString("F3")+n[i].ToString("F0")))+" | t: "+string.Join(",",t)+" | pai="+g.transform.parent.name+" irmaos="+string.Join(",",g.transform.parent.Cast<Transform>().Select(c=>c.name+":"+string.Join("/",c.GetComponent<Renderer>()?c.GetComponent<Renderer>().sharedMaterials.Select(x=>x?x.name:"-"):new string[0]))); } }
