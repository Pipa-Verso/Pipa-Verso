using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var s = "";
  foreach (var p in new[] { new Vector3(-112, 10, -232), new Vector3(-95, 10, -236), new Vector3(-80, 10, -250), new Vector3(-130, 10, -220) }) {
    var hits = Physics.RaycastAll(p, Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance).Take(3);
    s += p.ToString("F0") + ": " + string.Join(", ", hits.Select(h => h.collider.name + "@" + h.point.y.ToString("F2") + " L" + h.collider.gameObject.layer)) + " agua=" + PipaVerse.AguaMundo.Nivel(p) + " | ";
  }
  var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
  var comps = j.GetComponents<MonoBehaviour>().Where(m => m.enabled).Select(m => m.GetType().Name);
  return s + " comps: " + string.Join(",", comps);
} }
