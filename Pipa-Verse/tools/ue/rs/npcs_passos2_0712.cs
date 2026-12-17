// 07/12/2026 (sessão 0f182f76): só leitura — grava, a cada quadro por ~2 s, os dois pés (osso LeftFoot/RightFoot) e a raiz de até 4 NPCs
// que estão andando a ≤60 m; "ler" devolve: alternância dos pés, deslize do pé de apoio (pé mais baixo, quadros em que fica parado) e passos/s × velocidade.
using UnityEngine; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  const string K = "npcs_passos2_0712";
  class Reg { public string nome; public Animator a; public List<(float t, Vector3 r, Vector3 e, Vector3 d)> q = new List<(float, Vector3, Vector3, Vector3)>(); }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    string arg = "@ARG@";
    if (arg == "gravar" || arg == "correr") {
      var jog = PipaVerse.Jogador.Atual.transform.position;
      var lista = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None)
        .Where(p => p.Animator != null && p.Animator.isHuman && p.transform != PipaVerse.Jogador.Atual.transform && p.Animacao != null && (arg == "correr" ? (p.name.StartsWith("Empinador_") && (p.Animacao.StartsWith("correr") || p.Animacao == "andar_jogador")) : (p.Animacao.StartsWith("andar") || p.Animacao.StartsWith("correr"))) && (p.transform.position - jog).magnitude < (arg == "correr" ? 150f : 60f))
        .OrderBy(p => (p.transform.position - jog).sqrMagnitude).Take(4).Select(p => new Reg { nome = p.name, a = p.Animator }).ToList();
      if (lista.Count == 0) return "ninguém andando a ≤60 m";
      float fim = Time.time + 2.2f; UnityEngine.Events.UnityAction cb = null;
      cb = () => {
        if (Time.time > fim) { Application.onBeforeRender -= cb; return; }
        foreach (var r in lista) { if (r.a == null) continue; var e = r.a.GetBoneTransform(HumanBodyBones.LeftFoot); var d = r.a.GetBoneTransform(HumanBodyBones.RightFoot); r.q.Add((Time.time, r.a.transform.position, e.position, d.position)); }
      };
      var dados = new List<object[]>(); var pers = new List<PipaVerse.Personagem>(); foreach (var r in lista) { dados.Add(new object[] { r.nome, new List<float[]>(), new List<string>() }); pers.Add(r.a.GetComponentInParent<PipaVerse.Personagem>()); }
      cb = () => {
        if (Time.time > fim) { Application.onBeforeRender -= cb; return; }
        for (int i = 0; i < lista.Count; i++) { var r = lista[i]; if (r.a == null) continue; var e = r.a.GetBoneTransform(HumanBodyBones.LeftFoot).position; var d = r.a.GetBoneTransform(HumanBodyBones.RightFoot).position; var o = r.a.transform.position;
          ((List<string>)dados[i][2]).Add(pers[i] ? pers[i].Animacao : "?"); ((List<float[]>)dados[i][1]).Add(new[] { Time.time, o.x, o.y, o.z, e.x, e.y, e.z, d.x, d.y, d.z }); }
      };
      Application.onBeforeRender += cb; System.AppDomain.CurrentDomain.SetData(K, dados);
      return "gravando " + string.Join(", ", lista.Select(x => x.nome));
    }
    var dd = System.AppDomain.CurrentDomain.GetData(K) as List<object[]>; if (dd == null) return "nada gravado";
    var anims = dd.Select(o => (List<string>)o[2]).ToList(); int ri = -1;
    var l = dd.Select(o => { var r = new Reg { nome = (string)o[0] }; foreach (var f in (List<float[]>)o[1]) r.q.Add((f[0], new Vector3(f[1], f[2], f[3]), new Vector3(f[4], f[5], f[6]), new Vector3(f[7], f[8], f[9]))); return r; }).ToList();
    var sb = new StringBuilder();
    foreach (var r in l) { ri++; var an = anims[ri];
      if (r.q.Count < 10) { sb.Append($"{r.nome}: só {r.q.Count} quadros\n"); continue; }
      float dur = r.q[r.q.Count - 1].t - r.q[0].t; float dist = Vector3.Distance(Flat(r.q[0].r), Flat(r.q[r.q.Count - 1].r)); float vel = dist / Mathf.Max(0.01f, dur);
      // apoio = pé mais baixo; troca de apoio = passo
      int trocas = 0; bool? apoioE = null; float pior = 0f; Vector3? ancora = null; bool? ancE = null;
      foreach (var x in r.q) {
        bool e = x.e.y < x.d.y; if (apoioE.HasValue && e != apoioE.Value) trocas++; apoioE = e;
        var pe = e ? x.e : x.d;
        if (ancE != e || ancora == null) { ancora = pe; ancE = e; }
        else { float s = Vector3.Distance(Flat(pe), Flat(ancora.Value)); pior = Mathf.Max(pior, s); }
      }
      float passosS = trocas / Mathf.Max(0.01f, dur);
      // deslize de verdade: para cada pé, trechos de quadros com o pé a até 2 cm da sua altura mínima (pé plantado); maior arrasto horizontal dentro de um trecho
      string det = "";
      float Arrasto(System.Func<(float t, Vector3 r, Vector3 e, Vector3 d), Vector3> pega, string lado) {
        float mn = r.q.Min(x => pega(x).y), m = 0f; Vector3? a0 = null; int i0 = 0, bi0 = 0, bi1 = 0;
        for (int i = 0; i < r.q.Count; i++) { var pe = pega(r.q[i]); if (pe.y <= mn + 0.02f) { if (a0 == null) { a0 = pe; i0 = i; } else { float s2 = Vector3.Distance(Flat(pe), Flat(a0.Value)); if (s2 > m) { m = s2; bi0 = i0; bi1 = i; } } } else a0 = null; }
        if (m > 0.05f) { float dt = r.q[bi1].t - r.q[bi0].t; float vr = Vector3.Distance(Flat(r.q[bi1].r), Flat(r.q[bi0].r)) / Mathf.Max(0.01f, dt);
          float giro = Vector3.Angle(Flat(r.q[Mathf.Min(bi1 + 1, r.q.Count - 1)].r - r.q[bi1].r), Flat(r.q[Mathf.Max(bi0, 1)].r - r.q[Mathf.Max(bi0 - 1, 0)].r));
          det += $"\n    {lado}: arrasto {m * 100:F1} cm em t={r.q[bi0].t - r.q[0].t:F2}–{r.q[bi1].t - r.q[0].t:F2} s, raiz {vr:F2} m/s, giro da raiz {giro:F0}°, anim {string.Join("/", an.Skip(bi0).Take(bi1 - bi0 + 1).Distinct())}"; }
        return m; }
      float arrE = Arrasto(x => x.e, "E"), arrD = Arrasto(x => x.d, "D");
      float alturaE = r.q.Max(x => x.e.y) - r.q.Min(x => x.e.y), alturaD = r.q.Max(x => x.d.y) - r.q.Min(x => x.d.y);
      sb.Append($"{r.nome}: {r.q.Count} quadros em {dur:F2} s | vel raiz {vel:F2} m/s | trocas de pé de apoio {trocas} ({passosS:F1} passos/s; passada {(passosS > 0 ? vel / passosS : 0):F2} m) | sobe-desce pé E {alturaE * 100:F0} cm, D {alturaD * 100:F0} cm | pé plantado arrasta: E {arrE * 100:F1} cm, D {arrD * 100:F1} cm\n"); sb.Append(det).Append('\n');
    }
    return sb.ToString();
  }
  static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
}
