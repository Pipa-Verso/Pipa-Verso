using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
  var jg = GameObject.Find("Jogador"); var cc = jg.GetComponent<CharacterController>();
  var p = new Vector3(352f, 0f, 300f);
  if (Physics.Raycast(p + Vector3.up * 50f, Vector3.down, out var h, 100f)) p.y = h.point.y + 0.05f;
  if (cc) cc.enabled = false; jg.transform.position = p; if (cc) cc.enabled = true;
  var jogo = Object.FindFirstObjectByType(System.Type.GetType("PipaVerse.Jogo, Assembly-CSharp"));
  var rig = jogo.GetType().GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(jogo); var rt = rig.GetType();
  rt.GetField("yaw").SetValue(rig, Mathf.PI); rt.GetField("pitch").SetValue(rig, -0.35f); rt.GetField("distancia").SetValue(rig, 7f);
  return "jogador no Centro " + p;
} }
