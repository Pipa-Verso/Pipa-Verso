// 26/11/2026 (ANDAR_NPCS): CENSO LONGO do pé de apoio — SEGUE quem anda, pelo TORNOZELO NO CONTATO a 1/60 s. Só no Play de teste; não grava nada no jogo.
// x = "<tag> <segundos reais no total> [max=8] [cada=9] [min=3] [dist=8] [cam=0|1] [provoca=0|1] [so=<nome com ~ no lugar dos espaços>]"
//   max  = quantos NPCs da lista (os que andam a mais de 0,3 m/s a até 80 m, do mais perto ao mais longe); so= mede só esse NPC (o mais perto com o nome)
//   cada = segundos reais por NPC; min = contatos ANDANDO que bastam para passar ao próximo
//   dist = a quantos metros do NPC o jogador é posto UMA vez (8 m ASSUSTA o morador; 25 m ou mais não)
//   cam=1 = a CÂMERA do jogo segue o NPC de lado, a 6 m (o jogador fica parado longe; a pose todo quadro do LOD depende da câmera) — não mexe quando
//           há um marcador de foto (jbm_marcador) na cena
//   provoca=1 = para medir a FUGA: sempre que o NPC deixa de fugir por 0,7 s de jogo, o jogador é posto de novo a 6 m dele (até 6 vezes)
// v3 (08:05): FUGA = quadros em que NavegacaoNpc.fuga tem valor (lido por reflexão); sem navegação, o 1º 1,5 s depois do teleporte. Duas razões por
// NPC: ANDANDO (fora da fuga, depois de espera de 2,5 s do último teleporte) e FUGINDO. Razão = menor velocidade horizontal do tornozelo no contato ÷
// velocidade mediana do corpo NAQUELE estado. Esqueleto = o Animator dono direto de mais malhas ligadas. Ritmo = mediana só dos quadros andando.
// Saída medidas/jbs_censo_<tag>.txt:
//   nome;clipe mais frequente andando;contatos andando;razão % andando;corpo m/s andando;ritmo andando;quadros;contatos fugindo;razão % fugindo;corpo m/s fugindo;clipes na fuga;provocações
// e soma em medidas/jbp_piores.txt os piores ANDANDO acima de 10 % (para as fotos com vareta).
using UnityEngine; using UnityEngine.Playables; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Globalization; using System.Reflection; using System.Text;
public static class Script { const string ARG = "x";
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs/medidas/";
  static readonly CultureInfo CI = CultureInfo.InvariantCulture; const BindingFlags NP = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;
  static readonly FieldInfo fReal = typeof(PipaVerse.Personagem).GetField("nomeReal", NP), fTem = typeof(PipaVerse.Personagem).GetField("temAtual", NP), fAtual = typeof(PipaVerse.Personagem).GetField("atual", NP);
  static string tag, id, so; static double fimTudo, fimEste, tLista; static float cada, dist, tTp, tSemFuga; static int max, minC, ultimo, feitos, provocacoes; static bool cam, provoca; static PipaVerse.Jogador jog;
  static readonly List<PipaVerse.Personagem> fila = new List<PipaVerse.Personagem>(); static readonly Dictionary<int, Vector3> antes = new Dictionary<int, Vector3>();
  static PipaVerse.Personagem alvo; static Transform pe0, pe1; static Component nav; static FieldInfo fFuga;
  struct Q { public Vector3 c, e, d; public float t; public bool fuga, anda; }
  static readonly List<Q> qs = new List<Q>(); static readonly List<float> rits = new List<float>(); static readonly Dictionary<string, int> clAnda = new Dictionary<string, int>(), clFuga = new Dictionary<string, int>();
  static StringBuilder sb; static readonly List<(float r, string nome)> ruins = new List<(float, string)>();
  static string Real(PipaVerse.Personagem p) { try { return fReal.GetValue(p) as string ?? "-"; } catch { return "?"; } }
  static string Arg(string[] a, string k, string padrao) => a.Where(x => x.StartsWith(k + "=")).Select(x => x.Substring(k.Length + 1)).FirstOrDefault() ?? padrao;
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var a = ARG.Split(' '); if (a.Length < 2) return "uso: <tag> <segundos> [max=8] [cada=9] [min=3] [dist=8] [cam=1] [provoca=1] [so=nome~com~til]"; tag = a[0]; float seg = float.Parse(a[1], CI);
    max = int.Parse(Arg(a, "max", "8")); cada = float.Parse(Arg(a, "cada", "9"), CI); minC = int.Parse(Arg(a, "min", "3")); dist = float.Parse(Arg(a, "dist", "8"), CI); cam = Arg(a, "cam", "0") == "1"; provoca = Arg(a, "provoca", "0") == "1";
    so = a.Where(x => x.StartsWith("so=")).Select(x => x.Substring(3).Replace('~', ' ')).FirstOrDefault();
    jog = PipaVerse.Jogador.Atual; if (jog == null) return "sem Jogador";
    fila.Clear(); antes.Clear(); ruins.Clear(); alvo = null; feitos = 0; ultimo = -1;
    sb = new StringBuilder("nome;clipe mais frequente andando;contatos andando;razão % andando;corpo m/s andando;ritmo andando;quadros;contatos fugindo;razão % fugindo;corpo m/s fugindo;clipes na fuga;provocações\n");
    foreach (var p in Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None)) if (p != null && p != jog.personagem && p.isActiveAndEnabled) antes[p.GetInstanceID()] = p.transform.position;
    Time.captureFramerate = 60; tLista = EditorApplication.timeSinceStartup + 1.5; fimTudo = EditorApplication.timeSinceStartup + seg; System.IO.File.Delete(PASTA + "jbs_censo_" + tag + ".txt");
    id = System.Guid.NewGuid().ToString(); SessionState.SetString("jbs_censo", id); EditorApplication.update -= Tick; EditorApplication.update += Tick; Application.onBeforeRender -= Cam; if (cam) Application.onBeforeRender += Cam;
    return $"jbs_censo {tag}: {seg:F0} s, até {max} NPCs, {cada:F0} s cada, {minC} contatos, jogador a {dist:F0} m{(cam ? ", câmera seguindo" : "")}{(provoca ? ", provocando a fuga" : "")}{(so != null ? ", só " + so : "")}";
  }
  static Animator Visivel(PipaVerse.Personagem p) { var proprio = p.Animator; Animator melhor = null; int mais = 0;
    foreach (var c in p.GetComponentsInChildren<Animator>(true)) { if (c == null || !c.isHuman || !c.gameObject.activeInHierarchy) continue; int n = 0;
      foreach (var r in c.GetComponentsInChildren<SkinnedMeshRenderer>(false)) if (r != null && r.enabled && r.GetComponentInParent<Animator>() == c) n++;
      if (n > mais || (n == mais && n > 0 && c == proprio)) { mais = n; melhor = c; } }
    return melhor != null ? melhor : (proprio != null && proprio.isHuman ? proprio : null); }
  static void Cam() { var c = Camera.main; if (c == null || alvo == null || GameObject.Find("jbm_marcador") != null) return; var t = alvo.transform; var lado = Vector3.Cross(Vector3.up, t.forward); lado.y = 0f; if (lado.sqrMagnitude < 0.01f) lado = Vector3.right; lado.Normalize();
    var olho = t.position + Vector3.up * 0.9f; var p = olho + lado * 6f + Vector3.up * 0.3f; c.transform.SetPositionAndRotation(p, Quaternion.LookRotation(olho - p, Vector3.up)); }
  static void Listar() { var pj = jog.transform.position; var c = new List<(float d, PipaVerse.Personagem p)>();   // ~1,5 s reais a 1/60 s por quadro ≈ 0,5 s de jogo: quem anda a mais de 0,3 m/s andou mais de ~0,12 m
    foreach (var p in Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None)) { if (p == null || p == jog.personagem || !p.isActiveAndEnabled) continue; if (!antes.TryGetValue(p.GetInstanceID(), out var a0)) continue;
      var d = p.transform.position - a0; d.y = 0f; if (so != null) { if (!p.name.Contains(so)) continue; } else { if (d.magnitude < 0.12f) continue; if (!Real(p).StartsWith("andar")) continue; }
      float dj = (p.transform.position - pj).magnitude; if (dj > 80f) continue; c.Add((dj, p)); }
    c.Sort((x, y) => x.d.CompareTo(y.d)); fila.Clear(); foreach (var x in c.Take(so != null ? 1 : max)) fila.Add(x.p); sb.Insert(0, $"CENSO LONGO {tag}: {c.Count} {(so != null ? "com o nome \"" + so + "\"" : "andando")} a até 80 m; fila de {fila.Count}\n"); }
  static void PorJogador(float m) { var p = alvo.transform.position; var dir = jog.transform.position - p; dir.y = 0f; if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward; dir.Normalize(); try { jog.Teleportar(p + dir * m + Vector3.up * 0.3f); } catch { } tTp = Time.time; }
  static bool Proximo() { Fechar(); while (fila.Count > 0) { var p = fila[0]; fila.RemoveAt(0); if (p == null || !p.isActiveAndEnabled) continue; var an = Visivel(p); if (an == null) continue;
      pe0 = an.GetBoneTransform(HumanBodyBones.LeftFoot); pe1 = an.GetBoneTransform(HumanBodyBones.RightFoot); if (pe0 == null || pe1 == null) continue;
      alvo = p; qs.Clear(); rits.Clear(); clAnda.Clear(); clFuga.Clear(); provocacoes = 0; tSemFuga = Time.time; nav = null; fFuga = null;
      foreach (var mb in p.GetComponentsInParent<MonoBehaviour>(true).Concat(p.GetComponentsInChildren<MonoBehaviour>(true))) if (mb != null && mb.GetType().Name == "NavegacaoNpc") { nav = mb; fFuga = mb.GetType().GetField("fuga", NP); break; }
      PorJogador(dist); fimEste = EditorApplication.timeSinceStartup + cada; return true; }
    alvo = null; return false; }
  // razões dos contatos inteiramente dentro de um estado (fuga = true/false); o contato ainda aberto no fim não conta
  static List<float> Razoes(bool fuga, out float vc) { var vs = new List<float>(); for (int i = 1; i < qs.Count; i++) { if (qs[i].fuga != fuga || qs[i - 1].fuga != fuga || (!fuga && !qs[i].anda)) continue; float dt = qs[i].t - qs[i - 1].t; if (dt > 1e-5f) { var dd = qs[i].c - qs[i - 1].c; dd.y = 0f; float v = dd.magnitude / dt; if (v > 0.15f && v < 15f) vs.Add(v); } }
    vs.Sort(); vc = vs.Count > 0 ? vs[vs.Count / 2] : 0f; var rz = new List<float>(); if (vc < 0.2f) return rz;
    for (int lado = 0; lado < 2; lado++) { float hmin = float.MaxValue; foreach (var q in qs) { float h = (lado == 0 ? q.e.y : q.d.y) - q.c.y; if (h < hmin) hmin = h; } int i0 = -1;
      for (int i = 0; i < qs.Count; i++) { var q = qs[i]; bool vale = q.fuga == fuga && (fuga || q.anda); bool no = vale && (lado == 0 ? q.e.y : q.d.y) - q.c.y <= hmin + 0.015f;
        if (no && i0 < 0) i0 = i; if (!no && i0 >= 0) { if (i - i0 >= 3 && i0 > 0 && vale) { float min = float.MaxValue; for (int k = i0 + 2; k < i; k++) { float dt = qs[k].t - qs[k - 2].t; var a = lado == 0 ? qs[k].e : qs[k].d; var b = lado == 0 ? qs[k - 2].e : qs[k - 2].d; if (dt > 1e-5f) min = Mathf.Min(min, new Vector2(a.x - b.x, a.z - b.z).magnitude / dt); } if (min < float.MaxValue) rz.Add(min / vc); } i0 = -1; } } }
    return rz; }
  static string Mais(Dictionary<string, int> d) => d.Count > 0 ? d.OrderByDescending(x => x.Value).First().Key : "-";
  static void Fechar() { if (alvo == null) return; var ra = Razoes(false, out var va); var rf = Razoes(true, out var vf); ra.Sort(); rf.Sort(); rits.Sort(); string nome = alvo.name.Replace(';', ','); float rit = rits.Count > 0 ? rits[rits.Count / 2] : -1f; feitos++;
    sb.Append($"{nome};{Mais(clAnda)};{ra.Count};{(ra.Count > 0 ? (100f * ra[ra.Count / 2]).ToString("F0", CI) : "-")};{va.ToString("F2", CI)};{rit.ToString("F3", CI)};{qs.Count};{rf.Count};{(rf.Count > 0 ? (100f * rf[rf.Count / 2]).ToString("F0", CI) : "-")};{vf.ToString("F2", CI)};{string.Join(" ", clFuga.Select(x => x.Key + "×" + x.Value))};{provocacoes}\n");
    if (ra.Count >= 3 && ra[ra.Count / 2] > 0.10f) ruins.Add((ra[ra.Count / 2] * 100f, nome)); alvo = null; }
  static void Fim() { EditorApplication.update -= Tick; Application.onBeforeRender -= Cam; Time.captureFramerate = 0; Fechar(); if (sb == null) return;
    System.IO.File.WriteAllText(PASTA + "jbs_censo_" + tag + ".txt", sb.ToString() + $"medidos {feitos}; andando acima de 10 % (com 3 contatos): {ruins.Count}\n"); sb = null;
    try { string arq = PASTA + "jbp_piores.txt"; var todos = new Dictionary<string, float>();
      if (System.IO.File.Exists(arq)) foreach (var l in System.IO.File.ReadAllLines(arq)) { var kv = l.Split(new[] { ';' }, 2); if (kv.Length == 2 && float.TryParse(kv[0], NumberStyles.Float, CI, out var r0)) todos[kv[1]] = r0; }
      foreach (var x in ruins) if (!todos.TryGetValue(x.nome, out var r1) || x.r > r1) todos[x.nome] = x.r;
      System.IO.File.WriteAllLines(arq, todos.OrderByDescending(x => x.Value).Take(3).Select(x => x.Value.ToString("F0", CI) + ";" + x.Key)); } catch { } }
  static void Tick() {
    if (SessionState.GetString("jbs_censo", "") != id || !EditorApplication.isPlaying) { Fim(); return; }
    if (Time.frameCount == ultimo) return; ultimo = Time.frameCount; double agora = EditorApplication.timeSinceStartup;
    if (agora > fimTudo) { Fim(); return; }
    if (tLista > 0) { if (agora < tLista) return; tLista = -1; Listar(); if (!Proximo()) { Fim(); return; } return; }
    if (alvo == null || !alvo.isActiveAndEnabled) { if (!Proximo()) Fim(); return; }
    float t = Time.time; bool fuga = false; try { if (nav != null && fFuga != null) fuga = fFuga.GetValue(nav) != null; else fuga = t - tTp < 1.5f; } catch { }
    string rr = Real(alvo); bool anda = !fuga && t - tTp >= 2.5f && rr.StartsWith("andar");
    qs.Add(new Q { c = alvo.transform.position, e = pe0.position, d = pe1.position, t = t, fuga = fuga, anda = anda });
    if (fuga) { clFuga.TryGetValue(rr, out var k1); clFuga[rr] = k1 + 1; tSemFuga = t; } else if (anda) { clAnda.TryGetValue(rr, out var k2); clAnda[rr] = k2 + 1;
      try { if ((bool)fTem.GetValue(alvo)) rits.Add((float)((UnityEngine.Animations.AnimationClipPlayable)fAtual.GetValue(alvo)).GetSpeed()); } catch { } }
    if (provoca && !fuga && t - tSemFuga > 0.7f && provocacoes < 6) { provocacoes++; PorJogador(6f); tSemFuga = t; }
    bool basta = qs.Count > 60 && qs.Count % 30 == 0 && (provoca ? Razoes(true, out _).Count >= minC : Razoes(false, out _).Count >= minC);
    if (basta || agora > fimEste) { if (!Proximo()) Fim(); }
  }
}
