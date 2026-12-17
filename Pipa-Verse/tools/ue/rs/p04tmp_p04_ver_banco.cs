// 25/11/2026 (P04_V5b): o banco APARECE no Play? Banco_027 Malandro da praça = "<nome do banco> <nome do NPC sentado>".
// Para cada objeto carregado com o nome do banco: cena, ativo, MeshRenderer ligado, isVisible (alguma câmera desenha), LODGroup (LODs e qual
// está ativo pelo tamanho na tela da câmera principal), bounds do renderer contém o ponto sob o quadril do NPC? E o que a câmera atravessa
// até o quadril (raio da câmera ao quadril: objetos no caminho). Grava em medidas/ver_banco.txt.
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { const string ARG = "Banco_027 Malandro da praça";
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var a = ARG.Split(new[] { ' ' }, 2); var sb = new System.Text.StringBuilder($"{System.DateTime.Now:HH:mm:ss} banco {a[0]}:\n"); var cam = Camera.main;
    Transform hq = null;
    if (a.Length > 1) { var p = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).FirstOrDefault(x => { for (var t = x.transform; t != null; t = t.parent) if (t.name.IndexOf(a[1], System.StringComparison.OrdinalIgnoreCase) >= 0) return true; return false; });
      if (p != null && p.Animator != null && p.Animator.isHuman) hq = p.Animator.GetBoneTransform(HumanBodyBones.Hips); }
    foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>().Where(g => g.name == a[0] && g.scene.IsValid())) {
      var r = go.GetComponent<MeshRenderer>(); var lg = go.GetComponent<LODGroup>(); var mc = go.GetComponent<MeshCollider>();
      string lod = "sem LODGroup";
      if (lg != null && cam != null) { var lods = lg.GetLODs(); float d = Vector3.Distance(cam.transform.position, lg.transform.TransformPoint(lg.localReferencePoint));
        float alt = lg.size * Mathf.Abs(go.transform.lossyScale.y) / (2f * d * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad)) * QualitySettings.lodBias;
        int ativo = -1; for (int i = 0; i < lods.Length; i++) if (alt >= lods[i].screenRelativeTransitionHeight) { ativo = i; break; }
        lod = $"LODGroup ligado={lg.enabled} {lods.Length} LODs, altura na tela {alt:0.000} -> LOD ativo {(ativo < 0 ? "NENHUM (culled)" : ativo.ToString())}"; }
      bool contem = hq != null && r != null && r.bounds.Contains(new Vector3(hq.position.x, r.bounds.center.y, hq.position.z));
      sb.AppendLine($"  cena {go.scene.name}: ativo={go.activeInHierarchy} MeshRenderer={(r != null ? $"ligado={r.enabled} isVisible={r.isVisible} bounds={r.bounds.center:F2}±{r.bounds.extents:F2}" : "não tem")} MeshCollider={(mc != null ? mc.enabled.ToString() : "não")} {lod} | bounds contém o ponto sob o quadril: {contem}");
    }
    if (hq != null && cam != null) {
      var dir = hq.position - cam.transform.position; var hits = Physics.RaycastAll(cam.transform.position, dir.normalized, dir.magnitude, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance);
      sb.AppendLine($"  câmera {cam.transform.position:F2} -> quadril {hq.position:F2} ({dir.magnitude:0.00} m); no caminho: " + string.Join(", ", hits.Select(h => $"{h.collider.name}@{h.distance:0.00}")));
    }
    var s = sb.ToString(); System.IO.File.AppendAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs/medidas/ver_banco.txt", s); return s.Replace("\"", "'").Replace("\n", " | ");
  }
}
