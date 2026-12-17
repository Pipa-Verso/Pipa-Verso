using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  static string Cam(Transform t){ string s=t.name; for(var p=t.parent;p;p=p.parent) s=p.name+"/"+s; return s; }
  public static string Run() {
    var sb = new StringBuilder(); var cn = GameObject.Find("ReeloCityBairros").transform.Find("CasasNovas");
    foreach (Transform g in cn) sb.AppendLine($"{g.name}: {g.childCount}");
    var t7 = cn.Find("Quadras_T07");
    if (t7) { string Reg(Vector3 c) => (c.x > 575 && c.x < 990 && c.z > -140 && c.z < 180) ? "Praca" : (c.x > 575 && c.z > 200) ? "Parque" : (c.x < 185 && c.z > 185) ? "Laje" : (c.x < 185) ? "Vila" : (c.z > 180) ? "Centro" : "Arena";
      foreach (var gr in t7.Cast<Transform>().GroupBy(t => Reg(t.position) + ":" + System.Text.RegularExpressions.Regex.Replace(t.name, @"^CasaNova_T07_\d+_", "").Split('_').Take(2).Aggregate((a,b)=>a+"_"+b))) sb.AppendLine($"  {gr.Key} {gr.Count()}"); }
    // quarteiroes da Praça
    var bp = GameObject.Find("Bairro_Praca"); sb.AppendLine("Bairro_Praca=" + (bp ? Cam(bp.transform) : "null"));
    foreach (var c in Object.FindObjectsByType<Collider>(FindObjectsSortMode.None)) { var cm = Cam(c.transform); if (cm.Contains("Quarteirao_")) sb.AppendLine($"Q {cm} b={c.bounds.min.x:F0},{c.bounds.min.z:F0}..{c.bounds.max.x:F0},{c.bounds.max.z:F0} y={c.bounds.max.y:F2}"); }
    // o que está no centro do parque (raio)
    foreach (var p in new[]{ new Vector3(780,200,30), new Vector3(760,200,0), new Vector3(800,200,60)}) { var hs = Physics.RaycastAll(p, Vector3.down, 400).OrderBy(h=>h.distance); foreach (var h in hs.Take(3)) sb.AppendLine($"centro {p.x},{p.z}: {Cam(h.collider.transform)} y={h.point.y:F2}"); }
    foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) { var b = r.bounds; if (b.center.x > 700 && b.center.x < 870 && b.center.z > -40 && b.center.z < 100 && b.size.x > 40) sb.AppendLine($"R grande {Cam(r.transform)} {b.size} mat={(r.sharedMaterial? r.sharedMaterial.name:"-")} on={r.enabled && r.gameObject.activeInHierarchy}"); }
    return sb.ToString();
  }
}
