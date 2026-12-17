// T15 20/10: a balaustrada nova (Guarda_corpos_T15_bordas) entra em algum outro objeto? (leitura) — amostra pontos da malha
using UnityEngine; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script { public static string Run() {
  var t = GameObject.Find("ReeloCityBairros/Bairro_LajeNova/Guarda_corpos_T15_bordas").transform; var m = t.GetComponent<MeshFilter>().sharedMesh;
  var V = m.vertices; var proprios = new HashSet<Collider>(t.GetComponents<Collider>());
  var cont = new Dictionary<string, int>(); var ex = new Dictionary<string, Vector3>();
  for (int i = 0; i < V.Length; i += 4) { var w = t.TransformPoint(V[i]);
    foreach (var c in Physics.OverlapSphere(w + Vector3.up * 0.02f, 0.03f, ~0, QueryTriggerInteraction.Ignore)) { if (proprios.Contains(c)) continue; var n = c.name;
      if (n.Contains("Asfalto") || n.Contains("Calcada") || n.StartsWith("Patamar") || n.StartsWith("Chao")) continue;
      // dentro de verdade? ponto fechado no colisor
      var cp = c.ClosestPoint(w + Vector3.up * 0.02f); if ((cp - (w + Vector3.up * 0.02f)).sqrMagnitude > 1e-6f && !(c is MeshCollider)) continue;
      var k = n + "@" + (c.transform.parent ? c.transform.parent.name : ""); cont[k] = cont.TryGetValue(k, out var q) ? q + 1 : 1; ex[k] = w; } }
  var sb = new StringBuilder("toques/entradas: ");
  foreach (var kv in cont.OrderByDescending(k => k.Value)) sb.Append($"{kv.Key} x{kv.Value} ex {ex[kv.Key]:F1} | ");
  return sb.ToString(); } }
