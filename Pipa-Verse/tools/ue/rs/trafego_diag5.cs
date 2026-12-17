// [09/10/2026] Diagnóstico (só leitura): varre TODAS as faixas/conversões com a caixa do carro (0,35–1,55 m acima da faixa, meia
// largura 1,2 m, a cada 2 m) e lista o que ocupa — falsos obstáculos que fariam o carro parar/desviar sem motivo.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var tr = PipaVerse.TrafegoCidade.Instancia; var buf = new Collider[16];
    var cont = new Dictionary<string, int>(); var ex = new Dictionary<string, string>(); int amostras = 0, ocupadas = 0;
    foreach (var f in tr.faixas.Concat(tr.conexoes)) {
      for (float d = 0; d <= f.L; d += 2f) {
        var a = f.Ponto(Mathf.Max(0, d - 1)); var b = f.Ponto(Mathf.Min(f.L, d + 1)); var dir = b - a; dir.y = 0; if (dir.sqrMagnitude < 1e-6f) continue;
        var c = f.Ponto(d); amostras++;
        int n = Physics.OverlapBoxNonAlloc(c + Vector3.up * 0.95f, new Vector3(1.2f, 0.6f, 1.1f), buf, Quaternion.LookRotation(dir.normalized), PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
        bool oc = false;
        for (int i = 0; i < n; i++) { var k = buf[i]; var rb = k.attachedRigidbody; if (rb != null && rb.GetComponent<PipaVerse.Motorista>() != null) continue;
          oc = true; string nome = k.name; var key = nome + " (" + k.transform.root.name + ")"; cont[key] = cont.TryGetValue(key, out var q) ? q + 1 : 1; if (!ex.ContainsKey(key)) ex[key] = $"faixa {f.id} d={d:F0} p={c}"; }
        if (oc) ocupadas++;
      }
    }
    var sb = new StringBuilder($"amostras {amostras}, ocupadas {ocupadas}\n");
    foreach (var kv in cont.OrderByDescending(x => x.Value).Take(40)) sb.AppendLine($"{kv.Value}× {kv.Key}  ex {ex[kv.Key]}");
    return sb.ToString();
  }
}
