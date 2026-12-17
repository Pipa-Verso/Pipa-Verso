using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var cam = Camera.main; string r = "";
  foreach (var p in Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).Where(x => x.name == "Morador da cidade 94" || x.name == "Morador da cidade 92")) {
    var v = cam.WorldToViewportPoint(p.transform.position + Vector3.up);
    var rends = p.Animator.GetComponentsInChildren<SkinnedMeshRenderer>(true);
    var quem = p.GetComponents<MonoBehaviour>().Select(m => m.GetType().Name);
    r += $"{p.name} tela=({v.x:F2},{v.y:F2},{v.z:F0}) naTela={(v.z > 0 && v.x > 0 && v.x < 1 && v.y > 0 && v.y < 1)} enabled={rends.Count(x => x.enabled)} forceOff={rends.Count(x => x.forceRenderingOff)} ativos={rends.Count(x => x.gameObject.activeInHierarchy)} comps={string.Join(",", quem)} | ";
  }
  return r;
} }
