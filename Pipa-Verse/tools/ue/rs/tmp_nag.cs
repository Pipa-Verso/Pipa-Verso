using UnityEngine; using System.Linq; using System.Collections.Generic;
public static class Script { const string K = "tmp_noar";
  public static string Run() { string arg = "gravar";
    if (arg == "ler") { var l = System.AppDomain.CurrentDomain.GetData(K) as List<string>; return l == null ? "nada" : l.Count + " quadros\n" + string.Join("\n", l.Take(40)); }
    var jog = PipaVerse.Jogador.Atual.transform.position;
    var ps = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).Where(p => p.name.StartsWith("Empinador_") && p.Animator && p.Animator.isHuman && (p.transform.position - jog).magnitude < 60f).ToList();
    var log = new List<string>(); System.AppDomain.CurrentDomain.SetData(K, log); var ant = ps.ToDictionary(p => p, p => p.transform.position); float t0 = Time.time; int ult = -1;
    int cP = 0, cJ = 0, cT = 0, cS = 0;
    UnityEngine.Events.UnityAction cb = null;
    cb = () => { if (Time.time - t0 > 12f) { Application.onBeforeRender -= cb; return; } if (Time.frameCount == ult || Time.deltaTime <= 0) return; ult = Time.frameCount;
      int dP = PipaVerse.Avatares.LimitePernasNpc.CorrecoesPelve - cP, dJ = PipaVerse.Avatares.LimitePernasNpc.CorrecoesJoelho - cJ, dT = PipaVerse.Avatares.LimitePernasNpc.CorrecoesTornozeloNpc - cT, dS = PipaVerse.Avatares.PesNoChaoNpc.SubidasFinais - cS;
      cP += dP; cJ += dJ; cT += dT; cS += dS;
      foreach (var p in ps) { if (!p) continue; var r = p.transform.position; var dr = r - ant[p]; dr.y = 0; ant[p] = r; float v = dr.magnitude / Time.deltaTime; if (v < 0.3f || v > 1.5f) continue;
        var pes = p.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>(); float s0 = pes.SolaAcimaDoChao(0), s1 = pes.SolaAcimaDoChao(1); if (s0 == float.MaxValue || s1 == float.MaxValue || Mathf.Min(s0, s1) <= 0.008f) continue;
        var st = p.Animator.GetCurrentAnimatorStateInfo(0); var an = p.Animator; float hy = an.GetBoneTransform(HumanBodyBones.Hips).position.y - r.y;
        float mE = pes.SolaMaisBaixa(0) - r.y, mD = pes.SolaMaisBaixa(1) - r.y;
        log.Add($"{p.name.Substring(10)} q{Time.frameCount} v={v:F2} {p.ClipeReal} fase={st.normalizedTime % 1f:F2} solaE={s0 * 1000:F0} solaD={s1 * 1000:F0}mm (faixa toda: E {mE * 1000:F0} D {mD * 1000:F0} acima da raiz) quadril={hy:F3} | limitador pelve/joelho/tz={dP}/{dJ}/{dT} subidas={dS} res={pes.Residuo * 1000:F0}"); } };
    Application.onBeforeRender += cb; return "gravando " + ps.Count; } }
