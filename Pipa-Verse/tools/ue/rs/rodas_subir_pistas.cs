// 17/10/2026 (lojas_rodas): sobe 6 cm as 3 pistas (laje acima do chão da cidade: sem z-fighting) e os marcadores delas. Salva a cena.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ABORTADO: Unity em Play";
  string s = "";
  foreach (var n in new[] { "pista_skate_vila", "pista_skate_laje", "pista_skate_centro" }) {
    var pf = GameObject.Find("Lojas_Rodas/PF_" + n); var mk = GameObject.Find("Pontos/" + n);
    if (pf && pf.transform.position.y < (n.EndsWith("vila") ? -0.05f : n.EndsWith("laje") ? 0.28f : 0.18f)) { pf.transform.position += Vector3.up * 0.06f; if (mk) mk.transform.position += Vector3.up * 0.06f; s += n + " y=" + pf.transform.position.y.ToString("F2") + "; "; }
  }
  var c = EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(c); EditorSceneManager.SaveScene(c); return s;
} }
