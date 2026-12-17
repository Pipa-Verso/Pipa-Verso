// O12L (16/11): no Play — cães (AnimaisCidade) e moradores: quantos andaram desde a última chamada e quantos estão DENTRO de uma casa
// (CasaNova_, casas da Vila) ou prédio LP_ (ComputePenetration > 10 cm contra os colisores da construção). Acumula entre chamadas.
using UnityEngine; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  const string CH = "o12l_bichos";
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var ant = System.AppDomain.CurrentDomain.GetData(CH) as Dictionary<int, Vector3> ?? new Dictionary<int, Vector3>();
    var tot = System.AppDomain.CurrentDomain.GetData(CH + "_d") as HashSet<string> ?? new HashSet<string>();
    var cons = new List<Collider>();
    foreach (var lg in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)) if (lg.name.StartsWith("LP_")) { var b = lg.GetComponent<BoxCollider>(); if (b) cons.Add(b); }
    foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) if (t.name.StartsWith("CasaNova_") || (t.name.StartsWith("Casa_") && t.parent && t.parent.name == "Vila_Casas"))
      foreach (var c in t.GetComponentsInChildren<Collider>()) if (!c.isTrigger && c.bounds.size.y > 1.5f) cons.Add(c);
    var bichos = Object.FindObjectsByType<CapsuleCollider>(FindObjectsSortMode.None).Where(c => c.name.StartsWith("Cao_") || c.name.StartsWith("Morador")).ToList();
    int caes = 0, caesAndaram = 0, mor = 0, morAndaram = 0, dentro = 0; var novo = new Dictionary<int, Vector3>(); var sb = new StringBuilder();
    foreach (var c in bichos) {
      bool cao = c.name.StartsWith("Cao_"); if (cao) caes++; else mor++;
      var p = c.transform.position; novo[c.GetInstanceID()] = p;
      if (ant.TryGetValue(c.GetInstanceID(), out var q) && (p - q).magnitude > 0.5f) { if (cao) caesAndaram++; else morAndaram++; }
      if (!c.gameObject.activeInHierarchy) continue; var cb = c.bounds;
      foreach (var k in cons) { if (!k.bounds.Intersects(cb)) continue;
        if (k is MeshCollider mc && !mc.convex) { if (!k.bounds.Contains(cb.center)) continue; var up = Physics.RaycastAll(cb.center, Vector3.up, 20f).Any(h => h.collider == k); var dn = Physics.RaycastAll(cb.center + Vector3.up * 20f, Vector3.down, 20f).Count(h => h.collider == k); if (!(up && dn > 0)) continue;
          // embaixo do teto da casa e dentro da caixa: conta só se as 4 laterais também batem na mesma casa (fechado)
          int lados = 0; foreach (var d in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right }) if (Physics.RaycastAll(cb.center, d, 15f).Any(h => h.collider == k)) lados++; if (lados < 4) continue; }
        else if (!Physics.ComputePenetration(c, c.transform.position, c.transform.rotation, k, k.transform.position, k.transform.rotation, out var dir, out var dist) || dist < 0.1f) continue;
        dentro++; tot.Add($"{c.name} em {(k.GetComponentInParent<LODGroup>()?.name ?? k.transform.root.name)}/{k.name} {p:F1}"); break; }
    }
    System.AppDomain.CurrentDomain.SetData(CH, novo); System.AppDomain.CurrentDomain.SetData(CH + "_d", tot);
    return $"cães {caes} (andaram {caesAndaram}), moradores {mor} (andaram {morAndaram}); dentro agora {dentro}; dentro (total) {tot.Count}\n" + string.Join("\n", tot.Take(10));
  }
}
