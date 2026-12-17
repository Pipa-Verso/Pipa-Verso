// 18/11/2026 (T14): colisores das cenas perto da casa (ligados? malha? caixa?)
using System.Text; using UnityEngine; using UnityEngine.SceneManagement;
public static class Script { public static string Run() {
  var sb = new StringBuilder();
  foreach (var n in new[] { "Perto_-16_-15", "Perto_-17_-15" })
  { var s = SceneManager.GetSceneByName(n); sb.Append($"{n} carregada={s.isLoaded}: ");
    if (!s.isLoaded) continue; int k = 0;
    foreach (var r in s.GetRootGameObjects()) foreach (var c in r.GetComponentsInChildren<Collider>(true))
    { if (k++ < 6) { var mc = c as MeshCollider; sb.Append($"{c.name} ativo={c.gameObject.activeInHierarchy} en={c.enabled} {(mc != null ? "malha=" + (mc.sharedMesh != null ? mc.sharedMesh.name + "/" + mc.sharedMesh.vertexCount : "NULL") : c.GetType().Name)} caixa={c.bounds.center:F1}/{c.bounds.size:F1}; "); } }
    sb.Append($" total {k} | "); }
  return sb.ToString(); } }
