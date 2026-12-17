// 03/12/2026 (ep. 6, plano do corte): durante @ARG@ s a câmera DO JOGO fica atrás do jogador mirando o MEIO entre a pipa dele e a pipa
// adversária mais próxima dela, com o olhar alto o bastante para as duas pipas e o cruzamento das linhas ficarem dentro do quadro; FOV da câmera principal estreitado para @FOV@° no período (devolvido no fim).
using System.Collections; using System.Linq; using System.Reflection; using UnityEngine;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
  public static string Run() { if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); j.StartCoroutine(Cam(j, float.Parse("@ARG@", System.Globalization.CultureInfo.InvariantCulture))); return "câmera nas duas pipas @ARG@ s"; }
  static IEnumerator Cam(PipaVerse.Jogo j, float seg) {
    var jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador",F).GetValue(j);
    var rig = (PipaVerse.CameraRig)typeof(PipaVerse.Jogo).GetField("rig",F).GetValue(j);
    var m = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>(); var p = m.pipaJogador;
    var ks = Object.FindObjectsByType<PipaVerse.Demo.Missao>(FindObjectsSortMode.None).SelectMany(x => ((System.Collections.IEnumerable)x.GetType().GetField("praca_",F).GetValue(x)).Cast<object>())
      .Select(e => (PipaVerse.Pipa)e.GetType().GetField("kite",F).GetValue(e)).Where(k => k != null && k != p).ToList();
    float t0 = Time.time, tx = rig.taxaAssistencia, yaw = rig.yaw, pitch = 0.4f; rig.taxaAssistencia = 0f; var cam = Camera.main; float fov0 = cam.fieldOfView; Vector3 meio = jog.Posicao + Vector3.up * 20f;
    while (Time.time - t0 < seg && Application.isPlaying) {
      var pe = jog.Posicao; var a = p.InWorld ? p.position : pe + Vector3.up * 20f + jog.transform.forward * 15f;
      var outra = PipaVerse.Jogo.AlvoPilotoTeste != null && PipaVerse.Jogo.AlvoPilotoTeste.InWorld ? PipaVerse.Jogo.AlvoPilotoTeste : ks.Where(k => k.Active && k.InWorld && (k.position - a).magnitude < 40f).OrderBy(k => (k.position - a).sqrMagnitude).FirstOrDefault();
      var alvo = outra != null ? (a + outra.position) * 0.5f : a; meio = Vector3.Lerp(meio, alvo, 0.05f);
      float dx = meio.x - pe.x, dz = meio.z - pe.z, d = Mathf.Max(1f, Mathf.Sqrt(dx*dx+dz*dz));
      float yw = Mathf.Atan2(dx, -dz), pt = Mathf.Clamp(Mathf.Atan2(meio.y - pe.y - 1.6f, d) * 1.0f, 0.3f, 1.0f);
      yaw = Mathf.LerpAngle(yaw * Mathf.Rad2Deg, yw * Mathf.Rad2Deg, 0.05f) * Mathf.Deg2Rad; pitch = Mathf.Lerp(pitch, pt, 0.05f);
      rig.primeiraPessoa = false; rig.distancia = 9f; cam.fieldOfView = @FOV@f; rig.yaw = yaw; rig.pitch = pitch; yield return null; }
    rig.taxaAssistencia = tx; cam.fieldOfView = fov0;
  }
}
