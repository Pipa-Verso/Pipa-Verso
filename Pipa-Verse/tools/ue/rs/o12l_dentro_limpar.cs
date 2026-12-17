// O12L (15/11): o que ficou dentro dos prédios movidos (OverlapBox do corpo, como o o12g_div_conferir): árvore/palmeira -> apaga
// (como o O12G na divisa); poste de iluminação -> vai para a calçada mais perto fora de todo prédio LP_ (raio acha calçada na altura
// do chão, cápsula livre, >= 0,45 m da caixa visível). Não grava a cena.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  static bool Calcada(string n) { n = n.ToLowerInvariant(); return n.Contains("calc") || n.Contains("passeio"); }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    Physics.SyncTransforms(); var sb = new StringBuilder();
    var lps = Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(l => l.name.StartsWith("LP_")).ToList();
    var visB = lps.Select(l => { var b = l.GetComponentsInChildren<Renderer>()[0].bounds; foreach (var r in l.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds); return b; }).ToList();
    bool EmPredio(Vector3 p, float f) => visB.Any(b => p.x > b.min.x - f && p.x < b.max.x + f && p.z > b.min.z - f && p.z < b.max.z + f);
    var feitos = new HashSet<GameObject>();
    foreach (var lg in lps) {
      var bc = lg.GetComponent<BoxCollider>(); if (bc == null) continue;
      var c = bc.transform.TransformPoint(bc.center); var meia = Vector3.Scale(bc.size * 0.5f, bc.transform.lossyScale) - new Vector3(0.05f, 0.3f, 0.05f);
      foreach (var h in Physics.OverlapBox(c + Vector3.up * 0.3f, meia, bc.transform.rotation, ~0, QueryTriggerInteraction.Ignore)) {
        if (h == bc || h.transform.IsChildOf(lg.transform) || h.bounds.max.y < lg.transform.position.y + 1.2f) continue;
        var n = h.name.ToLowerInvariant(); var go = h.transform.parent != null && (h.transform.parent.name.StartsWith("Arvore") || h.transform.parent.name.StartsWith("Palmeira") || h.transform.parent.name.StartsWith("Poste")) ? h.transform.parent.gameObject : h.gameObject;
        if (feitos.Contains(go)) continue; var gn = go.name.ToLowerInvariant();
        if (gn.StartsWith("arvore") || gn.StartsWith("palmeira")) { sb.Append($"{lg.name}: apagada {go.name} {go.transform.position:F2}\n"); feitos.Add(go); Undo.DestroyObjectImmediate(go); continue; }
        if (gn.StartsWith("poste")) {
          var meus = go.GetComponentsInChildren<Collider>(true); var p0 = go.transform.position; Vector3? achou = null;
          for (float r = 0.5f; r <= 20f && achou == null; r += 0.25f) for (int a = 0; a < 32 && achou == null; a++) {
            float ang = a * Mathf.PI * 2 / 32; var q = new Vector3(p0.x + Mathf.Cos(ang) * r, p0.y, p0.z + Mathf.Sin(ang) * r);
            if (EmPredio(q, 0.45f)) continue;
            var hits = Physics.RaycastAll(q + Vector3.up * 30f, Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore).Where(x => !meus.Contains(x.collider)).OrderBy(x => x.distance).ToList();
            if (hits.Count == 0 || !Calcada(hits[0].collider.name) || Mathf.Abs(hits[0].point.y - p0.y) > 0.6f) continue;
            if (Physics.OverlapCapsule(hits[0].point + Vector3.up * 0.3f, hits[0].point + Vector3.up * 7f, 0.3f, ~0, QueryTriggerInteraction.Ignore).Any(x => !meus.Contains(x) && x != hits[0].collider && !Calcada(x.name))) continue;
            achou = new Vector3(q.x, hits[0].point.y + (p0.y - p0.y), q.z); achou = new Vector3(q.x, p0.y + (hits[0].point.y - p0.y), q.z); }
          if (achou == null) { sb.Append($"{lg.name}: {go.name} SEM calçada livre\n"); continue; }
          Undo.RecordObject(go.transform, "o12l"); go.transform.position = achou.Value; feitos.Add(go);
          sb.Append($"{lg.name}: {go.name} {p0:F2} -> {achou.Value:F2}\n"); continue; }
        sb.Append($"{lg.name}: fica {h.name} (não é árvore nem poste)\n");
      }
    }
    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12l/dentro_limpar.txt", sb.ToString()); return sb.ToString();
  }
}
