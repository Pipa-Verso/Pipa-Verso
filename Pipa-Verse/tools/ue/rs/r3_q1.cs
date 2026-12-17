using UnityEngine; using System.Text; using System.Linq;
public static class Script { static string P(Transform t){ var s=t.name; while(t.parent){t=t.parent; s=t.name+"/"+s;} return s; }
  public static string Run(){ var sb=new StringBuilder();
    foreach(var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
      if(!(t.name.StartsWith("PF_loja")||t.name=="Lojas_Rodas"||t.name.StartsWith("PF_Shop"))) continue;
      var rs=t.GetComponentsInChildren<Renderer>(); if(rs.Length==0) continue; var b=rs[0].bounds; foreach(var r in rs) b.Encapsulate(r.bounds);
      sb.AppendLine(P(t)+" act="+t.gameObject.activeInHierarchy+" b="+b.min.ToString("F2")+".."+b.max.ToString("F2")); }
    return sb.ToString(); } }
