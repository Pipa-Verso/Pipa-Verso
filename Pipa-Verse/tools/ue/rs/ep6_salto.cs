// 04/12/2026 (ep. 6): SÓ NO PLAY, só leitura. SALTO do medidor v2: Empinador_Caio (13 cm em idle_peso→andar_natural) e Pai no piquenique 3
// (5 cm em cadeira_levantar). 50 s: por quadro, pés no mundo e no referencial da raiz, raiz, clipe atual/anterior, pesos, fadeDur, tempo,
// modo/tocando do grafo, LOD, guarda, ECJ (pernas, peso), PersonagemMovel. Em cada passo de pé apoiado (o mais baixo) > 4 cm num quadro,
// grava ±6 quadros. → salto.txt
using System.Collections; using System.Collections.Generic; using System.Linq; using System.Reflection; using System.Text; using UnityEngine; using UnityEngine.Playables; using UnityEngine.Animations;
public static class Script {
  public static string Run() { if (!Application.isPlaying) return "fora"; Object.FindFirstObjectByType<PipaVerse.Jogo>().StartCoroutine(L()); return "50 s → salto.txt"; }
  static object F(object o, string n) { if (o == null) return null; var t = o.GetType(); while (t != null) { var f = t.GetField(n, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance); if (f != null) return f.GetValue(o); var pr = t.GetProperty(n, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance); if (pr != null) return pr.GetValue(o); t = t.BaseType; } return "?"; }
  struct Q { public int f; public float t; public Vector3 L, R, Ll, Rl, raiz; public string s; }
  static IEnumerator L() {
    var todos = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None);
    var ps = new[] { "Empinador_Caio", "Pai no piquenique 3" }.Select(n => todos.FirstOrDefault(p => p.name == n)).Where(p => p != null && p.Animator != null && p.Animator.isHuman).ToList();
    var lod = Object.FindFirstObjectByType<PipaVerse.LodPersonagens>(); var lista = F(lod, "anims") as IList;
    var reg = ps.ToDictionary(p => p, p => new List<Q>()); float t0 = Time.time; var sb = new StringBuilder();
    while (Time.time - t0 < 50f) { yield return new WaitForEndOfFrame();
      foreach (var p in ps) { if (p == null) continue; var L = p.Animator.GetBoneTransform(HumanBodyBones.LeftFoot); var R = p.Animator.GetBoneTransform(HumanBodyBones.RightFoot);
        var g = (PlayableGraph)F(p, "graph"); var mx = (AnimationMixerPlayable)F(p, "mixer"); bool ta = (bool)F(p, "temAnterior");
        string ant = ta ? ((AnimationClipPlayable)F(p, "anterior")).GetAnimationClip()?.name : "-";
        string ls = "-"; if (lista != null) foreach (var it in lista) if (F(it, "p") as PipaVerse.Personagem == p) ls = $"cada{F(it, "cada")} meu{F(it, "meu")}";
        var ecj = p.GetComponent<PipaVerse.EmpinarComoJogador>(); var mov = p.GetComponent<PipaVerse.Demo.PersonagemMovel>(); var m = p.GetComponent<PipaVerse.Morador>();
        reg[p].Add(new Q { f = Time.frameCount, t = Time.time, L = L.position, R = R.position, Ll = p.transform.InverseTransformPoint(L.position), Rl = p.transform.InverseTransformPoint(R.position), raiz = p.transform.position,
          s = $"clip={p.ClipeReal}({p.Animacao}) t={p.Tempo:0.000} ant={ant} w={(mx.IsValid() ? mx.GetInputWeight(0).ToString("0.00") + "/" + mx.GetInputWeight(1).ToString("0.00") : "-")} fade={F(p, "fadeDur")} modo={(g.IsValid() ? g.GetTimeUpdateMode().ToString() : "-")} toca={(g.IsValid() && g.IsPlaying())} lod[{ls}] guarda={p.PernasNaGuarda}"
            + (ecj != null ? $" ECJ pernas={F(ecj, "pernas")} peso={F(ecj, "peso")} clipe={F(ecj, "clipe")}" : "") + (mov != null ? $" movel andando={F(mov, "Andando")} pernasAnd={F(mov, "PernasAndando")} v={F(mov, "VelocidadeReal")}" : "") + (m != null ? $" fase={F(m, "seatPhase")} trocando={F(m, "trocando")} seatT={F(m, "seatT")}" : "") }); } }
    foreach (var p in ps) { var a = reg[p]; int n = 0; sb.AppendLine($"== {p.name}: {a.Count} quadros");
      for (int i = 1; i < a.Count && n < 6; i++) { bool esq = a[i - 1].L.y <= a[i - 1].R.y; var d0 = (esq ? a[i].L - a[i - 1].L : a[i].R - a[i - 1].R); d0.y = 0;
        if (d0.magnitude <= 0.04f) continue; var dr = a[i].raiz - a[i - 1].raiz; dr.y = 0; var dl = esq ? a[i].Ll - a[i - 1].Ll : a[i].Rl - a[i - 1].Rl; dl.y = 0;
        n++; sb.AppendLine($"  PASSO q{a[i].f} pé {(esq ? "E" : "D")} {d0.magnitude * 100f:0.0} cm num quadro (raiz {dr.magnitude * 100f:0.0} cm, pé no referencial {dl.magnitude * 100f:0.0} cm, dt {a[i].t - a[i - 1].t:0.000})");
        for (int k = Mathf.Max(0, i - 6); k < Mathf.Min(a.Count, i + 6); k++) { var x = a[k]; sb.AppendLine($"     q{x.f} L=({x.L.x:0.000},{x.L.y:0.000},{x.L.z:0.000}) R=({x.R.x:0.000},{x.R.y:0.000},{x.R.z:0.000}) Lloc=({x.Ll.x:0.000},{x.Ll.y:0.000},{x.Ll.z:0.000}) Rloc=({x.Rl.x:0.000},{x.Rl.y:0.000},{x.Rl.z:0.000}) raiz=({x.raiz.x:0.000},{x.raiz.z:0.000}) {x.s}"); } } }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/episodios/ep06_cena4/salto.txt", sb.ToString()); } }
