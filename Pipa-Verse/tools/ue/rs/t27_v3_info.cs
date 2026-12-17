using UnityEngine; using UnityEditor; using System.Collections.Generic; using System.Linq;
// T27 v3 (21/10): leitura pura. Lâmpadas por região, interiores (salas) e o que há de chão "rua" para medir a cobertura.
public static class Script {
  public static string Run() {
    string s = "";
    var lamps = new List<Vector3>();
    foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
      var n = t.name; if (!n.StartsWith("Poste") && !n.StartsWith("Praca_redonda_poste")) continue;
      if (t.parent != null && t.parent.name.StartsWith("Poste")) continue;
      bool tem = false; foreach (Transform f in t) if (f.name == "LuzLED") { lamps.Add(f.position); tem = true; }
      if (tem) continue;
      Bounds b = default; bool tb = false; foreach (var r in t.GetComponentsInChildren<MeshRenderer>()) { if(!tb){b=r.bounds;tb=true;} else b.Encapsulate(r.bounds);}
      if (!tb || b.size.y < 2.5f || b.size.y > 16f) continue;
      lamps.Add(new Vector3(b.center.x, b.max.y - 0.35f, b.center.z));
    }
    var mn = new Vector3(lamps.Min(p=>p.x), 0, lamps.Min(p=>p.z)); var mx = new Vector3(lamps.Max(p=>p.x), 0, lamps.Max(p=>p.z));
    s += "lampadas=" + lamps.Count + " x[" + mn.x.ToString("0") + ".." + mx.x.ToString("0") + "] z[" + mn.z.ToString("0") + ".." + mx.z.ToString("0") + "]\n";
    // raízes da cena e bairros
    foreach (var r in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()) {
      var rs = r.GetComponentsInChildren<Renderer>(); if (rs.Length < 50) continue;
      Bounds b = rs[0].bounds; foreach (var x in rs) b.Encapsulate(x.bounds);
      int nl = lamps.Count(p => b.Contains(new Vector3(p.x, b.center.y, p.z)));
      s += "raiz " + r.name + " ativo=" + r.activeSelf + " renderers=" + rs.Length + " bounds x[" + b.min.x.ToString("0") + ".." + b.max.x.ToString("0") + "] z[" + b.min.z.ToString("0") + ".." + b.max.z.ToString("0") + "] lampadas dentro=" + nl + "\n";
    }
    // interiores
    foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      if (!t.name.StartsWith("Interior_") && t.name != "no_mapa") continue;
      var rs = t.GetComponentsInChildren<Renderer>(true); if (rs.Length == 0) { s += "interior " + t.name + " (pai " + (t.parent? t.parent.name:"-") + ") sem renderers\n"; continue; }
      Bounds b = rs[0].bounds; foreach (var x in rs) b.Encapsulate(x.bounds);
      int nl = lamps.Count(p => { var q = new Vector3(Mathf.Clamp(p.x, b.min.x, b.max.x), Mathf.Clamp(p.y, b.min.y, b.max.y), Mathf.Clamp(p.z, b.min.z, b.max.z)); return (q - p).magnitude < 19.5f; });
      int luzes = t.GetComponentsInChildren<Light>(true).Length;
      s += "interior " + t.name + " pai=" + (t.parent? t.parent.name:"-") + " ativo=" + t.gameObject.activeInHierarchy + " no_mapa=" + (t.Find("no_mapa") != null) + " centro=" + b.center.ToString("0") + " tam=" + b.size.ToString("0") + " cols=" + t.GetComponentsInChildren<Collider>(true).Length + " luzes=" + luzes + " lampadas<19,5m=" + nl + "\n";
    }
    // luzes da cena com sombra
    foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
      if (l.shadows != LightShadows.None && l.type != LightType.Directional) {
        var p = l.transform; string cam = ""; while (p != null) { cam = "/" + p.name + cam; p = p.parent; }
        s += "luz com sombra: " + cam + " tipo=" + l.type + " ativa=" + l.isActiveAndEnabled + " alcance=" + l.range + "\n";
      }
    // nomes de chão: o que há embaixo de pontos a 4 m das lâmpadas (rua/calçada)
    var nomes = new Dictionary<string,int>();
    for (int i = 0; i < lamps.Count; i += 7) foreach (var d in new[]{ Vector3.right, Vector3.left, Vector3.forward, Vector3.back }) {
      if (Physics.Raycast(lamps[i] + d * 5f + Vector3.up * 2f, Vector3.down, out var h, 40f)) { var k = h.collider.name; var mr = h.collider.GetComponent<MeshRenderer>(); if (mr && mr.sharedMaterial) k += " [" + mr.sharedMaterial.name + "]"; nomes[k] = nomes.TryGetValue(k, out var c) ? c + 1 : 1; }
    }
    foreach (var kv in nomes.OrderByDescending(x => x.Value).Take(25)) s += "chao " + kv.Value + "x " + kv.Key + "\n";
    return s;
  }
}
