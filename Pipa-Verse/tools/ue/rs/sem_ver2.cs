using UnityEngine; using System.Reflection; using System.Linq;
public static class Script { public static string Run() {
  var sem = PipaVerse.Semaforos.Instancia; var s = "";
  // veículos parados: cor do semáforo mais próximo à frente
  foreach (var m in Object.FindObjectsByType<PipaVerse.Motorista>(FindObjectsSortMode.None).Where(m => m.v < 0.3f)) {
    int jm = -1; float dm = 1e9f;
    for (int j = 0; j < sem.cruzamentos.Count; j++) { float d = Vector3.Distance(m.transform.position, sem.cruzamentos[j].c); if (d < dm) { dm = d; jm = j; } }
    s += $"{m.name.Replace("Trafego_", "")}: cruz {jm} a {dm:F1} m (r {sem.cruzamentos[jm].r:F1}) g0={sem.Estado(jm, 0)} g1={sem.Estado(jm, 1)}; ";
  }
  // câmera: cruzamento do Centro mais perto de (340, 300)
  var cz = sem.cruzamentos.OrderBy(c => Vector3.Distance(c.c, new Vector3(340, 0, 330))).First();
  var jg = GameObject.Find("Jogador"); var cc = jg.GetComponent<CharacterController>();
  var p = cz.c + cz.dir[0] * (cz.r + 7f) + Vector3.Cross(Vector3.up, cz.dir[0]) * 2f; p.y = cz.c.y + 0.3f;
  if (cc) cc.enabled = false; jg.transform.position = p; if (cc) cc.enabled = true;
  var jogo = Object.FindFirstObjectByType(System.Type.GetType("PipaVerse.Jogo, Assembly-CSharp"));
  var rig = jogo.GetType().GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(jogo); var rt = rig.GetType();
  var d2 = cz.c - p; rt.GetField("yaw").SetValue(rig, Mathf.Atan2(d2.x, -d2.z)); rt.GetField("pitch").SetValue(rig, -0.05f); rt.GetField("distancia").SetValue(rig, 2.5f);
  return s + " | jogador em " + p + " olhando o cruzamento " + cz.c;
} }
