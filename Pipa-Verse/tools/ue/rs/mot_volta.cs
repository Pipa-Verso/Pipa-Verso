using UnityEngine;
public static class Script { public static string Run() {
  var b = GameObject.Find("Trafego_Onibus_Baixa_oeste"); b.GetComponent<BoxCollider>().enabled = true; b.GetComponent<PipaVerse.Motorista>().enabled = true;
  var jg = GameObject.Find("Jogador"); var cc = jg.GetComponent<CharacterController>(); var p = b.transform.TransformPoint(new Vector3(-6f, 0f, 0f));
  if (Physics.Raycast(p + Vector3.up * 5f, Vector3.down, out var h, 20f)) p.y = h.point.y + 0.05f; if (cc) cc.enabled = false; jg.transform.position = p; if (cc) cc.enabled = true;
  Time.timeScale = 1f; return "ônibus de volta ao trânsito";
} }
