// 17/10/2026 (lojas_rodas): só lê — de fora, raios pelo vidro de cada loja; diz o que cada raio acerta (colisor/renderer).
using UnityEngine; using System.Text; using System.Linq;
public static class Script {
  public static string Run() {
    var sb = new StringBuilder();
    Physics.SyncTransforms();
    var raiz = GameObject.Find("Lojas_Rodas");
    // renderers como colisores temporários? usamos Physics + uma checagem por malha (Bounds) dos renderers do prédio
    foreach (Transform pf in raiz.transform) {
      if (!pf.name.StartsWith("PF_loja")) continue;
      int nossos = 0, outros = 0; var quem = new System.Collections.Generic.Dictionary<string,int>();
      foreach (float x in new[] { -3f, -2f, 2f, 3f }) foreach (float y in new[] { 0.6f, 1.2f, 1.9f }) {
        var o = pf.TransformPoint(new Vector3(x * 0.6f, y + 0.3f, 2.5f)); var alvo = pf.TransformPoint(new Vector3(x, y, -3.7f));
        var dir = (alvo - o).normalized; float dist = Vector3.Distance(o, alvo);
        // acerta renderers por raio contra a caixa e depois contra a malha (sem colisor): usa MeshCollider temporário? aqui: Physics com colisores de malha
        var hits = Physics.RaycastAll(o, dir, dist + 0.2f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance).ToArray();
        var h0 = hits.FirstOrDefault(h => !h.collider.name.StartsWith("Vidro_"));
        string n = h0.collider ? h0.collider.transform.name + (h0.collider.transform.IsChildOf(pf) ? "" : " [FORA:" + h0.collider.transform.root.name + "]") : "nada";
        if (h0.collider && h0.collider.transform.IsChildOf(pf)) nossos++; else outros++;
        quem[n] = quem.TryGetValue(n, out int k) ? k + 1 : 1;
      }
      sb.AppendLine($"{pf.name}: raios na loja {nossos}, fora {outros} :: " + string.Join("; ", quem.Select(kv => kv.Key + "×" + kv.Value)));
    }
    // malhas visuais (sem colisor) que cruzam a vitrine: renderers de fora cujo bounds corta a caixa interna
    foreach (Transform pf in raiz.transform) {
      if (!pf.name.StartsWith("PF_loja")) continue;
      var caixa = new Bounds(new Vector3(0f, 1.5f, -1.9f), new Vector3(9.4f, 2.8f, 3.6f));
      var lista = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => !r.transform.IsChildOf(pf) && r.enabled && r.gameObject.activeInHierarchy)
        .Where(r => { var b = r.bounds; var cs = new[]{ b.center }; return caixa.Contains(pf.InverseTransformPoint(b.center)) || CruzaBounds(pf, b, caixa); }).Select(r => r.name).Distinct().Take(15);
      sb.AppendLine($"   renderers de fora que entram na loja {pf.name}: " + string.Join(", ", lista));
    }
    return sb.ToString();
  }
  static bool CruzaBounds(Transform pf, Bounds b, Bounds caixa) {
    int dentro = 0;
    for (int i = 0; i < 8; i++) { var p = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z); if (caixa.Contains(pf.InverseTransformPoint(p))) dentro++; }
    return dentro > 0;
  }
}
