// [09/10/2026] Diagnóstico (só leitura): ModelosCenario visível? Malhas com nome de veículo fora do trânsito (pelo nome da MALHA).
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  static readonly string[] Nomes = { "carro", "fusca", "kia", "chevette", "onibus", "voyage", "suv", "caminhao", "kombi", "gol", "uno", "car_", "vehicle", "veiculo" };
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var sb = new StringBuilder(); var tr = PipaVerse.TrafegoCidade.Instancia;
    var mc = GameObject.Find("ModelosCenario");
    if (mc != null) { sb.AppendLine($"ModelosCenario ativo={mc.activeInHierarchy}"); foreach (Transform c in mc.transform) if (c.name.StartsWith("carro_")) { var r = c.GetComponentInChildren<Renderer>(); sb.AppendLine($"  {c.name} ativo={c.gameObject.activeInHierarchy} rend={(r != null && r.enabled)} pos={c.position}"); } }
    var cont = new Dictionary<string, int>(); var ex = new Dictionary<string, string>();
    foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)) {
      if (mf.sharedMesh == null || (tr != null && mf.transform.IsChildOf(tr.transform))) continue;
      var r = mf.GetComponent<Renderer>(); if (r == null || !r.enabled || !mf.gameObject.activeInHierarchy) continue;
      var n = (mf.sharedMesh.name + "|" + mf.name).ToLowerInvariant();
      var k = Nomes.FirstOrDefault(x => n.Contains(x)); if (k == null) continue;
      var raiz = mf.transform.root.name + "/" + (mf.transform.parent != null ? mf.transform.parent.name : "");
      var key = k + " @ " + raiz; cont[key] = cont.TryGetValue(key, out var c2) ? c2 + 1 : 1;
      if (!ex.ContainsKey(key)) ex[key] = mf.name + " malha=" + mf.sharedMesh.name + " pos=" + r.bounds.center + " cols=" + mf.GetComponentsInParent<Collider>().Length;
    }
    foreach (var kv in cont.OrderByDescending(x => x.Value).Take(25)) sb.AppendLine($"{kv.Value}× {kv.Key}  ex: {ex[kv.Key]}");
    return sb.ToString();
  }
}
