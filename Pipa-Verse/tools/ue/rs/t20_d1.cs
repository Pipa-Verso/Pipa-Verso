using UnityEngine; using System.Text; using System.Linq;
public static class Script { public static string Run() {
  var sb = new StringBuilder(); var b = GameObject.Find("PF_Shop_BarbeariaDaQuebrada").transform;
  string Cam(Transform t){ var s=t.name; var p=t; while(p.parent){p=p.parent; s=p.name+"/"+s;} return s; }
  sb.AppendLine($"{Cam(b)} pos={b.position:F3} rot={b.eulerAngles:F1} esc={b.lossyScale:F3}");
  foreach (var r in b.GetComponentsInChildren<Renderer>(true)) { var mf=r.GetComponent<MeshFilter>(); 
    sb.AppendLine($"  {Cam(r.transform)} ativo={r.gameObject.activeInHierarchy} mats={string.Join(",",r.sharedMaterials.Select(m=>m?m.name:"-"))} b.min={r.bounds.min:F3} b.max={r.bounds.max:F3} mesh={(mf&&mf.sharedMesh?mf.sharedMesh.name:"-")} static={r.gameObject.isStatic}"); }
  foreach (var c in b.GetComponentsInChildren<Collider>(true)) sb.AppendLine($"  COL {Cam(c.transform)} {c.GetType().Name} {c.bounds.min:F3}..{c.bounds.max:F3}");
  var area = new Bounds(); bool ini=false; foreach (var r in b.GetComponentsInChildren<Renderer>(true)) { if(!ini){area=r.bounds;ini=true;} else area.Encapsulate(r.bounds);} 
  sb.AppendLine("AREA "+area.min.ToString("F3")+" "+area.max.ToString("F3"));
  sb.AppendLine("== outros renderers que cruzam a area (y<0.5 de piso)");
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
    if (r.transform.IsChildOf(b)) continue; var bb=r.bounds; if (bb.max.x<area.min.x||bb.min.x>area.max.x||bb.max.z<area.min.z||bb.min.z>area.max.z) continue;
    if (bb.min.y>0.5f) continue;
    sb.AppendLine($"  {Cam(r.transform)} mats={string.Join(",",r.sharedMaterials.Select(m=>m?m.name:"-"))} y {bb.min.y:F3}..{bb.max.y:F3} x {bb.min.x:F1}..{bb.max.x:F1} z {bb.min.z:F1}..{bb.max.z:F1}"); }
  return sb.ToString(); }}
