// 07/12/2026: só leitura. Crianças andando (andar_natural): velocidade da ponta do pé de apoio no mundo (sola ≤ 15 mm) ao longo da direção do corpo,
// velocidade do corpo, humanScale, lossyScale, pernas, anim.speed. Arg: gravar | ler
using UnityEngine; using System.Linq; using System.Collections.Generic;
public static class Script { const string K = "tmp_ritmo";
  public static string Run() { string arg = "gravar";
    if (arg == "ler") { var f = System.AppDomain.CurrentDomain.GetData(K) as System.Func<string>; return f == null ? "nada" : f(); }
    var jog = PipaVerse.Jogador.Atual.transform.position;
    var ps = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).Where(p => p.name.StartsWith("Empinador_") && p.Animator && p.Animator.isHuman && (p.transform.position - jog).magnitude < 60f).ToList();
    var soma = new Dictionary<string, float[]>(); var ant = ps.ToDictionary(p => p, p => p.transform.position); var antT = new Dictionary<string, Vector3>(); float t0 = Time.time; int ult = -1;
    UnityEngine.Events.UnityAction cb = null;
    cb = () => { if (Time.time - t0 > 12f) { Application.onBeforeRender -= cb; return; } if (Time.frameCount == ult || Time.deltaTime <= 0) return; ult = Time.frameCount;
      foreach (var p in ps) { if (!p) continue; var an = p.Animator; var pes = p.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>(); var raiz = p.transform.position; var dr = raiz - ant[p]; dr.y = 0; ant[p] = raiz; float v = dr.magnitude / Time.deltaTime;
        for (int k = 0; k < 2; k++) { string key = p.name + k; var to = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes).position; bool tinha = antT.TryGetValue(key, out var ta); antT[key] = to;
          if (p.ClipeReal != "andar_natural" || v < 0.3f || !tinha || pes == null) continue; float s = pes.SolaAcimaDoChao(k); if (s == float.MaxValue || s > 0.015f) continue;
          var dt2 = to - ta; dt2.y = 0; var fw = dr.sqrMagnitude > 1e-8f ? dr.normalized : p.transform.forward; float vt = Vector3.Dot(dt2, fw) / Time.deltaTime;
          if (!soma.TryGetValue(p.name, out var a)) soma[p.name] = a = new float[5]; a[0] += vt; a[1] += v; a[2] += an.speed; a[3]++; a[4] += dt2.magnitude / Time.deltaTime; } } };
    Application.onBeforeRender += cb;
    System.Func<string> res = () => string.Join("\n", soma.Where(x => x.Value[3] > 5).Select(x => { var p = ps.First(q => q && q.name == x.Key); var an = p.Animator; float pern = 0; for (int k = 0; k < 2; k++) { var c = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg); var j = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg); var f = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot); pern += (j.position - c.position).magnitude + (f.position - j.position).magnitude; } var n = x.Value[3];
      return $"{x.Key.Substring(10)}: corpo {x.Value[1] / n:F2} m/s | ponta no apoio (frente) {x.Value[0] / n:+0.00;-0.00} m/s, |vel| {x.Value[4] / n:F2} | anim.speed {x.Value[2] / n:F2} | humanScale {an.humanScale:F3} lossy {an.transform.lossyScale.y:F3} pernas {pern / 2:F3} | natural {p.VelocidadeNatural("andar_natural") ?? -1:F2} | {n} q"; }));
    System.AppDomain.CurrentDomain.SetData(K, res); return "gravando " + ps.Count; } }
