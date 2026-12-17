// 07/12/2026 (sessão 0f182f76): sentados e Morador 91 — sola (vértice mais baixo da MALHA assada perto de cada pé) contra o CHÃO REAL
// (o acerto mais baixo do raio para baixo: banco/mesa ficam acima dele) e foto em zoom pela câmera do jogo (CameraRig.retrato).
// Argumentos: "medir" | "ir:<nome>" | "mira:<nome>" | "foto:<nome>" | "solta".
using UnityEngine; using System.Linq; using System.Text; using System.Reflection;
public static class Script {
  static PipaVerse.Personagem Achar(string nome) => Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).FirstOrDefault(p => p.name == nome);
  static float ChaoReal(Vector3 p, Transform eu) {
    var hs = Physics.RaycastAll(p + Vector3.up * 1.5f, Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore).Where(h => !h.transform.IsChildOf(eu)).ToArray();
    hs = hs.Where(h => h.collider.gameObject.layer != LayerMask.NameToLayer("Moradores") && !System.Text.RegularExpressions.Regex.IsMatch(h.transform.name + "/" + (h.transform.parent ? h.transform.parent.name : ""), "(?i)banco|cadeira|mesa|lixeira|toalha")).ToArray();
    return hs.Length == 0 ? float.NaN : hs.Max(h => h.point.y);   // chão real = o acerto mais ALTO que não é móvel nem gente
  }
  static object Rig() { var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); return j.GetType().GetField("rig", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.GetValue(j); }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    string arg = "@ARG@"; PipaVerse.Demo.EstadoDemo.SemGravar = true;
    var jog = PipaVerse.Jogador.Atual;
    if (arg.StartsWith("ir:")) { var p = Achar(arg.Substring(3)); if (!p) return "não achei"; var d = p.transform.position + p.transform.forward * 3f; jog.Teleportar(d); return $"jogador em {d}"; }
    if (arg.StartsWith("mira:")) {
      var p = Achar(arg.Substring(5)); if (!p) return "não achei"; var an = p.Animator;
      var pe = (an.GetBoneTransform(HumanBodyBones.LeftFoot).position + an.GetBoneTransform(HumanBodyBones.RightFoot).position) * 0.5f;
      var alvo = new Vector3(pe.x, (pe.y + an.GetBoneTransform(HumanBodyBones.Hips).position.y) * 0.5f, pe.z);
      var frente = (p.transform.right * 0.8f + p.transform.forward * 0.6f).normalized; var cam = Camera.main; float fim = Time.realtimeSinceStartup + 6f;
      UnityEngine.Events.UnityAction cb = null;
      cb = () => { if (Time.realtimeSinceStartup > fim || cam == null) { Application.onBeforeRender -= cb; return; }
        cam.transform.position = alvo + frente * 1.4f + Vector3.up * 0.15f; cam.transform.rotation = Quaternion.LookRotation(alvo - cam.transform.position, Vector3.up); };
      Application.onBeforeRender += cb;
      return "mirando " + p.name;
    }
    if (arg.StartsWith("foto:")) {
      foreach (var t in Object.FindObjectsByType<UnityEngine.UI.Text>(FindObjectsSortMode.None)) if (t.text != null && t.text.Contains("Clique para")) { var pai = t.transform.parent; while (pai != null && pai.parent != null && pai.GetComponent<Canvas>() == null) { if (pai.GetComponent<UnityEngine.UI.Image>() != null) { pai.gameObject.SetActive(false); break; } pai = pai.parent; } }
      foreach (var t in Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsSortMode.None)) if (t.text != null && t.text.Contains("Clique para")) { var pai = t.transform.parent; while (pai != null && pai.parent != null && pai.GetComponent<Canvas>() == null) { if (pai.GetComponent<UnityEngine.UI.Image>() != null) { pai.gameObject.SetActive(false); break; } pai = pai.parent; } }
      var c = @"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-12-07\npcs\prova\sentado_" + arg.Substring(5).Replace(' ', '_') + "_" + System.DateTime.Now.ToString("HHmmss") + ".png";
      ScreenCapture.CaptureScreenshot(c); return "foto " + c;
    }
    if (arg == "solta") { var rig = Rig(); rig.GetType().GetField("retrato").SetValue(rig, null); return "câmera normal"; }
    // medir
    var sb = new StringBuilder(); var malha = new Mesh();
    foreach (var p in Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None)) {
      if (p == null || p.Animator == null || !p.Animator.isHuman || p.Animator.avatar == null || p.transform == jog.transform) continue;
      string an0 = p.Animacao ?? ""; bool alvo = an0.Contains("sentad") || p.name.Contains("piquenique") || p.name == "Morador da cidade 91";
      if (!alvo) continue;
      float dist = Vector3.Distance(p.transform.position, jog.transform.position);
      var an = p.Animator; var pes = new[] { an.GetBoneTransform(HumanBodyBones.LeftFoot), an.GetBoneTransform(HumanBodyBones.RightFoot) };
      var rends = an.GetComponentsInChildren<SkinnedMeshRenderer>(false).Where(r => r.enabled && r.sharedMesh != null).ToArray();
      if (rends.Length == 0 || dist > 200f) { sb.Append($"{p.name} d={dist:F0}m anim={an0} sem corpo montado\n"); continue; }
      float[] sola = { float.PositiveInfinity, float.PositiveInfinity };
      foreach (var r in rends) {
        r.BakeMesh(malha, true); var m = r.transform.localToWorldMatrix; var vs = malha.vertices;
        for (int i = 0; i < vs.Length; i++) { var w = m.MultiplyPoint3x4(vs[i]);
          for (int k = 0; k < 2; k++) { var fp = pes[k].position; if (new Vector2(w.x - fp.x, w.z - fp.z).sqrMagnitude < 0.16f * 0.16f && w.y < fp.y + 0.05f && w.y < sola[k]) sola[k] = w.y; } }
      }
      var linha = new StringBuilder($"{p.name} d={dist:F0}m anim={an0} quadril={an.GetBoneTransform(HumanBodyBones.Hips).position.y - ChaoReal(an.GetBoneTransform(HumanBodyBones.Hips).position, p.transform):F2}m |");
      for (int k = 0; k < 2; k++) { float ch = ChaoReal(pes[k].position, p.transform); linha.Append($" {(k == 0 ? "E" : "D")}: sola−chão={(sola[k] - ch) * 1000f:F0} mm"); }
      sb.Append(linha).Append('\n');
    }
    Object.Destroy(malha);
    return sb.Length == 0 ? "nenhum sentado" : sb.ToString();
  }
}
