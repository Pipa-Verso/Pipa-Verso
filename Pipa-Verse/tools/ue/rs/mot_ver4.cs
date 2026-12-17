// Em Play: para o ônibus Baixa_oeste, põe o jogador ao lado da janela do motorista e aponta a câmera do jogo para ele.
using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
  Time.timeScale = 1f;
  var b = GameObject.Find("Trafego_Onibus_Baixa_oeste"); var m = b.GetComponent<PipaVerse.Motorista>(); m.enabled = false; m.v = 0f;
  var t = b.transform; var jg = GameObject.Find("Jogador"); var cc = jg.GetComponent<CharacterController>();
  var p = t.TransformPoint(new Vector3(0.35f, 1.1f, 3.3f));
  b.GetComponent<BoxCollider>().enabled = false;
  if (cc) cc.enabled = false; jg.transform.position = p; if (cc) cc.enabled = true;
  var jogo = Object.FindFirstObjectByType(System.Type.GetType("PipaVerse.Jogo, Assembly-CSharp"));
  var rig = jogo.GetType().GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(jogo);
  var alvo = t.TransformPoint(new Vector3(-0.78f, 1.7f, 4.7f)); var d = alvo - p; d.y = 0;
  float yaw = Mathf.Atan2(d.x, -d.z); var rt = rig.GetType();
  rt.GetField("yaw").SetValue(rig, yaw); rt.GetField("pitch").SetValue(rig, -0.35f); rt.GetField("distancia").SetValue(rig, 0.35f);
  return "jogador " + p + " alvo " + alvo;
} }
