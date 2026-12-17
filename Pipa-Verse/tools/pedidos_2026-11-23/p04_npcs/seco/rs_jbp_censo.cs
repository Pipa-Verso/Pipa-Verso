// 26/11/2026 (ANDAR_NPCS): CENSO do pé de apoio pelo TORNOZELO NO CONTATO, de TODOS os personagens humanos que se deslocam a até 60 m do jogador
// (o jogador incluído, como referência). Só no Play de teste; não grava nada no jogo.
// x = "<tag> <segundos reais> [so=correr|so=andar]"
// Passo de jogo FIXO de 1/60 s (Time.captureFramerate = 60): é o passo em que o jogo move o jogador e os moradores (Jogo.cs:15) — com outro passo
// o corpo anda aos trancos em relação à animação e a medida mente (foi o erro das medidas a 1/80 e 1/240 s).
// Para cada personagem, pelo esqueleto que TEM MALHA (o visível; nos moradores não é o motor do Personagem):
//   contato = tornozelo a ≤ 15 mm da menor altura dele EM RELAÇÃO À RAIZ do corpo (acompanha rampa), por 3 quadros ou mais (2 correndo);
//   razão = menor velocidade horizontal do tornozelo dentro do contato (média de 2 quadros; 1 correndo) ÷ velocidade do corpo. 0 % = pé parado.
// Saída medidas/jbp_censo_<tag>.txt, uma linha por personagem com 3 contatos ou mais (do pior para o melhor):
//   nome;clipe real;contatos;razão % (mediana);corpo m/s;ritmo;distância à câmera m;na tela %;quadros;natural medida;escala
//   natural medida = no contato, velocidade horizontal do tornozelo RELATIVA AO QUADRIL ÷ ritmo do clipe ÷ escala (m/s do clipe com o corpo na escala 1)
// e medidas/jbp_piores.txt (os 3 piores acima de 10 %, somando os censos deste Play; o roteiro usa para as fotos).
using UnityEngine; using UnityEngine.Playables; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Globalization; using System.Reflection; using System.Text;
public static class Script { const string ARG = "x";
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs/medidas/";
  static readonly CultureInfo CI = CultureInfo.InvariantCulture; const BindingFlags NP = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;
  static readonly FieldInfo fReal = typeof(PipaVerse.Personagem).GetField("nomeReal", NP), fTem = typeof(PipaVerse.Personagem).GetField("temAtual", NP), fAtual = typeof(PipaVerse.Personagem).GetField("atual", NP);
  class P { public string nome; public PipaVerse.Personagem p; public Transform corpo, pe0, pe1, quadril; public float escala = 1f; public readonly List<Vector4> c = new List<Vector4>(), a0 = new List<Vector4>(), a1 = new List<Vector4>(); public readonly List<Vector2> r0 = new List<Vector2>(), r1 = new List<Vector2>();
    public readonly Dictionary<string, int> clipes = new Dictionary<string, int>(); public float ritmo, dist; public int nTela, nQ, nR; }
  static readonly Dictionary<int, P> ps = new Dictionary<int, P>(); static string tag, so, id; static double fim, proxBusca; static int ultimo; static PipaVerse.Jogador jog;
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var a = ARG.Split(' '); if (a.Length < 2) return "uso: <tag> <segundos> [so=correr|so=andar]"; tag = a[0]; float seg = float.Parse(a[1], CI); so = a.Where(x => x.StartsWith("so=")).Select(x => x.Substring(3)).FirstOrDefault();
    jog = PipaVerse.Jogador.Atual; if (jog == null || Camera.main == null) return "sem Jogador/câmera";
    ps.Clear(); ultimo = -1; proxBusca = 0; Time.captureFramerate = 60; fim = EditorApplication.timeSinceStartup + seg; System.IO.File.Delete(PASTA + "jbp_censo_" + tag + ".txt");
    id = System.Guid.NewGuid().ToString(); SessionState.SetString("jbp_censo", id); EditorApplication.update -= Tick; EditorApplication.update += Tick;
    return $"jbp_censo {tag}: {seg:F0} s, passo de 1/60 s{(so != null ? ", só " + so : "")}";
  }
  static Animator EsqueletoVisivel(PipaVerse.Personagem p) { var proprio = p.Animator; Animator melhor = null; int mais = 0;
    foreach (var c in p.GetComponentsInChildren<Animator>(true)) { if (c == null || !c.isHuman || !c.gameObject.activeInHierarchy) continue; int n = 0;
      foreach (var r in c.GetComponentsInChildren<SkinnedMeshRenderer>(false)) if (r != null && r.enabled && r.GetComponentInParent<Animator>() == c) n++;
      if (n > mais || (n == mais && n > 0 && c == proprio)) { mais = n; melhor = c; } }
    return melhor != null ? melhor : (proprio != null && proprio.isHuman ? proprio : null); }
  static Animator Visivel(PipaVerse.Personagem p) { return p.Animator == null ? null : EsqueletoVisivel(p); }
  static void Buscar() { var pj = jog.transform.position;
    foreach (var p in Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None)) { if (p == null || !p.isActiveAndEnabled || ps.ContainsKey(p.GetInstanceID())) continue;
      bool ehJog = p == jog.personagem; if (!ehJog && (p.transform.position - pj).sqrMagnitude > 60f * 60f) continue;
      var an = Visivel(p); if (an == null) continue; var e = an.GetBoneTransform(HumanBodyBones.LeftFoot); var d = an.GetBoneTransform(HumanBodyBones.RightFoot); if (e == null || d == null) continue;
      ps[p.GetInstanceID()] = new P { nome = ehJog ? "JOGADOR" : p.name.Replace(';', ','), p = p, corpo = ehJog ? jog.transform : p.transform, pe0 = e, pe1 = d, quadril = an.GetBoneTransform(HumanBodyBones.Hips), escala = p.Animator != null ? p.Animator.transform.lossyScale.y : 1f }; } }
  static string Real(PipaVerse.Personagem p) { try { return fReal.GetValue(p) as string ?? "-"; } catch { return "?"; } }
  static float Mediana(List<float> v) { if (v.Count == 0) return float.NaN; v.Sort(); return v[v.Count / 2]; }
  static void Tick() {
    if (SessionState.GetString("jbp_censo", "") != id || !EditorApplication.isPlaying) { Fim(); return; }
    if (Time.frameCount == ultimo) return; ultimo = Time.frameCount;
    if (EditorApplication.timeSinceStartup > fim) { Fim(); return; }
    if (EditorApplication.timeSinceStartup >= proxBusca) { proxBusca = EditorApplication.timeSinceStartup + 2.0; try { Buscar(); } catch { } }
    var cam = Camera.main; float t = Time.time;
    foreach (var q in ps.Values) { if (q.p == null || q.corpo == null || q.pe0 == null || q.pe1 == null || !q.p.gameObject.activeInHierarchy) continue;
      var c = q.corpo.position; var e = q.pe0.position; var d = q.pe1.position;
      q.c.Add(new Vector4(c.x, c.y, c.z, t)); q.a0.Add(new Vector4(e.x, e.y - c.y, e.z, t)); q.a1.Add(new Vector4(d.x, d.y - c.y, d.z, t)); q.nQ++;
      { var hq = q.quadril != null ? q.quadril.position : c; q.r0.Add(new Vector2(e.x - hq.x, e.z - hq.z)); q.r1.Add(new Vector2(d.x - hq.x, d.z - hq.z)); }
      string r = Real(q.p); q.clipes.TryGetValue(r, out var k); q.clipes[r] = k + 1;
      try { if ((bool)fTem.GetValue(q.p)) { q.ritmo += (float)((UnityEngine.Animations.AnimationClipPlayable)fAtual.GetValue(q.p)).GetSpeed(); q.nR++; } } catch { }
      if (cam != null) { q.dist = Vector3.Distance(cam.transform.position, c); var v = cam.WorldToViewportPoint(c + Vector3.up); if (v.z > 0f && v.x > 0f && v.x < 1f && v.y > 0f && v.y < 1f) q.nTela++; } }
  }
  static void Fim() { EditorApplication.update -= Tick; Time.captureFramerate = 0;
    var linhas = new List<(float r, string s, string nome)>();
    foreach (var q in ps.Values) { if (q.nQ < 30) continue; string clipe = q.clipes.OrderByDescending(x => x.Value).First().Key; bool correr = clipe == "correr";
      if (so == "correr" && !correr) continue; if (so == "andar" && !clipe.StartsWith("andar")) continue; if (so == null && !(correr || clipe.StartsWith("andar"))) continue;
      var vs = new List<float>(); for (int i = 1; i < q.c.Count; i++) { float dt = q.c[i].w - q.c[i - 1].w; if (dt > 1e-5f) { float v = new Vector2(q.c[i].x - q.c[i - 1].x, q.c[i].z - q.c[i - 1].z).magnitude / dt; if (v > 0.15f && v < 15f) vs.Add(v); } }
      if (vs.Count < 20) continue; float vc = Mediana(vs); int passo = correr ? 1 : 2, minQ = correr ? 2 : 3; var rz = new List<float>(); var nat = new List<float>(); float rit = q.nR > 0 ? q.ritmo / q.nR : -1f; int lado = 0;
      foreach (var h in new[] { q.a0, q.a1 }) { var rel = lado++ == 0 ? q.r0 : q.r1; float hmin = float.MaxValue; foreach (var x in h) if (x.y < hmin) hmin = x.y; int i0 = -1;
        for (int i = 0; i <= h.Count; i++) { bool no = i < h.Count && h[i].y <= hmin + 0.015f;
          if (no && i0 < 0) i0 = i; if (!no && i0 >= 0) { if (i - i0 >= minQ) { float min = float.MaxValue; for (int k = i0 + passo; k < i; k++) { float dt = h[k].w - h[k - passo].w; if (dt > 1e-5f) min = Mathf.Min(min, new Vector2(h[k].x - h[k - passo].x, h[k].z - h[k - passo].z).magnitude / dt); } if (min < float.MaxValue) rz.Add(min / vc);
            { float dtc = h[i - 1].w - h[i0].w; if (dtc > 1e-5f && rit > 0.05f && q.escala > 0.05f) nat.Add((rel[i - 1] - rel[i0]).magnitude / dtc / rit / q.escala); } } i0 = -1; } } }
      if (rz.Count < 3) continue; float r = Mediana(rz);
      linhas.Add((r, $"{q.nome};{clipe};{rz.Count};{(100f * r).ToString("F0", CI)};{vc.ToString("F2", CI)};{rit.ToString("F3", CI)};{q.dist.ToString("F0", CI)};{100 * q.nTela / Mathf.Max(1, q.nQ)};{q.nQ};{Mediana(nat).ToString("F3", CI)};{q.escala.ToString("F3", CI)}", q.nome)); }
    linhas.Sort((x, y) => y.r.CompareTo(x.r)); int acima = linhas.Count(x => x.r > 0.10f && x.nome != "JOGADOR");
    var sb = new StringBuilder($"CENSO {tag}: {linhas.Count} personagens com 3 contatos ou mais (de {ps.Count} vistos); acima de 10 %: {acima}\nnome;clipe real;contatos;razão %;corpo m/s;ritmo;distância à câmera m;na tela %;quadros;natural medida;escala\n");
    foreach (var l in linhas) sb.Append(l.s).Append('\n');
    System.IO.File.WriteAllText(PASTA + "jbp_censo_" + tag + ".txt", sb.ToString());
    // os 3 piores acima de 10 %, juntando com os censos anteriores deste Play ("razão;nome" por linha)
    try { string arq = PASTA + "jbp_piores.txt"; var todos = new Dictionary<string, float>();
      if (System.IO.File.Exists(arq)) foreach (var l in System.IO.File.ReadAllLines(arq)) { var kv = l.Split(new[] { ';' }, 2); if (kv.Length == 2 && float.TryParse(kv[0], NumberStyles.Float, CI, out var r0)) todos[kv[1]] = r0; }
      foreach (var l in linhas) if (l.nome != "JOGADOR" && l.r > 0.10f && !l.s.Contains(";correr;")) { if (!todos.TryGetValue(l.nome, out var r1) || l.r * 100f > r1) todos[l.nome] = l.r * 100f; }
      System.IO.File.WriteAllLines(arq, todos.OrderByDescending(x => x.Value).Take(3).Select(x => x.Value.ToString("F0", CI) + ";" + x.Key)); } catch { }
  }
}
