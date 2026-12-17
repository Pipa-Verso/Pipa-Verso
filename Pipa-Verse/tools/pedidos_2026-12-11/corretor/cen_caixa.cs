// lista renderers cuja caixa cruza a caixa ARG = "xmin;xmax;ymin;ymax;zmin;zmax"
using UnityEngine; using System.Linq; using System.Globalization;
public static class Script { public static string Run() { var a="@ARG@".Split(';').Select(s=>float.Parse(s,CultureInfo.InvariantCulture)).ToArray();
  var B=new Bounds(); B.SetMinMax(new Vector3(a[0],a[2],a[4]),new Vector3(a[1],a[3],a[5]));
  var l=Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(r=>r.bounds.Intersects(B)).Select(r=>{ var t=r.transform; string p=t.name; for(int i=0;i<2&&t.parent;i++){ t=t.parent; p=t.name+"/"+p; } return $"{p} c={r.bounds.center:F1} s={r.bounds.size:F1} m={string.Join(",",r.sharedMaterials.Select(m=>m?m.name:"-"))} col={(r.GetComponent<Collider>()?r.GetComponent<Collider>().GetType().Name:"-")}"; });
  return string.Join(" || ", l); } }
