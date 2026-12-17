using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var s = "";
  foreach (var pf in Resources.LoadAll<GameObject>("Trafego/Veiculos")) {
    var bc = pf.GetComponent<BoxCollider>();
    var rs = pf.GetComponentsInChildren<Renderer>(true);
    if (rs.Length == 0) { s += pf.name + " sem renderer\n"; continue; }
    var inv = pf.transform.worldToLocalMatrix; Vector3 mn = Vector3.one*1e9f, mx = -mn;
    foreach (var r in rs) { var b = r.bounds; for (int i=0;i<8;i++){ var p = inv.MultiplyPoint3x4(new Vector3(i%2==0?b.min.x:b.max.x,(i/2)%2==0?b.min.y:b.max.y,i/4==0?b.min.z:b.max.z)); mn=Vector3.Min(mn,p); mx=Vector3.Max(mx,p);} }
    s += pf.name + " malha L=" + (mx.x-mn.x).ToString("0.00") + " C=" + (mx.z-mn.z).ToString("0.00") + " A=" + (mx.y-mn.y).ToString("0.00") + " centro=" + ((mn+mx)/2).ToString("0.00")
       + (bc ? " | caixa L=" + bc.size.x.ToString("0.00") + " C=" + bc.size.z.ToString("0.00") + " A=" + bc.size.y.ToString("0.00") + " centro=" + bc.center.ToString("0.00") + " esc=" + pf.transform.localScale.ToString("0.00") : " | SEM BoxCollider") + "\n";
  }
  var j = GameObject.FindGameObjectsWithTag("Player").FirstOrDefault();
  if (j != null) foreach (var c in j.GetComponentsInChildren<Collider>(true)) s += "JOG " + c.name + " " + c.GetType().Name + " camada=" + LayerMask.LayerToName(c.gameObject.layer) + " trig=" + c.isTrigger + " ext=" + c.bounds.extents.ToString("0.00") + " rb=" + (c.attachedRigidbody != null) + " ativo=" + c.gameObject.activeInHierarchy + "\n";
  return s; } }
