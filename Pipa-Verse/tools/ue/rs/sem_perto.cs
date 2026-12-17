using UnityEngine; using System.Reflection; using System.Linq;
public static class Script { public static string Run() {
  var luz = GameObject.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name.StartsWith("Semaforo_") && t.parent != null && t.parent.name == "TrafegoCidade")
            .OrderBy(t => Vector3.Distance(t.position, new Vector3(340, 0, 300))).First();
  var p = luz.position - luz.forward * 6f + luz.right * 1.5f;
  var jg = GameObject.Find("Jogador"); var cc = jg.GetComponent<CharacterController>();
  if (Physics.Raycast(p + Vector3.up * 5f, Vector3.down, out var h, 20f)) p.y = h.point.y + 0.05f;
  if (cc) cc.enabled = false; jg.transform.position = p; if (cc) cc.enabled = true;
  var jogo = Object.FindFirstObjectByType(System.Type.GetType("PipaVerse.Jogo, Assembly-CSharp"));
  var rig = jogo.GetType().GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(jogo); var rt = rig.GetType();
  var d = luz.position - p; rt.GetField("yaw").SetValue(rig, Mathf.Atan2(d.x, -d.z)); rt.GetField("pitch").SetValue(rig, 0.15f); rt.GetField("distancia").SetValue(rig, 2.2f);
  return luz.name + " em " + luz.position;
} }
