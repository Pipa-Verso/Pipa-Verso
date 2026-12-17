using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
public static class Script { const string ARG = "ver";
  static string MatNoPonto(RaycastHit h) {
    var c = h.collider; Renderer r = c.GetComponent<Renderer>(); Mesh malha = null;
    if (!r) { var lg = c.GetComponent<LODGroup>(); if (lg) { var l = lg.GetLODs(); if (l.Length > 0 && l[0].renderers.Length > 0) r = l[0].renderers[0]; } }
    if (!r) return "";
    var mf = r.GetComponent<MeshFilter>(); malha = mf ? mf.sharedMesh : null; var mc = c as MeshCollider;
    if (mc && mc.sharedMesh && h.triangleIndex >= 0) { var m = mc.sharedMesh; int t = h.triangleIndex * 3;
      for (int s = 0; s < m.subMeshCount; s++) { var d = m.GetSubMesh(s); if (t >= d.indexStart && t < d.indexStart + d.indexCount) return s < r.sharedMaterials.Length && r.sharedMaterials[s] ? r.sharedMaterials[s].name + (m == malha ? "" : "?") : ""; } }
    return string.Join(",", r.sharedMaterials.Where(x => x).Select(x => x.name)); }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    Physics.SyncTransforms(); var alvo = new HashSet<GameObject>(); var ex = new List<string>(); var hist = new Dictionary<string,int>(); var todos = new List<string>();
    foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
      bool folha = r.sharedMaterials.Any(m => m && (m.name.ToLower().Contains("folha") || m.name.ToLower().Contains("copa") || m.name.ToLower().Contains("palm") || m.name.ToLower().Contains("leaf")));
      if (!folha) continue;
      var g = r.gameObject; var t = r.transform; while (t.parent && (t.parent.name.StartsWith("Arvore") || t.parent.name.StartsWith("Palmeira") || t.parent.GetComponent<LODGroup>())) t = t.parent; g = t.gameObject;
      if (alvo.Contains(g)) continue;
      var b = r.bounds; if (b.size.y > 25 || b.size.x > 20) continue;
      var o = new Vector3(b.center.x, b.min.y + 1.2f, b.center.z);
      var hs = Physics.RaycastAll(o, Vector3.down, 3f, ~0, QueryTriggerInteraction.Ignore).Where(h => !h.collider.transform.IsChildOf(t)).OrderBy(h => h.distance).ToArray();
      if (hs.Length == 0) continue; var mat = MatNoPonto(hs[0]);
      if (g.name.StartsWith("Arbusto_muro")) todos.Add(g.name + g.transform.position.ToString("F1") + " " + hs[0].collider.name + "/" + mat);
      if (!mat.ToLower().Contains("asfalt") || mat.Contains(",")) continue;
      alvo.Add(g); var k = hs[0].collider.name; hist[k] = hist.TryGetValue(k, out var v) ? v+1 : 1;
      if (ex.Count < 60) ex.Add(g.name + g.transform.position.ToString("F1") + " em " + k + "/" + mat); }
    var s = $"árvores no asfalto: {alvo.Count}\n" + string.Join("; ", hist.Select(x => x.Value + "x " + x.Key)) + "\n" + string.Join("\n", ex);
    if (ARG == "apagar" && alvo.Count > 0) { foreach (var g in alvo) Object.DestroyImmediate(g); var sc = EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc); s += "\nAPAGADAS e cena salva"; }
    return s + " ## TODOS ARBUSTO_MURO " + todos.Count + ": ## " + string.Join(" ## ", todos); } }
