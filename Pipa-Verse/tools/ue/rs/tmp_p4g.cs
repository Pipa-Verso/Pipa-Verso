// 07/12/2026 (sessão 0f182f76): só leitura. Arrasto do pé de apoio das crianças da pipa pela LEI: apoiado = malha da sola a ≤ 15 mm do
// chão (PesNoChaoNpc.SolaAcimaDoChao); arrasto de um trecho apoiado = o MENOR deslocamento horizontal entre a ponta (osso dos dedos) e o
// tornozelo desde o 1º quadro apoiado (girar sobre a ponta ou o calcanhar não é arrasto; escorregar move os dois). Arg: "gravar" | "correr" | "ler".
using UnityEngine; using System.Linq; using System.Collections.Generic;
public static class Script { const string K = "npcs_passos3";
  class Reg { public string nome; public PipaVerse.Personagem p; public PipaVerse.Avatares.PesNoChaoNpc pes; public bool[] em = new bool[2]; public Vector3[] t0 = new Vector3[2], a0 = new Vector3[2]; public float[] pior = new float[2]; public float[] ti = new float[2]; public string[] onde = new string[2]; public int q; public float vel; }
  public static string Run() {
    string arg = "gravar";
    if (arg == "ler") { var f = System.AppDomain.CurrentDomain.GetData(K) as System.Func<string>; return f == null ? "nada" : f(); }
    var jog = PipaVerse.Jogador.Atual.transform.position;
    var lista = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None)
      .Where(p => p.name.StartsWith("Empinador_") && p.Animator != null && p.Animator.isHuman && p.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>() != null && (arg != "correr" || (p.ClipeReal ?? "").StartsWith("correr")))
      .OrderBy(p => (p.transform.position - jog).sqrMagnitude).Take(arg == "correr" ? 3 : 4).Select(p => new Reg { nome = p.name, p = p, pes = p.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>() }).ToList();
    if (lista.Count == 0) return "ninguém";
    System.Func<string> resumo = () => string.Join("\n", lista.Select(r => $"{r.nome} v {r.vel / Mathf.Max(1, r.q):F2} m/s | {r.q} quadros | arrasto no apoio: E {r.pior[0] * 100:F1} cm{(r.pior[0] > 0.022f ? " (" + r.onde[0] + ")" : "")}, D {r.pior[1] * 100:F1} cm{(r.pior[1] > 0.022f ? " (" + r.onde[1] + ")" : "")}"));
    System.AppDomain.CurrentDomain.SetData(K, resumo);
    float fim = Time.time + 2.2f; int ultQ = -1; var raizA = lista.ToDictionary(r => r, r => r.p.transform.position);
    UnityEngine.Events.UnityAction cb = null;
    cb = () => { if (Time.time > fim) { Application.onBeforeRender -= cb; return; } if (Time.frameCount == ultQ || Time.deltaTime <= 0f) return; ultQ = Time.frameCount;
      foreach (var r in lista) { if (r.p == null) continue; var an = r.p.Animator; var raiz = r.p.transform.position; var dr = raiz - raizA[r]; dr.y = 0; r.vel += dr.magnitude / Time.deltaTime; raizA[r] = raiz; r.q++;
        for (int k = 0; k < 2; k++) {
          var to = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes).position; var tz = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot).position;
          float s = r.pes.SolaAcimaDoChao(k); bool apoio = s != float.MaxValue && s <= 0.015f;
          if (!apoio) { r.em[k] = false; continue; }
          if (!r.em[k]) { r.em[k] = true; r.ti[k] = Time.time; r.t0[k] = to; r.a0[k] = tz; continue; }
          float dt2 = new Vector2(to.x - r.t0[k].x, to.z - r.t0[k].z).magnitude, da = new Vector2(tz.x - r.a0[k].x, tz.z - r.a0[k].z).magnitude, m = Mathf.Min(dt2, da);
          if (m > r.pior[k]) { r.pior[k] = m; r.onde[k] = $"{r.p.ClipeReal}, raiz {dr.magnitude / Time.deltaTime:F2} m/s, ponta {dt2 * 100:F1} tornozelo {da * 100:F1}, dt {Time.deltaTime * 1000:F0} ms, desde o apoio {Time.time - r.ti[k]:F2} s, travado {(k == 0 ? r.pes.TravadoE : r.pes.TravadoD)} ativo {r.pes.isActiveAndEnabled} travaQ {r.pes.TravaQuadros}"; } } } };
    Application.onBeforeRender += cb; return "gravando " + string.Join(", ", lista.Select(r => r.nome));
  } }
