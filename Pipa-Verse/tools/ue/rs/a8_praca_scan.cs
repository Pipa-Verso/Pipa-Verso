// 12/11/2026 (a8, b7): na Praça do Vento — (1) linhas (LineRenderer) mais largas na tela: largura real no ponto mais perto da
// câmera e em px; (2) NPCs com a malha longe do chão (pessoa voando): centro da malha × raiz e chão por raio.
using UnityEngine; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var cam = Camera.main; if (cam == null) return "sem câmera";
  var sb = new StringBuilder(); var c = cam.transform.position; var f = cam.transform.forward;
  float px1 = 2f * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Max(1, cam.pixelHeight);
  sb.AppendLine($"câmera {c} olha {f} altura px {cam.pixelHeight}");
  var lista = new List<(float px, string txt)>();
  foreach (var l in Object.FindObjectsByType<LineRenderer>(FindObjectsSortMode.None)) {
    if (!l.enabled || !l.gameObject.activeInHierarchy || l.positionCount < 2) continue;
    float melhor = 0f; string onde = "";
    for (int i = 0; i < l.positionCount; i++) {
      var p = l.useWorldSpace ? l.GetPosition(i) : l.transform.TransformPoint(l.GetPosition(i));
      float z = Vector3.Dot(p - c, f); if (z < 0.1f) continue;
      var vp = cam.WorldToViewportPoint(p); if (vp.x < -0.2f || vp.x > 1.2f || vp.y < -0.2f || vp.y > 1.2f) continue;
      float w = l.widthMultiplier * l.widthCurve.Evaluate(i / (float)(l.positionCount - 1));
      float px = w / (px1 * z); if (px > melhor) { melhor = px; onde = $"z {z:F1} m larg {w * 1000f:F1} mm"; }
    }
    if (melhor <= 0f) continue;
    var t = l.transform; string cam_ = t.name; for (var q = t.parent; q != null && cam_.Length < 120; q = q.parent) cam_ = q.name + "/" + cam_;
    lista.Add((melhor, $"{melhor:F1} px | {onde} | mult {l.widthMultiplier:F4} | pts {l.positionCount} | {cam_} | {l.GetType().Name} {string.Join(",", l.GetComponents<MonoBehaviour>().Select(m => m.GetType().Name))} pai {string.Join(",", (t.parent ? t.parent.GetComponents<MonoBehaviour>() : new MonoBehaviour[0]).Select(m => m.GetType().Name))}"));
  }
  sb.AppendLine($"linhas visíveis: {lista.Count}");
  foreach (var x in lista.OrderByDescending(x => x.px).Take(15)) sb.AppendLine(x.txt);
  // pessoas no alto: Animator com malha cujo centro está > 2,5 m acima do chão
  sb.AppendLine("--- malhas de personagem no alto:");
  foreach (var an in Object.FindObjectsByType<Animator>(FindObjectsSortMode.None)) {
    if (!an.isActiveAndEnabled || !an.isHuman) continue;
    var hips = an.GetBoneTransform(HumanBodyBones.Hips); if (hips == null) continue;
    if ((hips.position - c).magnitude > 150f) continue;
    float chao = Physics.Raycast(new Vector3(hips.position.x, hips.position.y + 0.5f, hips.position.z), Vector3.down, out var h, 200f, ~0, QueryTriggerInteraction.Ignore) ? h.point.y : float.NaN;
    float alt = hips.position.y - chao;
    if (float.IsNaN(chao) || alt > 2.0f) {
      var t = an.transform; string nome = t.name; for (var q = t.parent; q != null && nome.Length < 140; q = q.parent) nome = q.name + "/" + nome;
      sb.AppendLine($"{nome} | quadril {hips.position} | chão {chao:F2} (bateu {(h.collider ? h.collider.name : "-")}) | altura {alt:F2} m | raiz {t.root.position} | clipe? {an.GetCurrentAnimatorClipInfo(0).FirstOrDefault().clip?.name}");
    }
  }
  return sb.ToString();
} }
