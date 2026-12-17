using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var sb=new System.Text.StringBuilder();
  foreach (var n in "@ARG@".Split('|')) { var g=GameObject.Find(n); if(!g){sb.Append(n+": nao achei | ");continue;}
    sb.Append(n+" layer="+LayerMask.LayerToName(g.layer)+" tag="+g.tag+" static="+g.isStatic+" pos="+g.transform.position+" comps="+string.Join(",",g.GetComponents<Component>().Select(c=>c.GetType().Name)));
    var r=g.GetComponent<Renderer>(); if(r) sb.Append(" mats="+string.Join(",",r.sharedMaterials.Select(m=>m?m.name+"("+m.shader.name+")":"-"))+" b="+r.bounds.ToString());
    sb.Append(" | "); }
  return sb.ToString(); } }
