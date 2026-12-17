// 06/12 teste item 2 (sem gravar): lança, espera 20 s, recolhe e mede a cada 0,25 s onde a pipa está na tela (1ª pessoa)
using UnityEngine; using System.Reflection; using System.Collections;
public static class Script { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = (PipaVerse.Jogador)j.GetType().GetField("jogador", F).GetValue(j);
    var mis = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>(); var p = mis.pipaJogador;
    var rig = (PipaVerse.CameraRig)j.GetType().GetField("rig", F).GetValue(j);
    if (p.state == PipaVerse.EstadoPipa.Perdida) p.Pegar();
    if (p.state == PipaVerse.EstadoPipa.Guardada) { p.Lancar(jog.PosicaoMao()); j.GetType().GetField("empinando", F).SetValue(j, true); }
    j.StartCoroutine(Roteiro(p, rig, jog)); return $"pipa {p.state} 1P={rig.primeiraPessoa}";
  }
  static IEnumerator Roteiro(PipaVerse.Pipa p, PipaVerse.CameraRig rig, PipaVerse.Jogador jog) {
    yield return new WaitForSeconds(20f);
    PipaVerse.Jogo.RecolherSegurandoTeste = true; p.Recolher();
    float t = 0; while (p.state == PipaVerse.EstadoPipa.Recolhendo && t < 60f) {
      var cam = rig.camera; var vp = cam.WorldToViewportPoint(p.PosicaoVista); var d = p.PosicaoVista - cam.transform.position; float h = new Vector2(d.x, d.z).magnitude;
      Debug.Log($"[T06b] t={t:0.00} L={p.lineLength:0.0} vp=({vp.x:0.00},{vp.y:0.00},{vp.z:0.0}) elev={Mathf.Atan2(d.y, h)*Mathf.Rad2Deg:0} camPitch={-cam.transform.eulerAngles.x:0} yawErr={Vector3.SignedAngle(Vector3.ProjectOnPlane(cam.transform.forward,Vector3.up), new Vector3(d.x,0,d.z), Vector3.up):0} dist={d.magnitude:0.0} pipaY-pe={p.PosicaoVista.y-jog.Posicao.y:0.0} 1P={rig.primeiraPessoa}");
      yield return new WaitForSeconds(0.25f); t += 0.25f; }
    PipaVerse.Jogo.RecolherSegurandoTeste = null; Debug.Log($"[T06b] fim {t:0.0} s");
  }
}
