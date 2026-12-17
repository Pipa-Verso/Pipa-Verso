using UnityEngine; using System.Linq; using System.Collections.Generic;
public static class Script { const string K = "tmp_bio";
  public static string Run() {
    string arg = "@ARG@";
    if (arg == "ler") { var r = System.AppDomain.CurrentDomain.GetData(K) as int[]; var m = System.AppDomain.CurrentDomain.GetData(K + "m") as float[]; return r == null ? "nada" : $"quadros×pernas={r[0]} | joelho>140°: {r[1]} | joelho para trás (>5°): {r[2]} | tornozelo fora (−35…+20): {r[3]} | sola dentro do chão >1 mm: {r[4]} (pior {m[0] * 1000:F1} mm) | os dois pés >8 mm do chão: parado/andando (<1,5 m/s) {r[6]} de {r[0] / 2}, correndo {r[7]} | joelho p/ trás: " + string.Join("; ", (System.AppDomain.CurrentDomain.GetData(K + "n") as System.Collections.Generic.List<string>) ?? new System.Collections.Generic.List<string>()) + " | no ar por criança/anim: " + string.Join(", ", ((System.AppDomain.CurrentDomain.GetData(K + "c") as Dictionary<string,int>) ?? new Dictionary<string,int>()).OrderByDescending(x => x.Value).Take(10).Select(x => x.Key + " " + x.Value)); }
    var jog = PipaVerse.Jogador.Atual.transform.position;
    var ps = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).Where(x => x.name.StartsWith("Empinador_") && x.Animator && x.Animator.avatar && x.Animator.isHuman && (x.transform.position - jog).magnitude < 60f).ToList();
    var r2 = new int[8]; var ant = ps.ToDictionary(p => p, p => p.transform.position); var nomes = new System.Collections.Generic.List<string>(); System.AppDomain.CurrentDomain.SetData(K + "n", nomes); System.AppDomain.CurrentDomain.SetData(K + "c", null); var m2 = new float[1]; System.AppDomain.CurrentDomain.SetData(K, r2); System.AppDomain.CurrentDomain.SetData(K + "m", m2); float t0 = Time.time;
    UnityEngine.Events.UnityAction cb = null;
    cb = () => { if (Time.time - t0 > 15f) { Application.onBeforeRender -= cb; return; }
      foreach (var p in ps) { if (!p) continue; var dpos = p.transform.position - ant[p]; dpos.y = 0; float vv = Time.deltaTime > 0 ? dpos.magnitude / Time.deltaTime : 0; ant[p] = p.transform.position; var an = p.Animator; var pes = p.GetComponentInChildren<PipaVerse.Avatares.PesNoChaoNpc>() ?? p.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>(); if (!pes) continue;
        for (int k = 0; k < 2; k++) {
          var c = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg); var j = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
          var f = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot); var d = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes);
          r2[0]++;
          Vector3 coxa = j.position - c.position, canela = f.position - j.position; float ang = Vector3.Angle(coxa, canela);
          var dobra = canela - coxa.normalized * Vector3.Dot(coxa.normalized, canela); var lul = an.GetBoneTransform(HumanBodyBones.LeftUpperLeg).position; var rul = an.GetBoneTransform(HumanBodyBones.RightUpperLeg).position; var hf = Vector3.Cross(rul - lul, Vector3.up); hf -= coxa.normalized * Vector3.Dot(coxa.normalized, hf); bool frente = Vector3.Dot(dobra, hf) > 0.25f * dobra.magnitude * hf.magnitude;   // 07/12: frente anatômica da pelve (coxa E→D × vertical), no plano ⊥ à coxa
          if (!frente && ang > 140f) r2[1]++; if (frente && ang > 5f) { r2[2]++; if (nomes.Count < 6) nomes.Add($"{p.name.Substring(10)} {(k == 0 ? "E" : "D")} {ang:F0}° {p.ClipeReal} v={vv:F1}"); }
          float n = pes.NeutroTornozelo(k); if (d && !float.IsNaN(n)) { float rel = Vector3.Angle(canela, d.position - f.position) - n; if (rel > PipaVerse.Avatares.PesNoChaoNpc.TZ_CIMA + 1f || rel < PipaVerse.Avatares.PesNoChaoNpc.TZ_BAIXO - 1f) r2[3]++; }
          float s = pes.SolaAcimaDoChao(k); if (s != float.MaxValue) { if (s < -0.001f) { r2[4]++; m2[0] = Mathf.Min(m2[0], s); } }
        }
        float s0 = pes.SolaAcimaDoChao(0), s1 = pes.SolaAcimaDoChao(1); if (s0 != float.MaxValue && s1 != float.MaxValue && Mathf.Min(s0, s1) > 0.008f) { if (vv < 1.5f) { r2[6]++; var cl = p.ClipeReal ?? "?"; var dic = System.AppDomain.CurrentDomain.GetData(K + "c") as Dictionary<string,int>; if (dic == null) { dic = new Dictionary<string,int>(); System.AppDomain.CurrentDomain.SetData(K + "c", dic); } dic.TryGetValue(p.name.Substring(10) + "/" + cl, out int q); dic[p.name.Substring(10) + "/" + cl] = q + 1; } else r2[7]++; }
      } };
    Application.onBeforeRender += cb; return "conferindo " + ps.Count + " crianças 15 s";
  } }
