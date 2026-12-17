using UnityEngine; using UnityEditor; using System.Collections.Generic; using System.Linq;
// T27 v2 (21/10): só LEITURA. Luzes da cena com sombra (custo se a sombra de luz adicional for ligada) e lojas perto de postes.
public static class Script {
  public static string Run() {
    string s = "";
    var luzes = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
    var comSombra = luzes.Where(l => l.type != LightType.Directional && l.shadows != LightShadows.None).ToList();
    s += "luzes na cena=" + luzes.Length + " (point/spot com sombra ligada=" + comSombra.Count + ", ativas=" + comSombra.Count(l => l.isActiveAndEnabled) + ")\n";
    foreach (var l in comSombra.Take(15)) s += "  sombra: " + l.name + " " + l.type + " ativo=" + l.isActiveAndEnabled + " pos=" + l.transform.position.ToString("F0") + "\n";
    var lamps = new List<Vector3>();
    foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
      var n = t.name; if (!n.StartsWith("Poste") && !n.StartsWith("Praca_redonda_poste")) continue;
      if (t.parent != null && t.parent.name.StartsWith("Poste")) continue;
      bool tem = false; foreach (Transform f in t) if (f.name == "LuzLED") { lamps.Add(f.position); tem = true; }
      if (tem) continue;
      Bounds b = default; bool tb = false; foreach (var r in t.GetComponentsInChildren<MeshRenderer>()) { if(!tb){b=r.bounds;tb=true;} else b.Encapsulate(r.bounds);}
      if (!tb || b.size.y < 2.5f || b.size.y > 16f) continue;
      lamps.Add(new Vector3(b.center.x, b.max.y-0.35f, b.center.z));
    }
    s += "lampadas=" + lamps.Count + "\n";
    // lojas (raizes PF_Shop_ / Loja) com poste a menos de 18 m
    int nl = 0;
    foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
      if (!(t.name.StartsWith("PF_Shop_") || t.name.StartsWith("Loja_"))) continue;
      if (t.parent != null && (t.parent.name.StartsWith("PF_Shop_") || t.parent.name.StartsWith("Loja_"))) continue;
      var rs = t.GetComponentsInChildren<MeshRenderer>(); if (rs.Length == 0) continue;
      var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
      float dm = 999; Vector3 lm = default; foreach (var p in lamps) { var d = new Vector2(p.x - b.center.x, p.z - b.center.z).magnitude; if (d < dm) { dm = d; lm = p; } }
      if (dm > 18f) continue;
      s += "loja " + t.name + " centro=" + b.center.ToString("F1") + " tam=" + b.size.ToString("F1") + " poste mais perto=" + dm.ToString("0.0") + " m em " + lm.ToString("F1") + " rot=" + t.eulerAngles.y.ToString("0") + "\n";
      if (++nl >= 12) break;
    }
    return s;
  }
}
