// Prova do item 12 (Play): para cada Morador, o avatar Genies visível: carregado?, ossos mexendo entre duas chamadas (animado),
// pé no chão (osso do pé mais baixo x chão), deslocamento x animação (andando com pose parada = deslizando "fantasma"), LOD.
using UnityEngine; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "não está em Play";
  var mem = System.AppDomain.CurrentDomain.GetData("npcv") as Dictionary<int, (Vector3 pos, Quaternion q1, Quaternion q2, float t)> ?? new Dictionary<int, (Vector3, Quaternion, Quaternion, float)>();
  var novo = new Dictionary<int, (Vector3, Quaternion, Quaternion, float)>();
  var ms = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None); var cam = Camera.main ? Camera.main.transform.position : Vector3.zero;
  var dist_ = new List<float>(); int n = 0, semAvatar = 0, parado = 0, fantasma = 0, flut = 0, enterr = 0, perto = 0, semEspelho = 0; var ex = new List<string>();
  foreach (var m in ms) { n++;
    var av = m.GetComponentInChildren<PipaVerse.Avatares.AvatarJogador>(true) ?? m.GetComponent<PipaVerse.Avatares.AvatarJogador>();
    bool longe = (m.transform.position - cam).magnitude > 60f; if (!longe) perto++;
    if (av == null || !av.Pronto || av.AnimatorVisivel == null) { if (!longe) { semAvatar++; if (ex.Count < 16) ex.Add($"{m.name}: sem avatar visível"); } continue; }
    if (av.Raiz.GetComponentsInChildren<Renderer>().All(r => !r.enabled)) continue;          // escondido pelo LOD (fora da tela): não aparece
    var an = av.AnimatorVisivel; var coxa = an.GetBoneTransform(HumanBodyBones.LeftUpperLeg); var braco = an.GetBoneTransform(HumanBodyBones.RightUpperArm); if (!coxa || !braco) continue;
    var esp = av.Raiz ? av.Raiz.GetComponent("EspelhoHumanoide") as Behaviour : null; if (esp && !esp.enabled && !longe) semEspelho++;
    int id = m.GetInstanceID(); var pos = m.transform.position; novo[id] = (pos, coxa.localRotation, braco.localRotation, Time.time);
    if (longe) continue;
    if (mem.TryGetValue(id, out var a)) { float dt = Time.time - a.t; float v = Vector3.Distance(new Vector3(a.pos.x, 0, a.pos.z), new Vector3(pos.x, 0, pos.z)) / Mathf.Max(dt, 1e-3f);
      float mex = Quaternion.Angle(a.q1, coxa.localRotation) + Quaternion.Angle(a.q2, braco.localRotation);
      if (mex < 0.3f) { parado++; if (v > 0.2f) { fantasma++; if (ex.Count < 16) ex.Add($"{m.name}: anda {v:F1} m/s com pose congelada"); } } }
    // pé
    var pes = new[] { an.GetBoneTransform(HumanBodyBones.LeftFoot), an.GetBoneTransform(HumanBodyBones.RightFoot), an.GetBoneTransform(HumanBodyBones.LeftToes), an.GetBoneTransform(HumanBodyBones.RightToes) }.Where(b => b).ToList();
    float pe = pes.Min(b => b.position.y); float chao = float.NaN;
    foreach (var h in Physics.RaycastAll(pes[0].position + Vector3.up * 1.2f, Vector3.down, 3f).OrderBy(h => h.distance)) { if (h.collider.transform.IsChildOf(m.transform) || h.collider.attachedRigidbody) continue; chao = h.point.y; break; }
    if (!float.IsNaN(chao)) { float d = pe - chao; dist_.Add(d); if (d > 0.06f && !m.NoBanco) { flut++; var pn = m.GetComponent("PesNoChaoNpc") as Behaviour; if (ex.Count < 16) ex.Add($"{m.name}: pé {d * 100:F0} cm acima do chão (PesNoChao {(pn ? pn.enabled.ToString() : "-")}, {(m.transform.position - cam).magnitude:F0} m, chão {chao:F2})"); } if (d < -0.04f) { enterr++; if (ex.Count < 16) ex.Add($"{m.name}: pé {-d * 100:F0} cm dentro do chão"); } }
  }
  System.AppDomain.CurrentDomain.SetData("npcv", novo);
  dist_.Sort(); string distr = dist_.Count > 0 ? $"pé-chão (cm) mín {dist_[0] * 100:F1} mediana {dist_[dist_.Count / 2] * 100:F1} máx {dist_[dist_.Count - 1] * 100:F1} (n {dist_.Count})" : "";
  return $"{distr} | moradores {n} (a < 60 m da câmera {perto}): sem avatar visível {semAvatar}, pose congelada {parado} (deslizando parado: {fantasma}), espelho desligado {semEspelho}, flutuando {flut}, enterrado {enterr} | {string.Join(" ; ", ex)}";
} }
