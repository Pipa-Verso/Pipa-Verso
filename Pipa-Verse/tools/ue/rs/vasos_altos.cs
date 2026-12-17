using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  int n = 0, nd = 0; Physics.SyncTransforms();
  foreach (var v in GameObject.Find("ReeloCityBairros").GetComponentsInChildren<Transform>(true).Where(t => t.name == "Vaso_asset" || t.name == "Porta_asset").ToList()) {
    var r = v.GetComponent<Renderer>(); var b = r.bounds;
    var hs = Physics.RaycastAll(new Vector3(b.center.x, b.min.y + 0.3f, b.center.z) + Vector3.up * 0.01f, Vector3.down, 30f, ~0, QueryTriggerInteraction.Ignore);
    float chao = hs.Length > 0 ? hs.Max(h => h.point.y) : -99;
    if (b.min.y - chao > 0.6f) { if (v.name == "Vaso_asset") { Object.DestroyImmediate(v.gameObject); n++; } else nd++; }
  }
  UnityEditor.SceneManagement.EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
  return $"vasos no ar removidos {n}; portas acima do chão (sacada) {nd}";
} }
