// Item 9: tudo que encosta no chão na área do T (renderers de qualquer tamanho, decalques, projetores), com shader e se projeta sombra
using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var b=new Bounds(); b.SetMinMax(new Vector3(268,-0.5f,445),new Vector3(305,0.6f,505)); var sb=new System.Text.StringBuilder();
  foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include,FindObjectsSortMode.None)){ if(!r.bounds.Intersects(b)) continue; var t=r.transform; string p=t.name; while(t.parent){t=t.parent;p=t.name+"/"+p;}
    if(p.Contains("/LOD1")||p.Contains("/LOD2")||p.Contains("_LOD1")||p.Contains("_LOD2")) continue;
    sb.Append($"{p.Replace("ReeloCityBairros/","")} [{r.GetType().Name}] on={r.enabled&&r.gameObject.activeInHierarchy} min=({r.bounds.min.x:F1},{r.bounds.min.y:F2},{r.bounds.min.z:F1}) max=({r.bounds.max.x:F1},{r.bounds.max.y:F2},{r.bounds.max.z:F1}) mats={string.Join(",",r.sharedMaterials.Select(m=>m?m.name+"/"+(m.shader?m.shader.name:"-"):"-"))} sombra={r.shadowCastingMode} | "); }
  foreach(var c in Object.FindObjectsByType<Component>(FindObjectsInactive.Include,FindObjectsSortMode.None)){ var n=c.GetType().Name; if(!(n.Contains("Decal")||n.Contains("Projector"))) continue; var p=c.transform.position; if(p.x<260||p.x>310||p.z<440||p.z>510) continue; sb.Append($"DECAL {c.name} {n} pos={p:F1} | "); }
  return sb.ToString(); } }
