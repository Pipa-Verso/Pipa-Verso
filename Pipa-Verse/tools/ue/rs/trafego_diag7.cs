// [09/10/2026] Diagnóstico (só leitura): contra o que a caixa de cada carro (BateParado) encosta — nome, camada, penetração.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var tr = PipaVerse.TrafegoCidade.Instancia; var sb = new StringBuilder(); var buf = new Collider[32];
    var cont = new Dictionary<string, int>(); int parados = 0, n0 = 0;
    foreach (var m in tr.Motoristas) {
      if (m == null) continue; n0++; if (m.v < 0.2f) parados++;
      var bc = m.GetComponent<BoxCollider>(); var rot = m.transform.rotation;
      var meia = Vector3.Scale(bc.size * 0.5f, m.transform.lossyScale);
      int n = Physics.OverlapBoxNonAlloc(m.transform.position + rot * Vector3.Scale(bc.center, m.transform.lossyScale), meia, buf, rot, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
      for (int i = 0; i < n; i++) { var k = buf[i]; if (k == bc || k.transform.IsChildOf(m.transform)) continue;
        var rb = k.attachedRigidbody; if (rb != null && rb.GetComponent<PipaVerse.Motorista>() != null) continue;
        Physics.ComputePenetration(bc, m.transform.position, rot, k, k.transform.position, k.transform.rotation, out _, out var d);
        var key = $"{k.GetType().Name} '{k.name}' L{k.gameObject.layer} raiz {k.transform.root.name}"; cont[key] = cont.TryGetValue(key, out var c) ? c + 1 : 1;
        if (cont[key] == 1) sb.AppendLine($"{m.name} v={m.v:0.0} toca {key} pen {d:0.000} pos {m.pos} filho={k.transform.IsChildOf(m.transform)} pai={k.transform.parent?.name}"); }
    }
    sb.Insert(0, $"{n0} carros, {parados} parados\n");
    foreach (var kv in cont.OrderByDescending(x => x.Value).Take(15)) sb.AppendLine($"{kv.Value}× {kv.Key}");
    return sb.ToString();
  }
}
