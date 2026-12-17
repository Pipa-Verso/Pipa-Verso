// 07/12/2026 (sessão 0f182f76): só leitura — por personagem a ≤150 m: nome, desenhados, e o que está embaixo do pé (colisor achado).
using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var jog = PipaVerse.Jogador.Atual; var olho = jog.transform.position; var s = new StringBuilder(); var vis = new StringBuilder();
  foreach (var p in Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None)) {
    if (p == null || p.Animator == null || p.transform == jog.transform) continue;
    float d = Vector3.Distance(p.transform.position, olho); if (d > 150f) continue;
    var rends = p.Animator.GetComponentsInChildren<SkinnedMeshRenderer>(true);
    int v = rends.Count(r => r.enabled && r.gameObject.activeInHierarchy && !r.forceRenderingOff);
    vis.Append(v > 0 ? "1" : "0");
    if (v == 0) s.Append($"SEM DESENHO: {p.name} d={d:F0} ativo={p.gameObject.activeInHierarchy} rends={rends.Length}\n");
    if (p.name.Contains("91") || p.Animacao == "espera") {
      var an = p.Animator; var pe = an.GetBoneTransform(HumanBodyBones.LeftFoot);
      if (pe != null && Physics.Raycast(pe.position + Vector3.up * 0.5f, Vector3.down, out var h, 3f, ~0, QueryTriggerInteraction.Ignore))
        s.Append($"{p.name} anim={p.Animacao} pé y={pe.position.y:F2} chão y={h.point.y:F2} em '{h.collider.name}' raiz y={p.transform.position.y:F2}\n");
    }
  }
  return "vis=" + vis + "\n" + s;
} }
