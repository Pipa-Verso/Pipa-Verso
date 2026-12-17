// Todos os avatares Genies com malha visível: dono (morador/motorista/pedestre/empinador/outro), quadril e pés acima do chão.
using UnityEngine; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play"; var tipos = new Dictionary<string, int>(); var ruins = new List<string>();
  var cam = Camera.main.transform.position;
  foreach (var av in Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsSortMode.None)) {
    if (!av.Raiz || !av.AnimatorVisivel) continue; if (!av.Raiz.GetComponentsInChildren<SkinnedMeshRenderer>().Any(r => r.enabled && r.isVisible)) continue;
    string dono = av.GetComponent<PipaVerse.Morador>() ? "morador" : av.GetComponentInParent<PipaVerse.MotoristaVeiculo>() ? "motorista" : av.name.StartsWith("PedestreGenies") ? "pedestre" : av.GetComponent<PipaVerse.Jogador>() || av.GetComponentInParent<PipaVerse.Jogador>() ? "jogador" : av.name + "/" + av.transform.parent?.name;
    tipos[dono] = tipos.TryGetValue(dono, out var c) ? c + 1 : 1;
    var a = av.AnimatorVisivel; var q = a.GetBoneTransform(HumanBodyBones.Hips); var l = a.GetBoneTransform(HumanBodyBones.LeftFoot); var r = a.GetBoneTransform(HumanBodyBones.RightFoot); if (!q || !l || !r) continue;
    float pe = Mathf.Min(l.position.y, r.position.y);
    if (!Physics.Raycast(new Vector3(q.position.x, q.position.y + 0.3f, q.position.z), Vector3.down, out var h, 5f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) { ruins.Add($"{dono}:{av.name} SEM CHÃO embaixo q{q.position.y:F1}"); continue; }
    float dq = q.position.y - h.point.y, dp = pe - h.point.y;
    if (dono != "motorista" && (dp > 0.2f || dp < 0.0f || dq < 0.45f)) ruins.Add($"{dono}:{av.name} quadril {dq:F2} pé {dp:F2} @{(q.position - cam).magnitude:F0}m chão={h.collider.name}");
  }
  return "visíveis: " + string.Join(", ", tipos.Select(x => x.Key + " x" + x.Value)) + " | estranhos " + ruins.Count + ": " + string.Join(" ; ", ruins.Take(25)); } }
