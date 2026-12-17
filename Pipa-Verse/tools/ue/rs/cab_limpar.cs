using UnityEngine; using System.Linq;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora"; int n = 0;
  foreach (var g in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(r => r.name == "CabeloVerso")) { Object.Destroy(g.gameObject); n++; }
  var mgr = Object.FindFirstObjectByType<PipaVerse.Avatares.CabeloComProfundidade>(FindObjectsInactive.Include); if (mgr != null) mgr.enabled = true;
  int k = 0; foreach (var r in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(r => r.name == "CabeloProfundidade")) { r.gameObject.SetActive(true); k++; }
  return $"verso removidas {n}, profundidade religadas {k}"; } }
