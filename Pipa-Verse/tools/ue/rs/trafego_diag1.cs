// [09/10/2026] Diagnóstico (só leitura) do trânsito: estacionados que invadem as faixas, colisores dos carros, NPCs e jogador.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var sb = new StringBuilder(); var tr = PipaVerse.TrafegoCidade.Instancia; if (tr == null) return "sem trafego";
    var lanes = tr.faixas.Concat(tr.conexoes).ToList();
    // estacionados
    var pov = GameObject.Find("PovoamentoCidade"); int nEst = 0, invade = 0; var exemplos = new List<string>();
    if (pov != null) foreach (Transform c in pov.GetComponentsInChildren<Transform>(true)) {
      if (!c.name.StartsWith("carro_")) continue; nEst++;
      var rs = c.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) continue; var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
      // menor distância do contorno (4 cantos + centro) à linha da faixa
      float best = 99f;
      var pts = new[] { b.center, new Vector3(b.min.x,0,b.min.z), new Vector3(b.min.x,0,b.max.z), new Vector3(b.max.x,0,b.min.z), new Vector3(b.max.x,0,b.max.z) };
      foreach (var f in lanes) for (int i = 1; i < f.p.Length; i++) { var a = new Vector2(f.p[i-1].x, f.p[i-1].z); var bb = new Vector2(f.p[i].x, f.p[i].z); var ab = bb - a;
        foreach (var p3 in pts) { var q = new Vector2(p3.x, p3.z); float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude)); best = Mathf.Min(best, (a + ab * t - q).magnitude); } }
      var cols = c.GetComponentsInChildren<Collider>();
      if (best < 1.1f) { invade++; if (exemplos.Count < 8) exemplos.Add($"{c.name} d={best:F2} cols={cols.Length}({string.Join(",", cols.Select(k => k.GetType().Name + (k.isTrigger ? "T" : "") + ":L" + k.gameObject.layer).Take(3))}) pos={c.position}"); }
    }
    sb.AppendLine($"estacionados {nEst}, com o contorno a <1,1 m do eixo de uma faixa: {invade}"); foreach (var e in exemplos) sb.AppendLine("  " + e);
    // carro em movimento
    var m = tr.Motoristas.FirstOrDefault(x => x != null);
    if (m != null) { foreach (var k in m.GetComponentsInChildren<Collider>()) sb.AppendLine($"carro {m.name}: {k.GetType().Name} trig={k.isTrigger} L{k.gameObject.layer} {(k is BoxCollider bc ? bc.center + " " + bc.size : "")}");
      var rb = m.GetComponent<Rigidbody>(); sb.AppendLine($"  rb kin={rb?.isKinematic} interp={rb?.interpolation}"); }
    // jogador
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var cc = j?.GetComponent<CharacterController>();
    if (cc != null) sb.AppendLine($"jogador CC r={cc.radius} h={cc.height} step={cc.stepOffset} L{j.gameObject.layer} pos={j.transform.position}");
    // NPC
    var mor = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None);
    sb.AppendLine($"moradores {mor.Length}");
    foreach (var mo in mor.Take(3)) { sb.AppendLine($"  {mo.name} L{mo.gameObject.layer} cols: " + string.Join(", ", mo.GetComponentsInChildren<Collider>().Take(4).Select(k => k.GetType().Name + (k.isTrigger ? "T" : "") + " L" + k.gameObject.layer)) + $" agent={(mo.GetComponent<UnityEngine.AI.NavMeshAgent>() != null)} cc={(mo.GetComponent<CharacterController>() != null)} rb={(mo.GetComponent<Rigidbody>() != null)}"); }
    return sb.ToString();
  }
}
