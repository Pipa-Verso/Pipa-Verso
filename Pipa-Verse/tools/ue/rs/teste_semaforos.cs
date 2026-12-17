// Prova dos semáforos em Play (07/10/2026): cada poste assentado (base na superfície, ±3 cm), em calçada/canteiro/ilha (não no
// asfalto), longe da pista (centro da faixa a > 2 m), altura do grupo focal, postes duplicados (< 3 m) e por cruzamento.
using UnityEngine; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "não está em Play";
  var raiz = GameObject.Find("Semaforos") ?? Object.FindObjectsByType<PipaVerse.Semaforos>(FindObjectsSortMode.None).FirstOrDefault()?.gameObject; if (!raiz) return "sem Semaforos";
  var ps = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name.StartsWith("Semaforo_") && t.parent && t.parent.GetComponent<PipaVerse.Semaforos>()).ToList(); int ruim = 0; var ex = new List<string>(); var supCont = new Dictionary<string, int>();
  var rede = PipaVerse.TrafegoCidade.Instancia; float alturaMin = 99, alturaMax = 0;
  foreach (var p in ps) {
    var b = p.position; var hs = Physics.RaycastAll(b + Vector3.up * 1.0f, Vector3.down, 3f, ~0, QueryTriggerInteraction.Ignore).Where(h => !h.collider.transform.IsChildOf(p) && h.collider.attachedRigidbody == null).OrderBy(h => h.distance).ToList();
    var sup = hs.Count > 0 ? hs[0].collider.name : "nada"; supCont[sup] = supCont.TryGetValue(sup, out var q) ? q + 1 : 1;
    float dy = hs.Count > 0 ? b.y - hs[0].point.y : 99;
    float dPista = float.MaxValue; foreach (var f in rede.faixas) for (int i = 1; i < f.p.Length; i++) { var a = f.p[i - 1]; var c = f.p[i]; var ab = c - a; ab.y = 0; var ap = b - a; ap.y = 0; float t = Mathf.Clamp01(Vector3.Dot(ap, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude)); var d = ap - ab * t; dPista = Mathf.Min(dPista, d.magnitude); }
    var rs = p.GetComponentsInChildren<Renderer>(); float topo = rs.Length > 0 ? rs.Max(r => r.bounds.max.y) - b.y : 0; alturaMin = Mathf.Min(alturaMin, topo); alturaMax = Mathf.Max(alturaMax, topo);
    bool ok = Mathf.Abs(dy) < 0.03f && !sup.StartsWith("Asfalto") && sup != "nada" && dPista > 2.0f;
    if (!ok) { ruim++; if (ex.Count < 12) ex.Add($"{p.name}@{b.x:F1},{b.z:F1} sobre {sup} dy{dy:F2} pista {dPista:F1}m"); }
  }
  int dup = 0; for (int i = 0; i < ps.Count; i++) for (int j = i + 1; j < ps.Count; j++) { var d = ps[i].position - ps[j].position; d.y = 0; if (d.magnitude < 3f) dup++; }
  return $"postes {ps.Count}; ruins {ruim}; duplicados (<3 m) {dup}; altura total {alturaMin:F1}–{alturaMax:F1} m; superfícies: {string.Join(", ", supCont.Select(kv => kv.Key + "=" + kv.Value))} | " + string.Join(" | ", ex);
} }
