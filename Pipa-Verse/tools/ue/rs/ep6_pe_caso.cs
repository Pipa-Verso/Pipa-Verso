// 04/12/2026 (ep. 6, NPCs sem deslizar): SÓ NO PLAY, só leitura. Segue quadro a quadro (120 s) os 8 NPCs que o ep6_pe_apoio marcou e
// grava, por quadro: pés no mundo e no referencial da raiz, chão sob cada pé (raio), raiz, clipe atual/anterior, tempo, pesos do mixer,
// modo do grafo, fase da cadeira (Morador.seatPhase), rotaPropria, estado do RecolherNoite/AgendaNpc, PesNoChaoNpc (ajuste/elevação/
// suspenso/trava), LOD (cada/meu/maxDt). Depois acha as janelas de 0,25 s em que o pé de apoio anda > 0,25 m/s e grava ±0,5 s em volta.
// Também classifica os NPCs "ocultos" (sem malha visível). Grava pe_caso.txt e pe_ocultos.txt.
using System.Collections; using System.Collections.Generic; using System.Linq; using System.Reflection; using System.Text; using UnityEngine; using UnityEngine.Playables; using UnityEngine.Animations;
public static class Script {
  static readonly string[] ALVOS = { "Mãe no piquenique 3", "Mãe no piquenique 2", "Pai no piquenique 2", "Morador da cidade 31", "Morador da cidade 96", "Morador da cidade 94", "Morador da cidade 36", "Morador da cidade 92" };
  const float DUR = 120f; const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/episodios/ep06_cena4/";
  public static string Run() { if (!Application.isPlaying) return "fora do Play";
    Object.FindFirstObjectByType<PipaVerse.Jogo>().StartCoroutine(Medir()); return "seguindo 120 s → pe_caso.txt / pe_ocultos.txt"; }
  static Transform Osso(PipaVerse.Personagem p, HumanBodyBones b) { var a = p.Animator; return a != null && a.isHuman ? a.GetBoneTransform(b) : null; }
  struct Q { public float t; public int f; public Vector3 L, R, Ll, Rl, raiz; public float chL, chR; public string txt; }
  static float Chao(Vector3 p) { return Physics.Raycast(p + Vector3.up * 0.6f, Vector3.down, out var h, 2f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore) ? h.point.y : float.NaN; }
  static object F(object o, string n) { if (o == null) return null; var f = o.GetType().GetField(n, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance); return f != null ? f.GetValue(o) : null; }
  static object Pr(object o, string n) { if (o == null) return null; var f = o.GetType().GetProperty(n, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance); return f != null ? f.GetValue(o) : null; }
  static IEnumerator Medir() {
    var cam = Camera.main; var todos = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None);
    // ---------------- ocultos
    var oc = new StringBuilder(); var jog = PipaVerse.Jogador.Atual;
    oc.AppendLine($"câmeras ligadas: {string.Join(", ", Camera.allCameras.Select(c => $"{c.name}(prof {c.depth}, alvo {(c.targetTexture != null ? c.targetTexture.name : "tela")}, pos {c.transform.position:F0})"))}; Camera.main = {(cam != null ? cam.name : "null")}");
    var cats = new Dictionary<string, List<float>>(); int nOc = 0, nOcVis = 0;
    foreach (var p in todos) { if (!p.isActiveAndEnabled || (jog != null && p.gameObject == jog.gameObject) || p.name == "Jogador") continue; float d = (p.transform.position - cam.transform.position).magnitude; if (d >= 400f) continue;
      var smr = p.GetComponentsInChildren<SkinnedMeshRenderer>(true); if (smr.Any(r => r.enabled && r.gameObject.activeInHierarchy)) continue; nOc++;
      var rs = p.GetComponentsInChildren<Renderer>(false).Where(r => r.enabled && r.gameObject.activeInHierarchy).ToArray(); bool vis = rs.Any(r => r.isVisible); if (vis) nOcVis++;
      string c = smr.Length == 0 ? "sem SkinnedMeshRenderer nenhum" : smr.All(r => !r.gameObject.activeInHierarchy) ? "malhas em objeto desativado" : "malhas com renderer desligado";
      if (p.GetComponent("Recolhido") != null) c += " + Recolhido (RecolherNoite/ControleMorador)";
      var ag = p.GetComponent<PipaVerse.AgendaNpc>(); if (ag != null && ag.Escondido) c += " + AgendaNpc em casa";
      c += $" | outros renderers ligados {rs.Length}, algum isVisible={vis}";
      if (!cats.TryGetValue(c, out var l)) cats[c] = l = new List<float>(); l.Add(d); }
    oc.AppendLine($"ocultos (< 400 m, sem SkinnedMeshRenderer ligado e ativo): {nOc}; com algum renderer isVisible (qualquer câmera, inclusive sombra/cena): {nOcVis}");
    foreach (var kv in cats.OrderByDescending(k => k.Value.Count)) oc.AppendLine($"  {kv.Value.Count} × {kv.Key}: dist mín {kv.Value.Min():0} m, mediana {kv.Value.OrderBy(x => x).ElementAt(kv.Value.Count / 2):0} m, máx {kv.Value.Max():0} m");
    System.IO.File.WriteAllText(DIR + "pe_ocultos.txt", oc.ToString());
    // ---------------- seguir os alvos
    var ps = ALVOS.Select(n => todos.FirstOrDefault(p => p.name == n)).Where(p => p != null).ToList();
    var lod = Object.FindFirstObjectByType<PipaVerse.LodPersonagens>(); var lista = F(lod, "anims") as IList;
    var rec = Object.FindFirstObjectByType<PipaVerse.RecolherNoite>(); var parados = F(rec, "parados") as IList;
    var reg = ps.ToDictionary(p => p, p => new List<Q>()); float t0 = Time.time;
    var fMixer = typeof(PipaVerse.Personagem).GetField("mixer", BindingFlags.NonPublic | BindingFlags.Instance); var fAnt = typeof(PipaVerse.Personagem).GetField("anterior", BindingFlags.NonPublic | BindingFlags.Instance);
    var fTemAnt = typeof(PipaVerse.Personagem).GetField("temAnterior", BindingFlags.NonPublic | BindingFlags.Instance); var fG = typeof(PipaVerse.Personagem).GetField("graph", BindingFlags.NonPublic | BindingFlags.Instance);
    while (Time.time - t0 < DUR) { yield return new WaitForEndOfFrame();
      foreach (var p in ps) { if (p == null) continue; var L = Osso(p, HumanBodyBones.LeftFoot); var R = Osso(p, HumanBodyBones.RightFoot); if (L == null || R == null) continue;
        var m = p.GetComponent<PipaVerse.Morador>(); var pes = p.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>(); var ag = p.GetComponent<PipaVerse.AgendaNpc>();
        var mx = (AnimationMixerPlayable)fMixer.GetValue(p); var g = (PlayableGraph)fG.GetValue(p); bool ta = (bool)fTemAnt.GetValue(p);
        string ant = ta ? ((AnimationClipPlayable)fAnt.GetValue(p)).GetAnimationClip()?.name : "-";
        string w = mx.IsValid() ? $"{mx.GetInputWeight(0):0.00}/{mx.GetInputWeight(1):0.00}" : "-";
        string lodS = "-"; if (lista != null) foreach (var it in lista) if (F(it, "p") as PipaVerse.Personagem == p) { lodS = $"cada{F(it, "cada")} meu{((bool)F(it, "meu") ? 1 : 0)} maxDt{(float)F(it, "maxDt"):0.000}"; break; }
        string recS = "-"; if (parados != null) foreach (var it in parados) if (F(it, "go") as GameObject == p.gameObject) { recS = $"{F(it, "estado")} t{(float)F(it, "t"):0.00}"; break; }
        string pesS = pes == null ? "-" : $"aj{pes.Ajuste * 1000f:0}mm el{pes.ElevacaoAplicada * 1000f:0} susp{(pes.suspenso ? 1 : 0)} trava{(pes.TravadoE ? "E" : "")}{(pes.TravadoD ? "D" : "")} on{(pes.isActiveAndEnabled ? 1 : 0)}";
        string mS = m == null ? "-" : $"fase={F(m, "seatPhase") ?? "null"} rota={(m.rotaPropria ? 1 : 0)} espera={m.info?.espera}";
        reg[p].Add(new Q { t = Time.time, f = Time.frameCount, L = L.position, R = R.position, Ll = p.transform.InverseTransformPoint(L.position), Rl = p.transform.InverseTransformPoint(R.position), raiz = p.transform.position,
          chL = Chao(L.position), chR = Chao(R.position),
          txt = $"clip={p.ClipeReal}({p.Animacao}) t={p.Tempo:0.00} prog={p.Progresso:0.00} ant={ant} w={w} modo={(g.IsValid() ? g.GetTimeUpdateMode().ToString() : "-")} {mS} rec={recS} ag={(ag != null && ag.enabled ? ag.Descricao : "-")} pes[{pesS}] lod[{lodS}] dist={(p.transform.position - cam.transform.position).magnitude:0}" }); } }
    // ---------------- análise
    var sb = new StringBuilder(); sb.AppendLine($"{System.DateTime.Now:HH:mm:ss} seguidos {ps.Count} por {DUR:0} s. Critério A (o do ep6_pe_apoio): mesmo pé mais baixo na janela e a ≤ 3 cm da MENOR altura de pé da gravação inteira. Critério B: pé a ≤ 3 cm do CHÃO sob ele (raio) e mesmo pé mais baixo. v = deslocamento no plano / duração da janela (0,25 s).");
    foreach (var p in ps) { var a = reg[p]; if (a.Count < 20) { sb.AppendLine($"== {p.name}: poucas amostras ({a.Count})"); continue; }
      float minY = a.Min(x => Mathf.Min(x.L.y, x.R.y)); var trocas = new List<string>(); string ult = null;
      foreach (var x in a) { var c = x.txt.Substring(0, x.txt.IndexOf(" t=")); if (c != ult) { trocas.Add($"{x.t - t0:0.00}s {c}"); ult = c; } }
      sb.AppendLine($"== {p.name}: {a.Count} quadros; trocas de clipe: {string.Join(" | ", trocas.Take(30))}");
      var ruins = new List<(int i, int j, float v, bool A, bool B, bool esq)>(); int totA = 0, totB = 0;
      for (int i = 0; i < a.Count; i++) { int j = i; while (j < a.Count - 1 && a[j].t - a[i].t < 0.25f) j++; if (a[j].t - a[i].t < 0.2f) break;
        bool esq = a[i].L.y <= a[i].R.y, okA = true, okB = true;
        for (int k = i; k <= j; k++) { var f = esq ? a[k].L : a[k].R; var o = esq ? a[k].R : a[k].L; float ch = esq ? a[k].chL : a[k].chR; if (f.y > o.y) { okA = okB = false; break; } if (f.y - minY >= 0.03f) okA = false; if (float.IsNaN(ch) || f.y - ch > 0.13f) okB = false; }
        // B: osso do pé (tornozelo) a ≤ 13 cm do chão = sola a ≤ ~3 cm (tornozelo ~ 9–10 cm acima da sola)
        if (okA) totA++; if (okB) totB++; if (!okA && !okB) continue;
        var d = (esq ? a[j].L : a[j].R) - (esq ? a[i].L : a[i].R); d.y = 0; float v = d.magnitude / (a[j].t - a[i].t);
        if (v > 0.25f) ruins.Add((i, j, v, okA, okB, esq)); }
      sb.AppendLine($"   janelas de apoio A {totA}, B {totB}; acima de 0,25 m/s: A {ruins.Count(r => r.A)}, B {ruins.Count(r => r.B)}");
      // agrupa janelas seguidas em eventos; grava os 4 maiores com os quadros
      var eventos = new List<List<(int i, int j, float v, bool A, bool B, bool esq)>>();
      foreach (var r in ruins) { if (eventos.Count > 0 && r.i <= eventos.Last().Last().j + 2) eventos.Last().Add(r); else eventos.Add(new List<(int, int, float, bool, bool, bool)> { r }); }
      foreach (var ev in eventos.OrderByDescending(e => e.Max(r => r.v)).Take(4)) {
        int i0 = ev.First().i, j0 = ev.Last().j; float dur = a[j0].t - a[i0].t;
        var pe0 = ev[0].esq ? a[i0].L : a[i0].R; var pe1 = ev[0].esq ? a[j0].L : a[j0].R; var dd = pe1 - pe0; dd.y = 0; var dr = a[j0].raiz - a[i0].raiz; dr.y = 0;
        var dl = (ev[0].esq ? a[j0].Ll - a[i0].Ll : a[j0].Rl - a[i0].Rl); dl.y = 0;
        sb.AppendLine($"   EVENTO {a[i0].t - t0:0.00}…{a[j0].t - t0:0.00}s ({ev.Count} janelas, A {ev.Count(r => r.A)} B {ev.Count(r => r.B)}), pé {(ev[0].esq ? "E" : "D")}, vmax {ev.Max(r => r.v):0.00} m/s; pé andou {dd.magnitude * 100f:0.0} cm no mundo, raiz {dr.magnitude * 100f:0.0} cm, pé no referencial da raiz {dl.magnitude * 100f:0.0} cm em {dur:0.00} s");
        int k0 = 0; while (k0 < a.Count && a[k0].t < a[i0].t - 0.4f) k0++;
        for (int k = k0; k < a.Count && a[k].t <= a[j0].t + 0.4f; k++) { var x = a[k];
          sb.AppendLine($"     {x.t - t0:0.000} q{x.f} L({x.L.x:0.000},{x.L.y:0.000},{x.L.z:0.000})ch{x.chL:0.000} R({x.R.x:0.000},{x.R.y:0.000},{x.R.z:0.000})ch{x.chR:0.000} Lloc({x.Ll.x:0.000},{x.Ll.y:0.000},{x.Ll.z:0.000}) Rloc({x.Rl.x:0.000},{x.Rl.y:0.000},{x.Rl.z:0.000}) raiz({x.raiz.x:0.000},{x.raiz.y:0.000},{x.raiz.z:0.000}) {x.txt}"); } } }
    System.IO.File.WriteAllText(DIR + "pe_caso.txt", sb.ToString()); } }
