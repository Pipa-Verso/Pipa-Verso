// ITEM 8 (29/10): leitura pura. Onde estão a Reelo Bikes e os varais; que shader tem o chão embaixo de cada poste.
using UnityEngine; using System.Linq; using System.Collections.Generic;
public static class Script {
  public static string Run() {
    string s = "play=" + Application.isPlaying + "\n";
    var ts = Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
    foreach (var t in ts.Where(t => t.name.Contains("Bikes") || t.name.StartsWith("Varal")).Take(12)) s += t.name + " " + t.position.ToString("0") + " pai=" + (t.parent ? t.parent.name : "-") + "\n";
    var cont = new Dictionary<string, int>(); var contMat = new Dictionary<string, int>(); int n = 0;
    foreach (var t in ts) {
      var nm = t.name; if (!nm.StartsWith("Poste") && !nm.StartsWith("Praca_redonda_poste")) continue;
      if (t.parent != null && t.parent.name.StartsWith("Poste")) continue;
      var rs = t.GetComponentsInChildren<MeshRenderer>(); if (rs.Length == 0) continue;
      var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
      var top = new Vector3(b.center.x, b.max.y - 0.35f, b.center.z);
      // chão a 1,5 m e a 4 m do pé, nos 4 lados
      foreach (var off in new[]{ Vector3.zero, new Vector3(2f,0,0), new Vector3(-2f,0,0), new Vector3(0,0,2f), new Vector3(0,0,-2f), new Vector3(4,0,0), new Vector3(-4,0,0), new Vector3(0,0,4), new Vector3(0,0,-4) }) {
        if (!Physics.Raycast(top + off + Vector3.up * 0.5f, Vector3.down, out var h, 20f, ~0, QueryTriggerInteraction.Ignore)) continue;
        var r = h.collider.GetComponent<Renderer>(); if (r == null) r = h.collider.GetComponentInParent<Renderer>();
        string sh = r && r.sharedMaterial ? r.sharedMaterial.shader.name : "(sem renderer: " + h.collider.name + ")";
        cont[sh] = cont.TryGetValue(sh, out var c) ? c + 1 : 1; n++;
        string mk = sh + " | " + (r && r.sharedMaterial ? r.sharedMaterial.name : "-");
        contMat[mk] = contMat.TryGetValue(mk, out var c2) ? c2 + 1 : 1;
      }
    }
    s += "amostras de chão perto dos postes=" + n + "\n";
    foreach (var kv in cont.OrderByDescending(k => k.Value)) s += "  " + kv.Value + "  " + kv.Key + "\n";
    s += "materiais:\n"; foreach (var kv in contMat.OrderByDescending(k => k.Value).Take(25)) s += "  " + kv.Value + "  " + kv.Key + "\n";
    return s;
  }
}
