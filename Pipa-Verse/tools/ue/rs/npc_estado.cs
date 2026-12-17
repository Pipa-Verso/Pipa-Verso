// Prova do item 12 em Play: cada Animator de personagem (não carro/bicho): ligado?, clipe tocando, velocidade real (entre duas
// chamadas), altura do pé em relação ao chão, deslizando (anda com clipe parado / clipe de andar e parado no lugar).
using UnityEngine; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "não está em Play";
  var antes = System.AppDomain.CurrentDomain.GetData("npc_pos") as Dictionary<int, Vector3> ?? new Dictionary<int, Vector3>(); float tAnt = System.AppDomain.CurrentDomain.GetData("npc_t") is float f ? f : -1f;
  var agora = new Dictionary<int, Vector3>(); float dt = tAnt > 0 ? Time.time - tAnt : 0f;
  var anims = Object.FindObjectsByType<Animator>(FindObjectsSortMode.None).Where(a => a.isHuman || a.avatar == null || a.GetComponentInChildren<SkinnedMeshRenderer>()).Where(a => !a.transform.root.name.StartsWith("Trafego") && !a.name.ToLower().Contains("galinha") && !a.name.ToLower().Contains("cao") && !a.transform.root.name.Contains("Fauna")).ToList();
  int n = 0, desl = 0, semClipe = 0, flut = 0, enterrado = 0, desliz = 0, longe = 0; var ex = new List<string>(); var clipes = new Dictionary<string, int>();
  var cam = Camera.main ? Camera.main.transform.position : Vector3.zero;
  foreach (var a in anims) { var t = a.transform; n++; int id = a.GetInstanceID(); agora[id] = t.position;
    if ((t.position - cam).magnitude > 120f) { longe++; continue; }
    string clip = "-"; if (a.isActiveAndEnabled && a.runtimeAnimatorController) { var ci = a.GetCurrentAnimatorClipInfo(0); if (ci.Length > 0) clip = ci[0].clip.name; }
    if (!a.isActiveAndEnabled) desl++; if (clip == "-") semClipe++; clipes[clip] = clipes.TryGetValue(clip, out var c) ? c + 1 : 1;
    float v = antes.TryGetValue(id, out var p0) && dt > 0 ? Vector3.Distance(new Vector3(p0.x, 0, p0.z), new Vector3(t.position.x, 0, t.position.z)) / dt : -1;
    float pe = float.NaN; foreach (var h in Physics.RaycastAll(t.position + Vector3.up * 1.0f, Vector3.down, 4f).OrderBy(h => h.distance)) { if (h.collider.transform.IsChildOf(t.root)) continue; pe = t.position.y - h.point.y; break; }
    bool andaClipe = clip.ToLower().Contains("andar") || clip.ToLower().Contains("walk") || clip.ToLower().Contains("correr") || clip.ToLower().Contains("run");
    if (!float.IsNaN(pe) && pe > 0.08f) flut++; if (!float.IsNaN(pe) && pe < -0.08f) enterrado++;
    if (v > 0.3f && !andaClipe || v >= 0 && v < 0.05f && andaClipe) desliz++;
    if (ex.Count < 14 && (!a.isActiveAndEnabled || clip == "-" || pe > 0.08f || pe < -0.08f || v > 0.3f && !andaClipe)) ex.Add($"{t.root.name}/{t.name} clip {clip} v{v:F1} pé{pe:F2}");
  }
  System.AppDomain.CurrentDomain.SetData("npc_pos", agora); System.AppDomain.CurrentDomain.SetData("npc_t", Time.time);
  return $"personagens {n} (perto da câmera {n - longe}): animator desligado {desl}, sem clipe {semClipe}, flutuando >8cm {flut}, enterrado {enterrado}, deslizando {desliz} | clipes: {string.Join(", ", clipes.OrderByDescending(k => k.Value).Take(12).Select(k => k.Key + "=" + k.Value))} | ex: {string.Join(" ; ", ex)}";
} }
