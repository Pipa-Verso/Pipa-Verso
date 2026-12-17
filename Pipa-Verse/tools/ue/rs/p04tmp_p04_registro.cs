// 25/11/2026 (P04 registro, ordem do coordenador 18:30): REGISTRO quadro a quadro, sem correção. sentarh9_banco 20 Morador da cidade 35 = "<tag> <seg> <nome1|nome2|...>".
// Por <seg> s, TODO quadro, para cada Personagem cujo nome contém um dos nomes: fase do assento (Morador.seatPhase), clipe, y da raiz visível,
// y do quadril (osso), y mínimo da malha do pé (a cada 3 quadros), velocidade do corpo, Animator.speed, AndarGenies (estado, peso),
// PesNoChaoNpc (ligado, elevacao, ElevacaoAplicada, ajuste, suspenso, alturaPelaMalha, correcaoMalha, SolaCalcado), Morador (seatOffset,
// elevSuave, subidaConferida), topo do assento (cadeira.topoAssento), ângulo da coxa E (com a vertical), chão sob o pé (todos os colisores do
// raio a partir do tornozelo: nome@y). Ordem de execução no quadro (DefaultExecutionOrder): Morador (Jogo.Update) -> Animator -> EspelhoHumanoide
// 10000 -> AndarGenies 10001 -> PesNoChaoNpc 10050 -> EmpinarComoJogador 19990 -> PoseCalculadaGenies 20000 (chama PesNoChaoNpc.AjustarDepoisDaPose).
// Grava medidas/reg_<tag>.csv.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Globalization; using System.Reflection;
public static class Script { const string ARG = "sentarh9_banco 20 Morador da cidade 35";
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs/medidas/";
  static readonly CultureInfo CI = CultureInfo.InvariantCulture; const BindingFlags B = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
  static List<PipaVerse.Personagem> alvos; static System.Text.StringBuilder sb; static double t0, dur; static string tag, id; static int quadro; static Mesh bake;
  static readonly Dictionary<Object, Vector3> antes = new Dictionary<Object, Vector3>();
  static object V(object o, string n) { if (o == null) return null; var t = o.GetType(); var f = t.GetField(n, B); if (f != null) return f.GetValue(o); var p = t.GetProperty(n, B); return p != null ? p.GetValue(o) : null; }
  static string S(object v) { if (v == null) return "-"; if (v is float x) return x.ToString("0.0000", CI); if (v is bool b) return b ? "1" : "0"; return v.ToString().Replace(';', ','); }
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var a = ARG.Split(' '); tag = a[0]; dur = double.Parse(a[1], CI); var nomes = string.Join(" ", a.Skip(2)).Split('|');
    alvos = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).Where(p => p != null && nomes.Any(n => n.Length > 0 && p.name.Contains(n))).Take(12).ToList();
    sb = new System.Text.StringBuilder("t;quadro;nome;fase;clipe;raiz_y;quadril_y;pe_malha_y;v_corpo;anim_speed;ag_estado;ag_peso;pes_on;elev;elev_aplic;ajuste;suspenso;malha;corr_malha;sola_calc;seat_offset;elev_suave;subida;topo_assento;coxaE_graus;chao;dist_cam\n");
    t0 = EditorApplication.timeSinceStartup; id = System.Guid.NewGuid().ToString(); SessionState.SetString("p04_reg", id); antes.Clear();
    EditorApplication.update -= Tick; EditorApplication.update += Tick;
    return $"registro {tag}: {alvos.Count} ({string.Join(", ", alvos.Select(x => x.name))}) por {dur:F0} s";
  }
  static void Tick() {
    if (SessionState.GetString("p04_reg", "") != id || !EditorApplication.isPlaying) { EditorApplication.update -= Tick; return; }
    if (Time.frameCount == quadro) return; quadro = Time.frameCount; float t = (float)(EditorApplication.timeSinceStartup - t0); if (bake == null) bake = new Mesh();
    foreach (var p in alvos) {
      if (p == null) continue;
      var mor = p.GetComponentInParent<PipaVerse.Morador>(); var pes = mor != null ? mor.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>() : p.GetComponentInParent<PipaVerse.Avatares.PesNoChaoNpc>();
      var an = (V(pes, "anim") as Animator) ?? p.Animator; if (an == null || an.avatar == null || !an.isHuman) continue;
      var ag = mor != null ? mor.GetComponent<PipaVerse.AndarGenies>() : null;
      var hips = an.GetBoneTransform(HumanBodyBones.Hips); var coxa = an.GetBoneTransform(HumanBodyBones.LeftUpperLeg); var joelho = an.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
      var pos = p.transform.position; float v = antes.TryGetValue(p, out var pa) ? new Vector2(pos.x - pa.x, pos.z - pa.z).magnitude / Mathf.Max(Time.deltaTime, 1e-4f) : 0f; antes[p] = pos;
      float pe = float.NaN; string chao = "";
      if (quadro % 3 == 0) {
        float menor = float.PositiveInfinity; Vector3 baixo = default;
        foreach (var r in an.GetComponentsInChildren<SkinnedMeshRenderer>(false)) {
          if (!r.enabled || r.sharedMesh == null) continue; BoneWeight[] bw = null; try { bw = r.sharedMesh.boneWeights; } catch { } var bs = r.bones; if (bw == null || bs == null) continue;
          var eh = bs.Select(b => b != null && (b.name.Contains("Foot") || b.name.Contains("Toe"))).ToArray(); if (!eh.Any(x => x)) continue;
          r.BakeMesh(bake, true); var mt = Matrix4x4.TRS(r.transform.position, r.transform.rotation, Vector3.one); var vs = bake.vertices;
          for (int i = 0; i < vs.Length && i < bw.Length; i++) if (bw[i].boneIndex0 < eh.Length && eh[bw[i].boneIndex0]) { var w = mt.MultiplyPoint3x4(vs[i]); if (w.y < menor) { menor = w.y; baixo = w; } }
        }
        if (!float.IsInfinity(menor)) { pe = menor; var pz = an.GetBoneTransform(HumanBodyBones.LeftFoot);
          foreach (var h in Physics.RaycastAll(new Vector3(baixo.x, (pz != null ? pz.position.y : menor) + 0.3f, baixo.z), Vector3.down, 3f, ~0, QueryTriggerInteraction.Ignore).OrderByDescending(h => h.point.y)) {
            if (h.collider.GetComponentInParent<PipaVerse.Personagem>() != null || (mor != null && h.collider.transform.IsChildOf(mor.transform))) continue;
            chao += h.collider.name + "[" + LayerMask.LayerToName(h.collider.gameObject.layer) + (((1 << h.collider.gameObject.layer) & PipaVerse.ChaoMundo.Mascara) != 0 ? ",chao" : "") + "]@" + h.point.y.ToString("0.000", CI) + " "; } }
      }
      object cad = null; var props = V(mor, "props") as System.Collections.IEnumerable; if (props != null) foreach (var o in props) if (S(V(o, "prop")) == "banquinho") { cad = o; break; }
      float cx = coxa != null && joelho != null ? Vector3.Angle(joelho.position - coxa.position, Vector3.down) : float.NaN;
      sb.Append(t.ToString("0.000", CI)).Append(';').Append(quadro).Append(';').Append(p.name.Replace(';', ',')).Append(';').Append(S(V(mor, "seatPhase"))).Append(';').Append(p.Animacao ?? "-").Append(';')
        .Append(an.transform.position.y.ToString("0.0000", CI)).Append(';').Append(hips != null ? hips.position.y.ToString("0.0000", CI) : "-").Append(';').Append(float.IsNaN(pe) ? "" : pe.ToString("0.0000", CI)).Append(';')
        .Append(v.ToString("0.000", CI)).Append(';').Append(an.speed.ToString("0.00", CI)).Append(';').Append(S(V(ag, "estadoAtual"))).Append(';').Append(S(V(ag, "peso"))).Append(';')
        .Append(pes != null ? S(pes.isActiveAndEnabled) : "-").Append(';').Append(S(V(pes, "elevacao"))).Append(';').Append(S(V(pes, "ElevacaoAplicada"))).Append(';').Append(S(V(pes, "ajuste"))).Append(';')
        .Append(S(V(pes, "suspenso"))).Append(';').Append(S(V(pes, "alturaPelaMalha"))).Append(';').Append(S(V(pes, "correcaoMalha"))).Append(';').Append(S(V(pes, "SolaCalcado"))).Append(';')
        .Append(S(V(mor, "seatOffset"))).Append(';').Append(S(V(mor, "elevSuave"))).Append(';').Append(S(V(mor, "subidaConferida"))).Append(';').Append(S(V(cad, "topoAssento"))).Append(';')
        .Append(float.IsNaN(cx) ? "" : cx.ToString("0.0", CI)).Append(';').Append(chao).Append(';').Append(Camera.main != null ? (Camera.main.transform.position - pos).magnitude.ToString("0.0", CI) : "-").Append('\n');
    }
    if ((EditorApplication.timeSinceStartup - t0) < dur) return;
    EditorApplication.update -= Tick; System.IO.File.WriteAllText(PASTA + "reg_" + tag + ".csv", sb.ToString());
  }
}
