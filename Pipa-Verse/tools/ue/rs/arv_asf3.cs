using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
public static class Script { const string ARG = "ver";
  static string P(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    // colisores temporários com a malha VISÍVEL de cada peça de rua (LOD0 ou renderer comum) que tenha material de asfalto
    var tmp = new List<(MeshCollider c, Renderer r)>();
    foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
      if (!r.name.StartsWith("LN_R1_") || !r.sharedMaterials.Any(m => m && m.name.ToLower().Contains("asfalt"))) continue; if (r.name.Contains("_LOD1") || r.name.Contains("_LOD2")) continue;
      var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
      var go = new GameObject("_tmp_asf"); go.hideFlags = HideFlags.HideAndDontSave; go.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation); go.transform.localScale = r.transform.lossyScale;
      var mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; tmp.Add((mc, r)); }
    Physics.SyncTransforms();
    var alvo = new Dictionary<GameObject,string>();
    try {
      foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
        var bb0 = r.bounds; if (bb0.center.x < -170 || bb0.center.x > 140 || bb0.center.z < 220 || bb0.center.z > 430 || bb0.size.y < 0.8f || bb0.size.y > 14f || bb0.size.x > 10f || bb0.size.z > 10f || r.name.StartsWith("LN_R1_") || r.transform.root.name.Contains("Casas")) continue;
        var t = r.transform; while (t.parent && (t.parent.name.StartsWith("Arvore") || t.parent.name.StartsWith("Palmeira") || t.parent.name.StartsWith("Arbusto") || t.parent.GetComponent<LODGroup>())) t = t.parent;
        if (alvo.ContainsKey(t.gameObject)) continue; var b = r.bounds; if (b.size.y > 25 || b.size.x > 20) continue;
        var o = new Vector3(b.center.x, b.min.y + 0.6f, b.center.z); var ray = new Ray(o, Vector3.down);
        // chão real mais próximo (qualquer colisor) para saber a altura do apoio
        float chao = Physics.RaycastAll(o, Vector3.down, 2f, ~0, QueryTriggerInteraction.Ignore).Where(h => !h.collider.transform.IsChildOf(t) && h.collider.name != "_tmp_asf").Select(h => h.distance).DefaultIfEmpty(99).Min();
        foreach (var (c, rr) in tmp) { if (!c.Raycast(ray, out var h, 2f)) continue; if (h.distance > 1.2f) continue;
          var m = c.sharedMesh; int ti = h.triangleIndex * 3; string mat = "";
          for (int s = 0; s < m.subMeshCount; s++) { var d = m.GetSubMesh(s); if (ti >= d.indexStart && ti < d.indexStart + d.indexCount) { mat = s < rr.sharedMaterials.Length && rr.sharedMaterials[s] ? rr.sharedMaterials[s].name : ""; break; } }
          if (mat.ToLower().Contains("asfalt")) { alvo[t.gameObject] = P(t) + " " + t.position.ToString("F1") + " [" + string.Join(",", r.sharedMaterials.Where(x=>x).Select(x=>x.name)) + "]"; break; } } }
    } finally { foreach (var (c, _) in tmp) Object.DestroyImmediate(c.gameObject); }
    var s2 = $"no asfalto: {alvo.Count} ## " + string.Join(" ## ", alvo.Values);
    if (ARG == "apagar" && alvo.Count > 0) { foreach (var g in alvo.Keys) Object.DestroyImmediate(g); var sc = EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(sc); s2 += " ## APAGADAS salva=" + EditorSceneManager.SaveScene(sc); }
    return s2; } }
