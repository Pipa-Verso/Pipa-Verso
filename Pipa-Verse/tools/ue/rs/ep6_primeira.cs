// 04/12/2026 (ep. 6, gravação): SÓ NO PLAY. Câmera do jogo em 1ª pessoa (T04) nos olhos REAIS do avatar, FOV 46.
// Achado: durante o Update o osso Head do avatar fica fora do lugar (~49 m, junto da câmera) e o AvatarJogador.MedirOlho grava esse
// olho errado -> CameraRig põe a câmera longe do jogador. Aqui o olho é medido no fim do quadro (osso no lugar), no espaço do jogador,
// e aplicado no quadro seguinte logo depois do Update (antes do LateUpdate do ep6_enquadrar). Rodar de novo desliga.
using System.Collections; using System.Reflection; using UnityEngine;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public; const string K = "ep6_primeira_on";
  public static string Run() { if (!Application.isPlaying) return "fora";
    System.AppDomain.CurrentDomain.SetData("ep6_terceira_on", false);
    if (System.AppDomain.CurrentDomain.GetData(K) is bool on && on) { System.AppDomain.CurrentDomain.SetData(K, false); return "1ª pessoa desligada; " + System.AppDomain.CurrentDomain.GetData("ep6_primeira_olho"); }
    System.AppDomain.CurrentDomain.SetData(K, true);
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); j.StartCoroutine(Laco(j)); return "1ª pessoa nos olhos do avatar (fov 46)"; }
  /// <summary>Olho = osso da cabeça + 0,09 m para cima + 0,16 m à frente na direção horizontal da mira (fora do pescoço e da gola).</summary>
  static Vector3 OlhoMundo(PipaVerse.Jogador jog, Vector3 cabLocal, Vector3 frente) { var f = new Vector3(frente.x, 0f, frente.z); f = f.sqrMagnitude > 1e-6f ? f.normalized : jog.transform.forward;
    return jog.transform.TransformPoint(cabLocal) + Vector3.up * 0.09f + f * 0.16f; }
  static IEnumerator Laco(PipaVerse.Jogo j) {
    var rig = (PipaVerse.CameraRig)typeof(PipaVerse.Jogo).GetField("rig", F).GetValue(j);
    var jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador", F).GetValue(j);
    var av = typeof(PipaVerse.Jogo).GetField("avatarJogador", F).GetValue(j);
    var pAn = av.GetType().GetProperty("AnimatorVisivel", F);
    Vector3? olhoLocal = null; var eof = new WaitForEndOfFrame(); var m = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>(); Quaternion mira = Quaternion.identity; bool miraIni = false;
    while (System.AppDomain.CurrentDomain.GetData(K) is bool on && on) {
      yield return null;   // depois do Update do Jogo (rig já girou a câmera para a pipa)
      rig.primeiraPessoa = true; rig.camera.fieldOfView = 55f;
      // mira: sempre a NOSSA pipa; a rival (alvo do piloto, voando) entra quando as duas cabem: meio-ângulo entre elas < 40% do FOV horizontal
      var pj = m != null ? m.pipaJogador : null;
      if (pj != null && pj.InWorld && olhoLocal.HasValue) {
        var olho = OlhoMundo(jog, olhoLocal.Value, rig.camera.transform.forward);
        var dK = (pj.PosicaoVista - olho).normalized; var alvoDir = dK;
        var rv = PipaVerse.Jogo.AlvoPilotoTeste;
        float hfov = Camera.VerticalToHorizontalFieldOfView(rig.camera.fieldOfView, rig.camera.aspect);
        if (rv != null && rv != pj && rv.state == PipaVerse.EstadoPipa.Voando) { var dR = (rv.position - olho).normalized; if (Vector3.Angle(dK, dR) < 0.8f * hfov) alvoDir = (dK + dR).normalized; }
        var rAlvo = Quaternion.LookRotation(alvoDir, Vector3.up);
        mira = miraIni ? Quaternion.Slerp(mira, rAlvo, 1f - Mathf.Exp(-4f * Time.deltaTime)) : rAlvo; miraIni = true;
        rig.camera.transform.rotation = mira;
      }
      if (olhoLocal.HasValue) {   // âncora das mãos também (o ep6_enquadrar e o CameraRig refazem a posição a partir dela)
        var anc = OlhoMundo(jog, olhoLocal.Value, rig.camera.transform.forward);
        PipaVerse.CameraRig.AncoraMaosFP = anc; rig.camera.transform.position = anc - rig.camera.transform.forward * rig.AfastamentoAtualFP; }
      yield return eof;    // osso da cabeça no lugar (animator relido a cada quadro: o avatar pode ser refeito)
      var an = pAn.GetValue(av) as Animator; var cab = an != null && an.isHuman ? an.GetBoneTransform(HumanBodyBones.Head) : null;
      if (cab == null) { olhoLocal = null; continue; }
      var ol = jog.transform.InverseTransformPoint(cab.position);   // só a cabeça; o olho sai dela na direção da mira
      olhoLocal = ol.y > 0.4f && ol.y < 2.1f && new Vector2(ol.x, ol.z).magnitude < 0.6f ? ol : olhoLocal;   // só olho dentro do corpo
      System.AppDomain.CurrentDomain.SetData("ep6_primeira_olho", $"q{Time.frameCount} cab {cab.position} ol {ol} usado {olhoLocal}");
    }
    rig.camera.fieldOfView = 60f; }
}
