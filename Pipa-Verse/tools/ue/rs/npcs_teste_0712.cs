// 07/12/2026 (sessão 0f182f76): teste em Play da correção dos NPCs (commit 2ee584467). Só leitura.
// Para cada personagem (Empinador_* e moradores) a até 150 m do jogador: distância do quadril (Hips) à raiz (corpo deslocado = defeito),
// folga dos pés ao chão (raio para baixo do pé mais baixo), animação tocando, e se o corpo está desenhado (renderers ligados e não forçados off).
using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo";
  var jog = PipaVerse.Jogador.Atual; var olho = jog != null ? jog.transform.position : Vector3.zero;
  var s = new StringBuilder(); int n = 0, longe = 0, flut = 0, semDesenho = 0; float piorQ = 0, piorPe = 0;
  foreach (var p in Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None)) {
    if (p == null || p.Animator == null) continue;
    if (jog != null && p.transform == jog.transform) continue;
    float d = Vector3.Distance(p.transform.position, olho); if (d > 150f) continue;
    var an = p.Animator; if (!an.isHuman) continue;
    var hips = an.GetBoneTransform(HumanBodyBones.Hips); if (hips == null) continue;
    var raiz = an.transform;
    float dq = Vector3.Distance(new Vector3(hips.position.x, 0, hips.position.z), new Vector3(raiz.position.x, 0, raiz.position.z));
    float hq = hips.position.y - raiz.position.y;
    var pe1 = an.GetBoneTransform(HumanBodyBones.LeftFoot); var pe2 = an.GetBoneTransform(HumanBodyBones.RightFoot);
    float folga = float.NaN;
    if (pe1 != null && pe2 != null) {
      var pe = pe1.position.y < pe2.position.y ? pe1 : pe2;
      if (Physics.Raycast(pe.position + Vector3.up * 0.5f, Vector3.down, out var h, 3f, ~0, QueryTriggerInteraction.Ignore)) folga = pe.position.y - h.point.y;
    }
    var rends = an.GetComponentsInChildren<SkinnedMeshRenderer>(true);
    int vis = rends.Count(r => r.enabled && r.gameObject.activeInHierarchy && !r.forceRenderingOff);
    n++;
    bool desloc = dq > 0.6f || hq > 1.6f || hq < 0.2f; if (desloc) longe++;
    if (!float.IsNaN(folga) && folga > 0.15f) flut++;
    if (vis == 0) semDesenho++;
    piorQ = Mathf.Max(piorQ, dq); if (!float.IsNaN(folga)) piorPe = Mathf.Max(piorPe, folga);
    if (p.name.StartsWith("Empinador_") || desloc || (!float.IsNaN(folga) && folga > 0.15f))
      s.Append($"{p.name} d={d:F0}m quadril×raiz={dq:F2}m altQuadril={hq:F2}m péAoChão={(float.IsNaN(folga) ? "?" : (folga * 1000f).ToString("F0") + "mm")} anim={p.Animacao} desenhados={vis}/{rends.Length}\n");
  }
  return $"jogador={olho} | {n} personagens a ≤150 m | corpo deslocado: {longe} | pés >150 mm do chão: {flut} | sem desenho: {semDesenho} | pior quadril×raiz {piorQ:F2} m | pior pé {piorPe * 1000f:F0} mm\n" + s.ToString();
} }
