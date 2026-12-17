// 16/11/2026 (t02 — RODADA 15 = prova da rodada14 com o medidor corrigido: malha aberta pela face mais perto, pé de apoio fora de q26–q32
// (a pose aprovada não tem pé no chão ali), peça de roupa do vértice dentro, ossos do avatar e correção das mãos no log).
// Base: 15/11/2026 (t02 — RODADA 14, prova do MONTAR na BMX com o tênis). O Eduardo aprovou a pose_montar_bmx corrigida (rodada6_parado,
// ação montar_bmx_TENIS1311). Esta prova monta na BMX 2 vezes (Pedalar.MONTAR = "pose_montar_bmx") e mede QUADRO A QUADRO, durante
// todo o montar (fase Montando) e mais 20 quadros depois (saída para o parado), NA MALHA (BakeMesh, cada vértice no grupo do osso de
// maior peso):
//  - sola de cada tênis × chão real (Bicicleta.ChaoY, ignora a bike): nada dentro > 1 mm; o pé de apoio (o mais baixo) a ≤ 8 mm;
//  - cada grupo do corpo (pés, pernas, mãos, braços, tronco) × cada peça da BMX (Frameset, Seat, Pedal, Crankset, Grip, Bars...):
//    vértice DENTRO da malha da peça (paridade de 2 raios) com profundidade = distância à superfície; nada dentro > 1 mm;
//  - folgas: mão × manopla (lei ≤ 8 mm com o montar já no peso 1), pé × pedal, perna/pé × tubo (Frameset) e × selim (Seat);
//  - estalo: Δjoelho/Δcotovelo por quadro ≤ 20°; flexão do joelho ≤ 140° e do cotovelo ≤ 145° (Lei do Eduardo);
//  - 4 fotos na 1ª montagem (início, meio q10, perna por cima q21, fim), câmera do jogo de lado (CameraRig.retrato).
// Base: t02_prova13.cs (achar a bike, montar, sola × chão, câmera, relógio 1/60, devolver tudo no fim).
// Roda DENTRO de um Play já aberto (NOVO, depois do aplicar.sh: o JSON da pose só é lido no Play novo) com a cidade carregada.
// Não entra/sai do Play, não grava .cs, não troca o save. ~6 s de jogo (mais lento no relógio por causa das medições na malha).
// Resultado: tools/agentes_12-11/t02_manobras_bike1/rodada15_montar/play_montar_pronto.txt (+ play_montar.txt quadro a quadro, fotos/).
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection; using System.Collections.Generic;
using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel;
public static class Script {
  const string D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t02_manobras_bike1/rodada15_montar/";
  const string ACAO_APROVADA = "montar_bmx_TENIS1311";
  static readonly Vector3 PONTO = new Vector3(770.75f, 0.50f, 38.08f); static readonly Vector3 DIR = new Vector3(0.92f, 0f, -0.38f);
  const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
  const int MONTAGENS = 2, QUADROS_DEPOIS = 20;
  const float LIM_DENTRO = 1f, LIM_APOIO = 8f, LIM_MAO = 8f, LIM_DELTA = 20f, LIM_JOELHO = 140f, LIM_COTOVELO = 145f;
  static readonly string[] GRUPO = { "tronco", "péE", "péD", "pernaE", "pernaD", "mãoE", "mãoD", "braçoE", "braçoD" };

  static int fase, montagem, tentativas, ultQuadro, qDepois, fotos, pulos; static float tF0, tFim;
  static int[] quadrosMont = new int[MONTAGENS];
  static System.Text.StringBuilder log = new System.Text.StringBuilder();
  static PipaVerse.Bicicleta bk; static Vector3 bkPos0; static float bkYaw0, ruaYaw; static Vector3 ruaP, camAlvo, camFrente;
  static bool temAnt; static float[] angAnt = new float[4];
  // resultados (todas as montagens)
  static float semApoioMax, solaMin, apoioMax, dentroMax, deltaMax, joelhoMax, cotoveloMax, maoFolgaMax, maoFolgaMin, pePedalMin, tuboMin, selimMin, tornMin, tornMax;
  static string solaOnde, apoioOnde, dentroOnde, deltaOnde, joelhoOnde, cotoveloOnde, maoOnde;
  static List<string> falhas = new List<string>(); static string acaoJson; static float corrMaoMax, corrMaoGMax; static bool ossosLogados;
  static string Ossos(Animator an) {
    (HumanBodyBones a, HumanBodyBones b, float r)[] L = { (HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, 206.5f), (HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, 202.0f),
      (HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, 206.5f), (HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, 202.0f), (HumanBodyBones.LeftShoulder, HumanBodyBones.LeftUpperArm, 123.3f),
      (HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, 358.3f), (HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, 309.5f) };
    return string.Join(", ", L.Select(x => { var ta = an.GetBoneTransform(x.a); var tb = an.GetBoneTransform(x.b); return ta && tb ? $"{x.a}→{x.b} {(ta.position - tb.position).magnitude * 1000f:F1}/{x.r:F1}" : $"{x.a} ?"; }));
  }

  static PipaVerse.CameraRig Rig() { var jg = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var f = typeof(PipaVerse.Jogo).GetField("rig", BF); return jg == null || f == null ? null : f.GetValue(jg) as PipaVerse.CameraRig; }
  static void CamLado() { var rg = Rig(); if (rg == null) return; rg.primeiraPessoa = false; rg.retrato = (camAlvo, camFrente, 3.0f); }

  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    Application.runInBackground = true; log.Clear(); falhas.Clear();
    corrMaoMax = 0f; corrMaoGMax = 0f; ossosLogados = false; fase = 0; montagem = 0; tentativas = 0; ultQuadro = -1; qDepois = 0; fotos = 0; pulos = 0; temAnt = false;
    for (int i = 0; i < MONTAGENS; i++) quadrosMont[i] = 0;
    semApoioMax = -9999f; solaMin = 9999f; apoioMax = -9999f; dentroMax = 0f; deltaMax = 0f; joelhoMax = 0f; cotoveloMax = 0f; maoFolgaMax = 0f; maoFolgaMin = 9999f;
    pePedalMin = 9999f; tuboMin = 9999f; selimMin = 9999f; tornMin = 999f; tornMax = -999f;
    solaOnde = apoioOnde = dentroOnde = deltaOnde = joelhoOnde = cotoveloOnde = maoOnde = "-";
    gruposSmr.Clear(); mapaOsso = null; pecas = null; bkPecas = null; bk = null;
    var ta = Resources.Load<TextAsset>("pose_montar_bmx");
    acaoJson = ta == null ? "(sem arquivo)" : (System.Text.RegularExpressions.Regex.Match(ta.text.Substring(0, Mathf.Min(200, ta.text.Length)), "\"acao\"\\s*:\\s*\"([^\"]+)\"").Groups[1].Value);
    System.IO.Directory.CreateDirectory(D + "fotos");
    if (System.IO.File.Exists(D + "play_montar_pronto.txt")) System.IO.File.Delete(D + "play_montar_pronto.txt");
    if (typeof(PipaVerse.Pedalar).GetProperty("CorrecaoMaoMm") == null) { Fim("PROVA INVÁLIDA: o Pedalar.cs deste Play não tem a rodada15 (aplicar.sh + Play NOVO)"); return "INVÁLIDA: sem rodada15"; }
    if (acaoJson != ACAO_APROVADA) { Fim($"PROVA INVÁLIDA: Resources/pose_montar_bmx.json é \"{acaoJson}\", não a {ACAO_APROVADA} aprovada (rodar o aplicar.sh e abrir um Play NOVO)"); return "INVÁLIDA: JSON " + acaoJson; }
    Time.captureDeltaTime = 1f / 60f;
    EditorApplication.update -= Tick; EditorApplication.update += Tick;
    InputSystem.onBeforeUpdate -= B; InputSystem.onBeforeUpdate += B;
    return "t02 prova do MONTAR iniciada (2 montagens; relógio 1/60) → " + D + "play_montar_pronto.txt";
  }
  /// <summary>Teclado neutro (nenhuma tecla) enquanto a prova roda: nada do teclado real interfere no montar.</summary>
  static void B() {
    var kb = Keyboard.current; if (kb == null) return;
    if (!Application.isPlaying) { InputSystem.onBeforeUpdate -= B; return; }
    if (InputState.currentUpdateType == InputUpdateType.Dynamic) InputState.Change(kb, new KeyboardState(), InputUpdateType.Dynamic);
  }
  static object FO(object o, string n) { var f = o.GetType().GetField(n, BF); return f == null ? null : f.GetValue(o); }
  static float Ang(Transform a, Transform b, Transform c) => (a && b && c) ? Vector3.Angle(a.position - b.position, c.position - b.position) : -1;
  static void FecharFala() {
    var dl = Object.FindFirstObjectByType<PipaVerse.Demo.Dialogo>();
    if (dl != null && dl.Ativo) { dl.Cancelar(); log.AppendLine($"  [fala aberta fechada (Dialogo.Cancelar) em q{Time.frameCount}]"); }
  }
  static void Falha(string s) { if (falhas.Count < 40) falhas.Add(s); }

  // ---------- grupos do corpo (osso de maior peso de cada vértice) ----------
  static Dictionary<Transform, int> mapaOsso; static readonly Dictionary<SkinnedMeshRenderer, int[]> gruposSmr = new Dictionary<SkinnedMeshRenderer, int[]>();
  static int GrupoH(HumanBodyBones h) {
    string n = h.ToString(); bool L = n.StartsWith("Left"), R = n.StartsWith("Right");
    if (!L && !R) return 0;
    if (n.Contains("Foot") || n.Contains("Toes")) return L ? 1 : 2;
    if (n.Contains("Leg")) return L ? 3 : 4;
    if (n.Contains("Hand") || n.Contains("Thumb") || n.Contains("Index") || n.Contains("Middle") || n.Contains("Ring") || n.Contains("Little")) return L ? 5 : 6;
    if (n.Contains("Arm")) return L ? 7 : 8;
    return 0;   // ombro, olho
  }
  static void MapaOssos(Animator an) {
    mapaOsso = new Dictionary<Transform, int>();
    foreach (HumanBodyBones h in System.Enum.GetValues(typeof(HumanBodyBones))) {
      if (h == HumanBodyBones.LastBone) continue;
      var t = an.GetBoneTransform(h); if (t != null) mapaOsso[t] = GrupoH(h);
    }
  }
  static int GrupoT(Transform t) { for (var x = t; x != null; x = x.parent) if (mapaOsso.TryGetValue(x, out int g)) return g; return 0; }
  static int[] GruposDe(SkinnedMeshRenderer r) {
    if (gruposSmr.TryGetValue(r, out var a)) return a;
    var m = r.sharedMesh; var bones = r.bones; a = new int[m.vertexCount];
    var gb = bones.Select(b => b != null ? GrupoT(b) : 0).ToArray();
    BoneWeight[] bw = null; try { bw = m.boneWeights; } catch { }
    if (bw != null && bw.Length == a.Length) { for (int i = 0; i < a.Length; i++) { int bi = bw[i].boneIndex0; a[i] = bi >= 0 && bi < gb.Length ? gb[bi] : 0; } }
    else { int g = GrupoT(r.rootBone != null ? r.rootBone : r.transform); for (int i = 0; i < a.Length; i++) a[i] = g; }
    gruposSmr[r] = a; return a;
  }
  static Mesh assada; static readonly List<Vector3>[] corpo = Enumerable.Range(0, 9).Select(_ => new List<Vector3>(20000)).ToArray();
  static readonly List<int>[] corpoSmr = Enumerable.Range(0, 9).Select(_ => new List<int>(20000)).ToArray(); static readonly List<string> smrNomes = new List<string>();
  /// <summary>Malha assada do avatar neste quadro, em coordenadas relativas a <paramref name="O"/> (precisão de float longe da origem).</summary>
  static void AssarCorpo(Animator an, Vector3 O) {
    if (mapaOsso == null) MapaOssos(an);
    if (assada == null) assada = new Mesh();
    foreach (var l in corpo) l.Clear(); foreach (var l in corpoSmr) l.Clear(); smrNomes.Clear();
    foreach (var smr in an.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r.enabled && r.gameObject.activeInHierarchy && r.sharedMesh != null)) {
      var g = GruposDe(smr); smr.BakeMesh(assada, true); var vs = assada.vertices; if (vs.Length != g.Length) continue;
      var tr = smr.transform; Vector3 p0 = tr.position - O; var rot = tr.rotation; int si = smrNomes.Count; smrNomes.Add(smr.name);
      for (int i = 0; i < vs.Length; i++) { corpo[g[i]].Add(p0 + rot * vs[i]); corpoSmr[g[i]].Add(si); }
    }
  }

  // ---------- peças da BMX (malha de verdade, no mundo, relativas a O) ----------
  class Peca { public string nome; public Transform t; public Vector3[] lv, w, tmn, tmx, ln, fn; public int[] tri; public Vector3 mn, mx; public bool aberta; public int borda; }
  /// <summary>Arestas com uma face só (vértices soldados pela posição): malha aberta = paridade de raios não serve.</summary>
  static int Borda(Vector3[] v, int[] tri) {
    var id = new Dictionary<Vector3Int, int>(); var m = new int[v.Length];
    for (int i = 0; i < v.Length; i++) { var k = new Vector3Int(Mathf.RoundToInt(v[i].x * 1e5f), Mathf.RoundToInt(v[i].y * 1e5f), Mathf.RoundToInt(v[i].z * 1e5f)); if (!id.TryGetValue(k, out int x)) { x = id.Count; id[k] = x; } m[i] = x; }
    var e = new Dictionary<long, int>();
    for (int t = 0; t < tri.Length; t += 3) for (int s = 0; s < 3; s++) { int a = m[tri[t + s]], b = m[tri[t + (s + 1) % 3]]; if (a == b) continue; long k = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a; e[k] = e.TryGetValue(k, out int c) ? c + 1 : 1; }
    return e.Values.Count(c => c == 1);
  }
  static List<Peca> pecas; static PipaVerse.Bicicleta bkPecas;
  static void Pecas(PipaVerse.Bicicleta b) {
    if (pecas != null && bkPecas == b) return;
    pecas = new List<Peca>(); bkPecas = b;
    foreach (var mf in b.GetComponentsInChildren<MeshFilter>(true)) {
      var r = mf.GetComponent<Renderer>(); if (mf.sharedMesh == null || r == null || !r.enabled || !mf.gameObject.activeInHierarchy) continue;
      try {
        var p = new Peca { nome = mf.name, t = mf.transform, lv = mf.sharedMesh.vertices, tri = mf.sharedMesh.triangles, ln = mf.sharedMesh.normals };
        p.borda = Borda(p.lv, p.tri); p.aberta = p.borda > 0; p.fn = new Vector3[p.tri.Length / 3];
        p.w = new Vector3[p.lv.Length]; p.tmn = new Vector3[p.tri.Length / 3]; p.tmx = new Vector3[p.tri.Length / 3]; pecas.Add(p);
      } catch (System.Exception e) { log.AppendLine($"!! peça {mf.name}: malha sem leitura ({e.Message})"); Falha($"peça {mf.name} sem leitura da malha"); }
    }
    log.AppendLine($"peças da BMX ({pecas.Count}): " + string.Join(", ", pecas.Select(p => $"{p.nome}[{p.tri.Length / 3} tri{(p.aberta ? $", ABERTA {p.borda} bordas: dentro pela face mais perto" : "")}]")));
  }
  static void Atualizar(Peca p, Vector3 O) {
    var M = p.t.localToWorldMatrix; var IT = M.inverse.transpose; Vector3 mn = Vector3.one * 1e9f, mx = -mn;
    for (int i = 0; i < p.lv.Length; i++) { var w = M.MultiplyPoint3x4(p.lv[i]) - O; p.w[i] = w; mn = Vector3.Min(mn, w); mx = Vector3.Max(mx, w); }
    p.mn = mn; p.mx = mx;
    for (int t = 0, k = 0; t < p.tri.Length; t += 3, k++) {
      Vector3 a = p.w[p.tri[t]], b = p.w[p.tri[t + 1]], c = p.w[p.tri[t + 2]];
      p.tmn[k] = Vector3.Min(a, Vector3.Min(b, c)); p.tmx[k] = Vector3.Max(a, Vector3.Max(b, c));
      if (p.aberta) {   // normal da face, virada para o lado das normais dos vértices (vale com escala negativa)
        var nf = Vector3.Cross(b - a, c - a); var nv = Vector3.zero;
        if (p.ln != null && p.ln.Length == p.lv.Length) nv = IT.MultiplyVector(p.ln[p.tri[t]] + p.ln[p.tri[t + 1]] + p.ln[p.tri[t + 2]]);
        if (nv.sqrMagnitude > 1e-12f && Vector3.Dot(nf, nv) < 0f) nf = -nf; p.fn[k] = nf.normalized;
      }
    }
  }
  /// <summary>Malha aberta: dentro = atrás da face mais perto (até 6 cm); empate (aresta/vértice) = a face mais de frente para o ponto.</summary>
  static bool DentroAssinado(Peca p, Vector3 q, out float prof) {
    float m2 = 0.06f * 0.06f; int melhor = -1; float melhorCos = 0f; prof = 0f;
    for (int t = 0, k = 0; t < p.tri.Length; t += 3, k++) {
      Vector3 mn = p.tmn[k], mx = p.tmx[k];
      float dx = Mathf.Max(0f, Mathf.Max(mn.x - q.x, q.x - mx.x)), dy = Mathf.Max(0f, Mathf.Max(mn.y - q.y, q.y - mx.y)), dz = Mathf.Max(0f, Mathf.Max(mn.z - q.z, q.z - mx.z));
      if (dx * dx + dy * dy + dz * dz > m2 + 1e-9f) continue;
      var c = Perto(q, p.w[p.tri[t]], p.w[p.tri[t + 1]], p.w[p.tri[t + 2]]); var v = q - c; float d2 = v.sqrMagnitude;
      float cs = d2 > 1e-14f ? Vector3.Dot(v, p.fn[k]) / Mathf.Sqrt(d2) : 0f;
      bool maisPerto = d2 < m2 - 1e-9f, empate = !maisPerto && d2 <= m2 + 1e-9f && Mathf.Abs(cs) > Mathf.Abs(melhorCos);
      if (maisPerto || empate) { if (maisPerto) m2 = d2; melhor = k; melhorCos = cs; }
    }
    if (melhor < 0 || melhorCos >= 0f) return false;
    prof = Mathf.Sqrt(m2); return true;
  }
  static bool NaCaixa(Peca p, Vector3 q, float m) => q.x >= p.mn.x - m && q.x <= p.mx.x + m && q.y >= p.mn.y - m && q.y <= p.mx.y + m && q.z >= p.mn.z - m && q.z <= p.mx.z + m;
  static bool Bary2(float ax, float ay, float bx, float by, float cx, float cy, float px, float py, out float u, out float v, out float w) {
    u = v = w = 0f; float d = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy); if (Mathf.Abs(d) < 1e-14f) return false;
    u = ((by - cy) * (px - cx) + (cx - bx) * (py - cy)) / d; v = ((cy - ay) * (px - cx) + (ax - cx) * (py - cy)) / d; w = 1f - u - v;
    return u >= 0f && v >= 0f && w >= 0f;
  }
  /// <summary>Vértice dentro da malha da peça: paridade ímpar nos DOIS raios (+X e +Y), ponto levemente deslocado (sem cair em aresta).</summary>
  static bool Dentro(Peca p, Vector3 q) {
    q += new Vector3(1.37e-5f, 0.91e-5f, 1.13e-5f);
    int nx = 0, ny = 0;
    for (int t = 0, k = 0; t < p.tri.Length; t += 3, k++) {
      Vector3 mn = p.tmn[k], mx = p.tmx[k];
      bool rx = q.y >= mn.y && q.y <= mx.y && q.z >= mn.z && q.z <= mx.z && mx.x >= q.x;
      bool ry = q.x >= mn.x && q.x <= mx.x && q.z >= mn.z && q.z <= mx.z && mx.y >= q.y;
      if (!rx && !ry) continue;
      Vector3 a = p.w[p.tri[t]], b = p.w[p.tri[t + 1]], c = p.w[p.tri[t + 2]];
      if (rx && Bary2(a.y, a.z, b.y, b.z, c.y, c.z, q.y, q.z, out float u, out float v, out float w) && u * a.x + v * b.x + w * c.x > q.x) nx++;
      if (ry && Bary2(a.x, a.z, b.x, b.z, c.x, c.z, q.x, q.z, out u, out v, out w) && u * a.y + v * b.y + w * c.y > q.y) ny++;
    }
    return (nx & 1) == 1 && (ny & 1) == 1;
  }
  static Vector3 Perto(Vector3 p, Vector3 a, Vector3 b, Vector3 c) {   // ponto mais perto no triângulo (Ericson)
    Vector3 ab = b - a, ac = c - a, ap = p - a; float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap); if (d1 <= 0f && d2 <= 0f) return a;
    Vector3 bp = p - b; float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp); if (d3 >= 0f && d4 <= d3) return b;
    float vc = d1 * d4 - d3 * d2; if (vc <= 0f && d1 >= 0f && d3 <= 0f) return a + ab * (d1 / (d1 - d3));
    Vector3 cp = p - c; float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp); if (d6 >= 0f && d5 <= d6) return c;
    float vb = d5 * d2 - d1 * d6; if (vb <= 0f && d2 >= 0f && d6 <= 0f) return a + ac * (d2 / (d2 - d6));
    float va = d3 * d6 - d5 * d4; if (va <= 0f && (d4 - d3) >= 0f && (d5 - d6) >= 0f) return b + (c - b) * ((d4 - d3) / ((d4 - d3) + (d5 - d6)));
    float den = 1f / (va + vb + vc); return a + ab * (vb * den) + ac * (vc * den);
  }
  /// <summary>Distância (m) do ponto à superfície da peça, até <paramref name="lim"/> (devolve lim se nada mais perto).</summary>
  static float Dist(Peca p, Vector3 q, float lim) {
    float m2 = lim * lim;
    for (int t = 0, k = 0; t < p.tri.Length; t += 3, k++) {
      Vector3 mn = p.tmn[k], mx = p.tmx[k];
      float dx = Mathf.Max(0f, Mathf.Max(mn.x - q.x, q.x - mx.x)), dy = Mathf.Max(0f, Mathf.Max(mn.y - q.y, q.y - mx.y)), dz = Mathf.Max(0f, Mathf.Max(mn.z - q.z, q.z - mx.z));
      if (dx * dx + dy * dy + dz * dz >= m2) continue;
      float d2 = (Perto(q, p.w[p.tri[t]], p.w[p.tri[t + 1]], p.w[p.tri[t + 2]]) - q).sqrMagnitude; if (d2 < m2) m2 = d2;
    }
    return Mathf.Sqrt(m2);
  }
  /// <summary>Folga (mm) entre os vértices dos grupos e a peça: 0 se algum está dentro; até 30 mm (mais longe = 30+).</summary>
  static float Folga(Peca p, int[] grupos, float lim = 0.03f) {
    if (p == null) return float.NaN; float best = lim;
    foreach (int g in grupos) foreach (var q in corpo[g]) { if (!NaCaixa(p, q, best)) continue; float d = Dist(p, q, best); if (d < best) best = d; if (best <= 0f) return 0f; }
    return best * 1000f;
  }

  // ---------- medição de um quadro ----------
  static string Medir(PipaVerse.Jogador j, PipaVerse.Pedalar ped, Animator an, string tag, float qM) {
    var bike = ped.Bike; var O = bike.transform.position;
    Pecas(bike); foreach (var p in pecas) Atualizar(p, O);
    AssarCorpo(an, O);
    var sb = new System.Text.StringBuilder();
    // sola × chão real
    float[] sola = new float[2];
    for (int e = 0; e < 2; e++) {
      var l = corpo[1 + e]; sola[e] = float.NaN; if (l.Count == 0) continue;
      Vector3 baixo = l[0]; foreach (var v in l) if (v.y < baixo.y) baixo = v;
      if (PipaVerse.Bicicleta.ChaoY(baixo + O, out float yc)) sola[e] = (baixo.y + O.y - yc) * 1000f;
    }
    for (int e = 0; e < 2; e++) {
      if (float.IsNaN(sola[e])) { Falha($"{tag}: sola {(e == 0 ? "E" : "D")} sem chão/sem vértices"); continue; }
      if (sola[e] < solaMin) { solaMin = sola[e]; solaOnde = $"{tag} sola {(e == 0 ? "E" : "D")}"; }
      if (sola[e] < -LIM_DENTRO) Falha($"{tag}: sola {(e == 0 ? "E" : "D")} {-sola[e]:F1} mm DENTRO do chão");
    }
    float apoio = Mathf.Min(float.IsNaN(sola[0]) ? 9999f : sola[0], float.IsNaN(sola[1]) ? 9999f : sola[1]);
    bool semApoio = qM > 26f && qM < 32f;   // pose aprovada sem pé no chão (passinho E + pé D suspenso na bike)
    if (semApoio) { if (apoio > semApoioMax) semApoioMax = apoio; }
    else {
      if (apoio > apoioMax) { apoioMax = apoio; apoioOnde = tag; }
      if (apoio > LIM_APOIO) Falha($"{tag}: pé de apoio {apoio:F1} mm acima do chão (> {LIM_APOIO} mm)");
    }
    sb.Append($"sola E/D {sola[0]:F1}/{sola[1]:F1} mm{(semApoio ? " (q26–32: pose sem pé no chão)" : "")}");
    // corpo × peças: vértice DENTRO
    var dentroQ = new List<string>(); var parAntiga = new List<string>();
    foreach (var p in pecas) {
      for (int g = 0; g < 9; g++) {
        float fundo = 0f; int n = 0, nPar = 0, sFundo = -1; var lg = corpo[g]; var ls = corpoSmr[g];
        for (int vi = 0; vi < lg.Count; vi++) {
          var q = lg[vi]; if (!NaCaixa(p, q, 0f)) continue;
          float prof = -1f; bool par = Dentro(p, q);
          if (p.aberta) { if (par) nPar++; if (!DentroAssinado(p, q, out prof)) continue; } else if (!par) continue;
          n++; if (n <= 300) { float fm = (prof >= 0f ? prof : Dist(p, q, 0.06f)) * 1000f; if (fm > fundo) { fundo = fm; sFundo = ls[vi]; } }
        }
        if (p.aberta && nPar > 0) parAntiga.Add($"{GRUPO[g]}×{p.nome} {nPar}v");
        if (n == 0) continue;
        dentroQ.Add($"{GRUPO[g]}×{p.nome} {fundo:F1}mm({n}v; {(sFundo >= 0 && sFundo < smrNomes.Count ? smrNomes[sFundo] : "?")})");
        if (fundo > dentroMax) { dentroMax = fundo; dentroOnde = $"{tag} {GRUPO[g]}×{p.nome} ({n} vért.)"; }
        if (fundo > LIM_DENTRO) Falha($"{tag}: {GRUPO[g]} {fundo:F1} mm DENTRO de {p.nome} ({n} vért.)");
      }
    }
    sb.Append(" | dentro: " + (dentroQ.Count == 0 ? "nada" : string.Join(", ", dentroQ)));
    if (parAntiga.Count > 0) sb.Append(" [paridade antiga (malha aberta): " + string.Join(", ", parAntiga) + "]");
    // folgas
    var grips = pecas.Where(p => p.nome.StartsWith("Grip")).OrderBy(p => bike.transform.InverseTransformPoint((p.mn + p.mx) * 0.5f + O).x).ToList();
    Peca gE = grips.Count > 0 ? grips[0] : null, gD = grips.Count > 1 ? grips[grips.Count - 1] : null;
    float mE = Folga(gE, new[] { 5 }), mD = Folga(gD, new[] { 6 }), mao = Mathf.Max(mE, mD);
    if (j.PesoCena >= 0.999f) {
      if (mao > maoFolgaMax) { maoFolgaMax = mao; maoOnde = tag; }
      maoFolgaMin = Mathf.Min(maoFolgaMin, Mathf.Min(mE, mD));
      if (mao > LIM_MAO) Falha($"{tag}: mão {(mE >= mD ? "E" : "D")} a {mao:F1} mm da manopla (> {LIM_MAO} mm)");
    }
    float pe = 9999f;
    foreach (var p in pecas.Where(x => x.nome.StartsWith("Pedal"))) pe = Mathf.Min(pe, Folga(p, new[] { 1, 2 }));
    pePedalMin = Mathf.Min(pePedalMin, pe);
    var tubo = pecas.FirstOrDefault(p => p.nome.StartsWith("Frameset")); var selim = pecas.FirstOrDefault(p => p.nome.StartsWith("Seat"));
    int[] pernas = { 1, 2, 3, 4 };
    float ft = tubo != null ? Folga(tubo, pernas) : float.NaN, fs = selim != null ? Folga(selim, pernas) : float.NaN;
    if (!float.IsNaN(ft)) tuboMin = Mathf.Min(tuboMin, ft); if (!float.IsNaN(fs)) selimMin = Mathf.Min(selimMin, fs);
    sb.Append($" | mão×manopla E/D {mE:F1}/{mD:F1} mm (peso {j.PesoCena:F2}) | pé×pedal {pe:F1} mm | perna/pé×tubo {ft:F1} ×selim {fs:F1} mm");
    return sb.ToString();
  }

  /// <summary>Juntas (flexão = 180° − ângulo interno) e estalo (Δ por quadro). Chamado em TODO quadro da fase de montar (também antes
  /// do 1º quadro do montar, para medir a entrada), mas só conta quando <paramref name="conta"/>.</summary>
  static string Juntas(Animator an, string tag, bool conta) {
    Transform Bn(HumanBodyBones h) => an.GetBoneTransform(h);
    float[] a = {
      180f - Ang(Bn(HumanBodyBones.LeftUpperLeg), Bn(HumanBodyBones.LeftLowerLeg), Bn(HumanBodyBones.LeftFoot)),
      180f - Ang(Bn(HumanBodyBones.RightUpperLeg), Bn(HumanBodyBones.RightLowerLeg), Bn(HumanBodyBones.RightFoot)),
      180f - Ang(Bn(HumanBodyBones.LeftUpperArm), Bn(HumanBodyBones.LeftLowerArm), Bn(HumanBodyBones.LeftHand)),
      180f - Ang(Bn(HumanBodyBones.RightUpperArm), Bn(HumanBodyBones.RightLowerArm), Bn(HumanBodyBones.RightHand)) };
    string[] nome = { "joelho E", "joelho D", "cotovelo E", "cotovelo D" };
    float dMax = 0f; int iMax = 0;
    if (temAnt) for (int i = 0; i < 4; i++) { float d = Mathf.Abs(a[i] - angAnt[i]); if (d > dMax) { dMax = d; iMax = i; } }
    float tE = Ang(Bn(HumanBodyBones.LeftLowerLeg), Bn(HumanBodyBones.LeftFoot), Bn(HumanBodyBones.LeftToes)), tD = Ang(Bn(HumanBodyBones.RightLowerLeg), Bn(HumanBodyBones.RightFoot), Bn(HumanBodyBones.RightToes));
    if (conta) {
      if (temAnt && dMax > deltaMax) { deltaMax = dMax; deltaOnde = $"{tag} {nome[iMax]} {angAnt[iMax]:F0}→{a[iMax]:F0}°"; }
      if (temAnt && dMax > LIM_DELTA) Falha($"{tag}: ESTALO {nome[iMax]} {angAnt[iMax]:F0}→{a[iMax]:F0}° (Δ {dMax:F0}° > {LIM_DELTA}°)");
      for (int i = 0; i < 2; i++) { if (a[i] > joelhoMax) { joelhoMax = a[i]; joelhoOnde = $"{tag} {nome[i]}"; } if (a[i] > LIM_JOELHO) Falha($"{tag}: {nome[i]} flexão {a[i]:F0}° (> {LIM_JOELHO}°)"); }
      for (int i = 2; i < 4; i++) { if (a[i] > cotoveloMax) { cotoveloMax = a[i]; cotoveloOnde = $"{tag} {nome[i]}"; } if (a[i] > LIM_COTOVELO) Falha($"{tag}: {nome[i]} flexão {a[i]:F0}° (> {LIM_COTOVELO}°)"); }
      if (tE > 0f) { tornMin = Mathf.Min(tornMin, Mathf.Min(tE, tD)); tornMax = Mathf.Max(tornMax, Mathf.Max(tE, tD)); }
    }
    for (int i = 0; i < 4; i++) angAnt[i] = a[i]; temAnt = true;
    return $"flexão joelho E/D {a[0]:F0}/{a[1]:F0} cotovelo E/D {a[2]:F0}/{a[3]:F0} Δmáx {dMax:F1}° ({nome[iMax]}) | canela×pé E/D {tE:F0}/{tD:F0}°";
  }

  static void Foto(string nome) { ScreenCapture.CaptureScreenshot(D + "fotos/" + nome + ".png"); log.AppendLine($"  [foto {nome}.png]"); fotos++; }

  static void Tick() {
    if (!EditorApplication.isPlaying) { Fim("saiu do Play"); return; }
    if (Time.frameCount == ultQuadro) return;
    if (ultQuadro >= 0 && Time.frameCount - ultQuadro > 1 && fase == 1) { pulos++; log.AppendLine($"  !! {Time.frameCount - ultQuadro - 1} quadro(s) sem medição antes de q{Time.frameCount}"); }
    ultQuadro = Time.frameCount;
    float t = Time.time;
    var j = PipaVerse.Jogador.Atual ?? Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return;
    var ped = j.GetComponent<PipaVerse.Pedalar>(); if (ped == null) return;
    var an = j.GetComponentsInChildren<Animator>().FirstOrDefault(x => x.isHuman && x.isActiveAndEnabled);
    FecharFala();
    if (fase == 0) {   // bike estacionada no ponto da rua, jogador ao lado esquerdo
      if (ped.Ativo) { ped.Desmontar(); return; }
      ruaYaw = PipaVerse.Tri.YawDe(DIR); ruaP = PONTO; if (PipaVerse.Bicicleta.ChaoY(PONTO + Vector3.up, out float y0)) ruaP.y = y0;
      if (bk == null || montagem == 0) {
        bk = PipaVerse.Bicicleta.Todos.Where(x => x != null && !x.Montada && x.gameObject.activeInHierarchy).OrderBy(x => (x.transform.position - ruaP).sqrMagnitude).FirstOrDefault();
        if (bk == null) { Fim("PROVA INVÁLIDA: sem BMX livre"); return; }
        bkPos0 = bk.transform.position; bkYaw0 = PipaVerse.Tri.YawDe(bk.transform.forward);
      }
      j.Teleportar(ruaP - (PipaVerse.Tri.Rot(ruaYaw) * Vector3.right) * 0.6f); j.Virar(ruaYaw);
      bk.Estacionar(ruaP, ruaYaw); Physics.SyncTransforms();
      var dirB = PipaVerse.Tri.Rot(ruaYaw) * Vector3.right; var fr = PipaVerse.Tri.Frente(ruaYaw);
      camAlvo = ruaP + Vector3.up * 0.8f; camFrente = (-dirB + fr * 0.6f).normalized; CamLado();
      log.AppendLine($"== MONTAGEM {montagem + 1}: ponto {ruaP} rumo {ruaYaw * Mathf.Rad2Deg:F0}°, BMX {bk.name} (vinha de {bkPos0}), JSON {acaoJson}");
      fase = 1; tF0 = t; tentativas = 0; qDepois = 0; temAnt = false; return;
    }
    if (fase == 1) {
      CamLado();
      string f = ped.Ativo ? FO(ped, "fase")?.ToString() : "-";
      float qM = ped.Ativo ? (float)FO(ped, "qMontar") : -1f;
      if (!ped.Ativo) {
        if (an != null) Juntas(an, "antes", false);   // ângulos do quadro de antes, para o Δ da entrada
        if (t - tF0 > 1.0f + tentativas * 1.0f) {
          tentativas++; bool ok = ped.AlternarMontar(true); log.AppendLine($"montar tentativa {tentativas} -> {ok}");
          if (!ok) { j.Teleportar(ruaP - (PipaVerse.Tri.Rot(ruaYaw) * Vector3.right) * 0.6f); bk.Estacionar(ruaP, ruaYaw); Physics.SyncTransforms(); }
        }
        if (t - tF0 > 8f) Fim($"PROVA INVÁLIDA: não montou em 8 s (montagem {montagem + 1})");
        return;
      }
      if (an == null || ped.Bike == null) { Fim("PROVA INVÁLIDA: sem Animator/bike"); return; }
      if (f == "Descendo") { Fim($"PROVA INVÁLIDA: entrou em Descendo na montagem {montagem + 1}"); return; }
      bool montando = f == "Montando";
      if (!montando) qDepois++;
      string tag = montando ? $"M{montagem + 1} q{qM:F1}" : $"M{montagem + 1} fim+{qDepois}";
      if (montando && montagem == 0) {
        if (quadrosMont[0] == 0) Foto("t02_montar_1_inicio");
        else if (fotos == 1 && qM >= 10f) Foto("t02_montar_2_meio_q10");
        else if (fotos == 2 && qM >= 21f) Foto("t02_montar_3_perna_por_cima_q21");
      }
      if (montando) quadrosMont[montagem]++;
      string jt = Juntas(an, tag, true);
      string md = Medir(j, ped, an, tag, qM) + $" | IK mão {ped.CorrecaoMaoMm:F1} mm {ped.CorrecaoMaoGraus:F1}°";
      if (montando) { corrMaoMax = Mathf.Max(corrMaoMax, ped.CorrecaoMaoMm); corrMaoGMax = Mathf.Max(corrMaoGMax, ped.CorrecaoMaoGraus); }
      if (montando && !ossosLogados) { ossosLogados = true; log.AppendLine("  ossos do avatar (mm) × Genies do Blender (avatar_jogo.json 21/10): " + Ossos(an)); }
      log.AppendLine($"{t - tF0:F3}s q{Time.frameCount} {tag} fase={f} | {md} | {jt}");
      if (!montando && montagem == 0 && qDepois == 12) Foto("t02_montar_4_fim");
      if (!montando && qDepois >= QUADROS_DEPOIS) { fase = 2; tFim = t; }
      else if (t - tF0 > 10f) Fim($"PROVA INVÁLIDA: o montar não terminou em 10 s (montagem {montagem + 1}, fase {f})");
      return;
    }
    if (fase == 2 && t - tFim > 0.8f) {
      var hips = an != null ? an.GetBoneTransform(HumanBodyBones.Hips) : null;
      log.AppendLine($"  montagem {montagem + 1}: {quadrosMont[montagem]} quadros de montar medidos + {QUADROS_DEPOIS} da saída; quadril − raiz da bike {(hips != null && ped.Bike != null ? hips.position.y - ped.Bike.transform.position.y : float.NaN):F4} m (JSON: 0,7564 no fim do montar)");
      montagem++;
      if (montagem < MONTAGENS) { ped.Desmontar(); fase = 0; return; }
      Fim("ok");
    }
  }

  static void Fim(string porque) {
    EditorApplication.update -= Tick; Time.captureDeltaTime = 0f;
    try { var rg = Rig(); if (rg != null) rg.retrato = null; } catch { }
    InputSystem.onBeforeUpdate -= B; try { var kb = Keyboard.current; if (kb != null) InputState.Change(kb, new KeyboardState(), InputUpdateType.Dynamic); } catch { }
    if (porque == "ok") for (int i = 0; i < MONTAGENS; i++) if (quadrosMont[i] < 8) porque = $"PROVA INVÁLIDA: montagem {i + 1} com só {quadrosMont[i]} quadros de montar";
    if (porque == "ok" && pulos > 0) Falha($"{pulos} quadro(s) do Play passaram sem medição");
    bool valida = porque == "ok", passou = valida && falhas.Count == 0;
    var sb = new System.Text.StringBuilder();
    sb.AppendLine($"=== t02 prova15 do MONTAR na BMX {System.DateTime.Now:HH:mm:ss}: {porque} | JSON em Resources: {acaoJson}");
    sb.AppendLine($"MONTAGENS: {string.Join(" + ", quadrosMont.Select(n => n + " quadros"))} de montar (+{QUADROS_DEPOIS} da saída cada), relógio 1/60, fotos {fotos}");
    sb.AppendLine($"SOLA × CHÃO real: mínimo {solaMin:F1} mm ({solaOnde}) [lei: nada dentro > 1 mm] | pé de apoio: pior {apoioMax:F1} mm ({apoioOnde}) [lei ≤ {LIM_APOIO} mm] | Blender rodada6: 0,35–0,41 mm");
    sb.AppendLine($"CORPO DENTRO DA BMX (malha × malha, todas as peças): máx {dentroMax:F1} mm ({dentroOnde}) [lei ≤ {LIM_DENTRO} mm] | Blender rodada6: 0 pares");
    sb.AppendLine($"MÃO × MANOPLA (malha, montar no peso 1): folga {maoFolgaMin:F1}–{maoFolgaMax:F1} mm (pior {maoOnde}) [lei ≤ {LIM_MAO} mm] | Blender rodada6: ≤ 3,66 mm, 0 dentro");
    sb.AppendLine($"SEM APOIO NA POSE (q26–q32, não conta no pé de apoio): pé mais baixo até {semApoioMax:F1} mm acima do chão | IK das mãos no montar: até {corrMaoMax:F1} mm / {corrMaoGMax:F1}°");
    sb.AppendLine($"PÉ × PEDAL: folga mínima {pePedalMin:F1} mm (30 = 30 mm ou mais; o montar não pisa no pedal) | Blender rodada6: ≥ 23,2 mm");
    sb.AppendLine($"PERNA/PÉ × TUBO (Frameset): folga mínima {tuboMin:F1} mm | × SELIM (Seat): {selimMin:F1} mm | Blender rodada6 (parado): tubo 21,1, selim 23,9 mm");
    sb.AppendLine($"ESTALO: Δ máx por quadro {deltaMax:F1}° ({deltaOnde}) [lei ≤ {LIM_DELTA}°]");
    sb.AppendLine($"JUNTAS: joelho flexão máx {joelhoMax:F0}° ({joelhoOnde}) [lei ≤ {LIM_JOELHO}°; rodada6: a aprovada antiga chegava a 153° no q19, a TENIS1311 ficou dentro] | cotovelo flexão máx {cotoveloMax:F0}° ({cotoveloOnde}) [lei ≤ {LIM_COTOVELO}°] | canela×pé (ângulo cru, informativo) {tornMin:F0}–{tornMax:F0}°");
    if (falhas.Count > 0) { sb.AppendLine($"FALHAS ({falhas.Count}{(falhas.Count >= 40 ? "+" : "")}):"); foreach (var s in falhas) sb.AppendLine("  " + s); }
    string res = !valida ? "FALHOU (prova inválida: " + porque + ")" : passou ? "PASSOU" : "FALHOU";
    sb.AppendLine($"T02_MONTAR={res} | montagens {quadrosMont.Count(n => n >= 8)}/{MONTAGENS} | sola mín {solaMin:F1} mm | apoio pior {apoioMax:F1} mm | dentro máx {dentroMax:F1} mm | mão×manopla ≤ {maoFolgaMax:F1} mm | pé×pedal ≥ {pePedalMin:F1} mm | tubo ≥ {tuboMin:F1} mm | selim ≥ {selimMin:F1} mm | Δjunta máx {deltaMax:F1}° | joelho máx {joelhoMax:F0}° | cotovelo máx {cotoveloMax:F0}°");
    try { var j = PipaVerse.Jogador.Atual; var ped = j != null ? j.GetComponent<PipaVerse.Pedalar>() : null; if (ped != null && ped.Ativo) ped.Desmontar(); if (bk != null) bk.Estacionar(bkPos0, bkYaw0); } catch { }
    System.IO.Directory.CreateDirectory(D);
    System.IO.File.WriteAllText(D + "play_montar.txt", sb.ToString() + "\n" + log.ToString());
    System.IO.File.WriteAllText(D + "play_montar_pronto.txt", sb.ToString());
  }
}
