using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var cc = j.GetComponent<CharacterController>();
  var lago = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(m => m.name == "Lago_agua").Select(m => m.GetComponent<Renderer>().bounds.center.ToString("F0") + (m.gameObject.activeInHierarchy ? "" : "(off)"));
  return $"t={Time.time:F1} pos={j.transform.position:F1} cc={cc.enabled} vel={cc.velocity:F1} nadando={j.Nadando} lagos={string.Join(";", lago)}";
} }
