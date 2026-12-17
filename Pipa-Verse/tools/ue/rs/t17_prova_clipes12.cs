// t17 rodada12 (16/11/2026) — CONFERÊNCIA RÁPIDA no Play (cidade já aberta, db_modo_livre + fechar_dialogo antes) dos clipes regerados no
// avatar real na rodada 11 (16/11 01:34–01:40): tocam no JOGADOR sem pé (nem corpo) dentro do chão e sem pé deslizando.
//   - pular_correndo: do jeito do jogo (teclas reais D + Shift correndo 1,3 s e Espaço; Input System, como a prova 8), trecho reto e plano.
//   - recolher, cadeira_sentar, cadeira_sentado, cadeira_levantar, reacao_cambalear, reacao_cair, reacao_levantar, pegar_chao: parado no
//     chão plano pelo Jogador.poseFixa (o mesmo caminho que Golpes/EscadasMao usam: Jogador.Animar toca o clipe pedido, PesNoChao do jeito
//     do jogo), cada um do começo ao fim (mín. 1 s; laço: 2 s).
// Mede quadro a quadro (relógio 1/60, câmera do jogo de lado, nada criado): malha assada do corpo inteiro (≤ 2500 vértices) e dos pés
// (≤ 700 por pé) × MALHA VISÍVEL do chão sob cada vértice: nada dentro > 1 mm; apoio (tornozelo < 0,25 m/s por ≥ 4 quadros com o pé a
// ≤ 3 cm): sola −1…8 mm e deslize ≤ 1 cm. travessia_045/200 não entram (são da escalada: o corpo fica pendurado, os pés não pisam).
// Não grava nada, não entra/sai do Play; devolve o jogador ao lugar, teclas, relógio, câmera e poseFixa/congelado como estavam.
// Saída: tools/agentes_12-11/t17_andar/rodada12_clipes/prova_clipes_resumo.txt (linha T17_CLIPES=PASSOU|FALHOU), med_clipe_<nome>.txt,
// fotos/t17r12_clipe_<nome>_NN.png. Uso: bash rodada12_clipes/prova.sh
using UnityEngine; using UnityEditor; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel;
using System.Collections.Generic; using System.Linq; using System.Text; using System.Reflection;
public static class Script {
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t17_andar/rodada12_clipes/";
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
  const int MASK = ~((1 << 8) | (1 << 9) | (1 << 10) | (1 << 11) | (1 << 12));
  const float CAM_ALT = 0.8f, CAM_DIST = 3.2f, CAMINHO = 14f;
  const float TOL_DENTRO = 0.001f, TOL_APOIO = 0.008f, TOL_DESLIZE = 0.010f;
  static readonly string[] CLIPES = { "recolher", "cadeira_sentar", "cadeira_sentado", "cadeira_levantar", "reacao_cambalear", "reacao_cair", "reacao_levantar", "pegar_chao", "pular_correndo" };
  static readonly System.Globalization.CultureInfo ci = System.Globalization.CultureInfo.InvariantCulture;
  static Transform jogT; static StringBuilder res = new StringBuilder(), med = new StringBuilder();
  static Vector3 S, dirC, lado, seedOrig; static bool temCam; static float facingOrig, yaw0, pitch0, dist0; static bool pp0, cong0, encerrar; static string pose0;
  static int idx, fase, nFoto, kq; static float t0, ultT, ateT, tPulo; static bool pulou, viuPulo; static string clipe;
  static Key[] teclas = new Key[0]; static readonly List<bool> veredito = new List<bool>(); static readonly List<string> nomesV = new List<string>();

  static PipaVerse.CameraRig Rig() { var jg = Object.FindFirstObjectByType<PipaVerse.Jogo>(); return jg == null ? null : typeof(PipaVerse.Jogo).GetField("rig", F).GetValue(jg) as PipaVerse.CameraRig; }
  static void Cartao(bool esconder) { var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var f = typeof(PipaVerse.Jogo).GetField("revisaoFotos", F); if (f != null && j != null) f.SetValue(j, esconder); }
  static bool DoJogador(Collider c) => jogT != null && c.transform.IsChildOf(jogT);
  static bool Chao(Vector3 p, float sobe, float desce, out RaycastHit h) {
    h = default; bool ok = false; float best = float.MaxValue;
    foreach (var x in Physics.RaycastAll(p + Vector3.up * sobe, Vector3.down, sobe + desce, MASK, QueryTriggerInteraction.Ignore))
      if (!DoJogador(x.collider) && x.distance < best) { best = x.distance; h = x; ok = true; }
    return ok;
  }
  static readonly Dictionary<Collider, bool> cacheVis = new Dictionary<Collider, bool>();
  static bool Visivel(Collider c) {
    if (cacheVis.TryGetValue(c, out bool v)) return v;
    var r = c.GetComponent<Renderer>(); v = r != null && r.enabled;
    if (!v && c is MeshCollider mc && mc.sharedMesh != null) {
      foreach (var mf in c.transform.parent != null ? c.transform.parent.GetComponentsInChildren<MeshFilter>() : c.GetComponents<MeshFilter>())
        if (mf.sharedMesh == mc.sharedMesh) { var rr = mf.GetComponent<Renderer>(); if (rr != null && rr.enabled) { v = true; break; } }
    }
    cacheVis[c] = v; return v;
  }
  static readonly RaycastHit[] hits = new RaycastHit[12];
  static int mascaraMalha;
  static float TopoVisivel(Vector3 p) {
    int n = Physics.RaycastNonAlloc(p + Vector3.up * 0.30f, Vector3.down, hits, 0.75f, mascaraMalha, QueryTriggerInteraction.Ignore);
    float y = float.NaN;
    for (int i = 0; i < n; i++) {
      var hc = hits[i].collider; if (hc == null || DoJogador(hc) || hits[i].normal.y < 0.3f || !Visivel(hc)) continue;
      if (float.IsNaN(y) || hits[i].point.y > y) y = hits[i].point.y;
    }
    return y;
  }
  static bool Livre(Vector3 o, float raio, Vector3 d, float L) {
    foreach (var x in Physics.SphereCastAll(o, raio, d, L, MASK, QueryTriggerInteraction.Ignore)) if (!DoJogador(x.collider)) return false;
    return true;
  }
  static bool Seco(Vector3 p) { return !(PipaVerse.GTA4.ObjetoDeRua.NivelAgua(p, out float nv) && nv > p.y - 0.05f); }
  static readonly string[] PROIBIDO = { "canteiro", "grama", "grass", "terra", "jardim", "agua", "água", "rua", "asfalt" };
  static bool Proibido(Collider c) { if (c == null) return true; var n = (c.name + " " + (c.transform.parent != null ? c.transform.parent.name : "")).ToLowerInvariant(); return PROIBIDO.Any(x => n.Contains(x) && !(x == "terra" && n.Contains("terrac"))); }

  // ---------------------------------------------------------------- lugar: 14 m retos, planos (±2 cm), malha visível = colisor, livre, seco
  static bool AcharLugar(Vector3 seed) {
    var cand = new List<(Vector3 p, float d)>();
    for (float dx = -60f; dx <= 60f; dx += 3f) for (float dz = -60f; dz <= 60f; dz += 3f) {
      float dd = Mathf.Sqrt(dx * dx + dz * dz); if (dd > 60f) continue;
      if (Chao(new Vector3(seed.x + dx, seed.y + 2f, seed.z + dz), 0f, 4f, out var h) && h.normal.y > 0.995f && !(h.collider is TerrainCollider) && !Proibido(h.collider)) cand.Add((h.point, dd));
    }
    foreach (var (p, _) in cand.OrderBy(x => x.d).Take(200))
      for (int a = 0; a < 24; a++) {
        var d = Quaternion.Euler(0f, a * 15f, 0f) * Vector3.forward; bool ok = true;
        for (float x = -1.5f; x <= CAMINHO + 1e-3f && ok; x += 0.5f) {
          var q = p + d * x;
          if (!Chao(q, 0.5f, 0.5f, out var h) || Mathf.Abs(h.point.y - p.y) > 0.02f || Proibido(h.collider)) { ok = false; break; }
          float yv = TopoVisivel(q + Vector3.up * 0.02f); if (float.IsNaN(yv) || Mathf.Abs(yv - h.point.y) > 0.01f) ok = false;
        }
        if (!ok || !Seco(p) || !Seco(p + d * CAMINHO)) continue;
        if (!Livre(p + Vector3.up * 0.95f, 0.35f, d, CAMINHO) || !Livre(p + Vector3.up * 0.35f, 0.3f, d, CAMINHO)) continue;
        // 1,5 m livre em volta do ponto das poses (cair/sentar)
        if (Physics.CheckSphere(p + Vector3.up * 0.9f, 0.8f, MASK, QueryTriggerInteraction.Ignore) && Physics.OverlapSphere(p + Vector3.up * 0.9f, 0.8f, MASK, QueryTriggerInteraction.Ignore).Any(c => !DoJogador(c))) continue;
        S = p; dirC = d;
        var perp = new Vector3(-d.z, 0f, d.x); temCam = false;
        foreach (var sg in new[] { 1f, -1f }) {
          var lv = perp * sg; var m = p + d * 2f + Vector3.up * CAM_ALT; var c = m + lv * CAM_DIST;
          if (!Livre(m, 0.15f, lv, CAM_DIST + 0.3f) || Physics.CheckSphere(c, 0.3f, MASK, QueryTriggerInteraction.Ignore)) continue;
          lado = lv; temCam = true; break;
        }
        res.AppendLine($"  lugar: {S.ToString("F2")} direção {dirC.ToString("F2")}, {CAMINHO:F0} m retos e planos (±2 cm, malha visível = colisor), livres e secos; superfície {h0(S)}; câmera de lado {(temCam ? "sim" : "não")}");
        return true;
      }
    return false;
  }
  static string h0(Vector3 p) => Chao(p, 0.5f, 0.5f, out var h) ? h.collider.name : "?";

  // ---------------------------------------------------------------- teclas reais (mesmo método do a9_zb.cs / prova8)
  static void B() {
    var kb = Keyboard.current; if (kb == null) return;
    if (!Application.isPlaying || encerrar) { InputSystem.onBeforeUpdate -= B; InputState.Change(kb, new KeyboardState(), InputUpdateType.Dynamic); return; }
    if (InputState.currentUpdateType == InputUpdateType.Dynamic) InputState.Change(kb, teclas.Length > 0 ? new KeyboardState(teclas) : new KeyboardState(), InputUpdateType.Dynamic);
  }

  // ---------------------------------------------------------------- vértices: pés (≤ 700 cada) e corpo inteiro (≤ 2500)
  static SkinnedMeshRenderer[] smrs; static List<int>[] idxE, idxD, idxC; static Mesh malha;
  static void EscolherVertices(Animator an) {
    smrs = an.GetComponentsInChildren<SkinnedMeshRenderer>().Where(s => s.enabled && s.sharedMesh != null && s.gameObject.activeInHierarchy).ToArray();
    idxE = new List<int>[smrs.Length]; idxD = new List<int>[smrs.Length]; idxC = new List<int>[smrs.Length];
    var pE = an.GetBoneTransform(HumanBodyBones.LeftFoot).position; var pD = an.GetBoneTransform(HumanBodyBones.RightFoot).position;
    var bE = new HashSet<Vector3Int>(); var bD = new HashSet<Vector3Int>(); var bC = new HashSet<Vector3Int>();
    for (int s = 0; s < smrs.Length; s++) {
      idxE[s] = new List<int>(); idxD[s] = new List<int>(); idxC[s] = new List<int>();
      smrs[s].BakeMesh(malha, true); var mt = smrs[s].transform.localToWorldMatrix; var vs = malha.vertices;
      for (int i = 0; i < vs.Length; i++) {
        var v = mt.MultiplyPoint3x4(vs[i]);
        float ex = v.x - pE.x, ez = v.z - pE.z, dx = v.x - pD.x, dz = v.z - pD.z; float e2 = ex * ex + ez * ez, d2 = dx * dx + dz * dz;
        if (e2 < 0.18f * 0.18f && e2 < d2 && v.y < pE.y + 0.02f && bE.Add(Vector3Int.FloorToInt(v * 100f))) idxE[s].Add(i);
        if (d2 < 0.18f * 0.18f && d2 < e2 && v.y < pD.y + 0.02f && bD.Add(Vector3Int.FloorToInt(v * 100f))) idxD[s].Add(i);
        if (bC.Add(Vector3Int.FloorToInt(v * 25f))) idxC[s].Add(i);   // 1 vértice por 4 cm³ do corpo
      }
    }
    foreach (var (Lx, mx) in new[] { (idxE, 700), (idxD, 700), (idxC, 2500) }) { int tot = Lx.Sum(x => x.Count); if (tot <= mx) continue; int passo = Mathf.CeilToInt(tot / (float)mx); for (int s = 0; s < Lx.Length; s++) Lx[s] = Lx[s].Where((x, k) => k % passo == 0).ToList(); }
  }
  // dentro (+) / sola mais baixa sobre o chão, por pé e do corpo inteiro
  static void Medir(out float dE, out float gE, out float dD, out float gD, out float dC, out Vector3 oC) {
    dE = dD = dC = float.NegativeInfinity; gE = gD = float.PositiveInfinity; oC = Vector3.zero;
    for (int s = 0; s < smrs.Length; s++) {
      if (smrs[s] == null) continue;
      smrs[s].BakeMesh(malha, true); var mt = smrs[s].transform.localToWorldMatrix; var vs = malha.vertices;
      for (int k = 0; k < 3; k++) {
        var Lx = k == 0 ? idxE[s] : k == 1 ? idxD[s] : idxC[s];
        foreach (var i in Lx) {
          if (i >= vs.Length) continue;
          var v = mt.MultiplyPoint3x4(vs[i]); float y = TopoVisivel(v); if (float.IsNaN(y)) continue;
          float dentro = y - v.y;
          if (k == 0) { dE = Mathf.Max(dE, dentro); gE = Mathf.Min(gE, -dentro); }
          else if (k == 1) { dD = Mathf.Max(dD, dentro); gD = Mathf.Min(gD, -dentro); }
          else if (dentro > dC) { dC = dentro; oC = v; }
        }
      }
    }
  }

  // ---------------------------------------------------------------- prova
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var jog = PipaVerse.Jogador.Atual; if (jog == null) return "sem jogador";
    var rg = Rig(); if (rg == null) return "sem CameraRig";
    var dlg = Object.FindFirstObjectByType<PipaVerse.Demo.Dialogo>(); if (dlg != null && dlg.Ativo) return "ABORTADO: diálogo aberto — rode db_modo_livre.cs e fechar_dialogo.cs antes";
    jogT = jog.transform; cacheVis.Clear(); veredito.Clear(); nomesV.Clear(); mascaraMalha = PipaVerse.Tri.MascaraCamera;
    if (malha == null) malha = new Mesh();
    System.IO.Directory.CreateDirectory(PASTA + "fotos");
    foreach (var f in System.IO.Directory.GetFiles(PASTA + "fotos", "t17r12_clipe_*.png")) System.IO.File.Delete(f);
    res.Clear(); res.AppendLine($"t17 rodada12 conferência dos clipes regerados {System.DateTime.Now:HH:mm:ss}; jogador em {jog.transform.position.ToString("F2")}");
    seedOrig = jog.transform.position; facingOrig = jog.facing; cong0 = jog.congelado; pose0 = jog.poseFixa;
    if (!AcharLugar(seedOrig)) { res.AppendLine("T17_CLIPES=FALHOU (nenhum lugar plano, livre e seco de 14 m até 60 m; jogador não foi movido)"); res.AppendLine("FIM"); Gravar(); return res.ToString(); }
    var m = jog.personagem;
    foreach (var c in CLIPES) res.AppendLine($"  {c}: {(m != null && m.Tem(c) ? $"{m.Duracao(c):F2} s" : "o jogador NÃO tem o clipe")}");
    yaw0 = rg.yaw; pitch0 = rg.pitch; dist0 = rg.distancia; pp0 = rg.primeiraPessoa; rg.primeiraPessoa = false;
    Time.captureDeltaTime = 1f / 60f;
    encerrar = false; teclas = new Key[0]; InputSystem.onBeforeUpdate -= B; InputSystem.onBeforeUpdate += B;
    idx = -1; Proximo(jog);
    EditorApplication.update -= Q; EditorApplication.update += Q;
    Gravar();
    return "conferência dos clipes t17 começou (relógio 1/60, ~40 s de jogo) — resultado em " + PASTA + "prova_clipes_resumo.txt";
  }
  static void Segurar() {
    var rg = Rig(); if (rg == null) return;
    rg.primeiraPessoa = false; rg.yaw = Mathf.Atan2(-dirC.z, -dirC.x);   // Direita() = dir → a tecla D anda pelo caminho
    rg.retrato = temCam ? (S + dirC * (clipe == "pular_correndo" ? 7f : 0f) + Vector3.up * CAM_ALT, lado, clipe == "pular_correndo" ? CAM_DIST * 2.2f : CAM_DIST) : ((Vector3, Vector3, float)?)null;
    Cartao(true);
  }
  static void Proximo(PipaVerse.Jogador jog) {
    idx++; fase = 0; nFoto = 0; kq = 0; med.Clear(); linhas.Clear(); teclas = new Key[0]; pulou = viuPulo = false;
    if (idx >= CLIPES.Length) return;
    clipe = CLIPES[idx];
    jog.poseFixa = "idle"; jog.congelado = true;
    jog.Teleportar(S + Vector3.up * 0.05f); jog.facing = PipaVerse.Tri.YawDe(dirC); jog.transform.rotation = PipaVerse.Tri.Rot(jog.facing); Physics.SyncTransforms();
    ateT = Time.time + 0.8f;
  }
  struct Amostra { public float t, dE, gE, dD, gD, dC; public Vector3 tE, tD, oC; public string anim; public bool tecla; }
  static readonly List<Amostra> linhas = new List<Amostra>();
  static void Q() {
    var jog = PipaVerse.Jogador.Atual;
    if (!Application.isPlaying || jog == null) { Encerrar(null, "ABORTADO: Play parou no meio"); return; }
    float t = Time.time; if (t == ultT) return; ultT = t;
    if (idx >= CLIPES.Length) { Encerrar(jog, null); return; }
    Segurar();
    var m = jog.personagem; var an = m != null ? m.Animator : null;
    var pes = Object.FindObjectsByType<PipaVerse.PesNoChao>(FindObjectsSortMode.None).FirstOrDefault(p => p.raiz == jog.transform);
    var anV = pes != null ? pes.GetComponentInChildren<Animator>() ?? pes.GetComponentInParent<Animator>() : an;
    if (anV == null || !anV.isHuman) anV = an;
    if (m == null || anV == null || !m.Tem(clipe)) { res.AppendLine($"== {clipe}: NÃO TOCOU (o jogador não tem o clipe / sem avatar) FALHA"); veredito.Add(false); nomesV.Add(clipe); Gravar(); Proximo(jog); return; }
    if (fase == 0) {
      if (t < ateT) return;
      EscolherVertices(anV); fase = 1; t0 = t;
      if (clipe == "pular_correndo") { jog.poseFixa = null; jog.congelado = false; teclas = new[] { Key.D, Key.LeftShift }; ateT = t + 8f; }
      else { jog.poseFixa = clipe; float d = m.Duracao(clipe); ateT = t + Mathf.Clamp(d, 1f, 4f) + 0.3f; }
      return;
    }
    float tt = t - t0;
    if (clipe == "pular_correndo") {
      if (!pulou && tt >= 1.3f) { teclas = new[] { Key.D, Key.LeftShift, Key.Space }; pulou = true; tPulo = t; }
      else if (pulou && teclas.Length == 3) teclas = new[] { Key.D, Key.LeftShift };
      if (m.Animacao == "pular_correndo") viuPulo = true;
      if (!pulou || t - tPulo < 0.02f) { if (tt > 3f && !pulou) ateT = t; else return; }   // mede do pulo em diante
      if (viuPulo && m.Animacao != "pular_correndo" && ateT > t + 0.4f) ateT = t + 0.4f;
    }
    Medir(out float dE, out float gE, out float dD, out float gD, out float dC, out var oC);
    var a = new Amostra { t = tt, dE = dE, gE = gE, dD = dD, gD = gD, dC = dC, oC = oC, tE = anV.GetBoneTransform(HumanBodyBones.LeftFoot).position, tD = anV.GetBoneTransform(HumanBodyBones.RightFoot).position, anim = m.Animacao, tecla = true };
    linhas.Add(a);
    med.AppendLine(string.Format(ci, "{0:F4} anim {1} dentroE {2:F4} gapE {3:F4} dentroD {4:F4} gapD {5:F4} dentroCorpo {6:F4} onde {7:F3} {8:F3} {9:F3} tor_e {10:F4} {11:F4} {12:F4} tor_d {13:F4} {14:F4} {15:F4} pos {16:F3} {17:F3} {18:F3}",
      tt, a.anim, dE, gE, dD, gD, dC, oC.x, oC.y, oC.z, a.tE.x, a.tE.y, a.tE.z, a.tD.x, a.tD.y, a.tD.z, jog.transform.position.x, jog.transform.position.y, jog.transform.position.z));
    if (nFoto < 3 && kq % 25 == 12) { nFoto++; ScreenCapture.CaptureScreenshot(PASTA + $"fotos/t17r12_clipe_{clipe}_{nFoto:00}.png"); }
    kq++;
    if (t >= ateT) { teclas = new Key[0]; Resumo(); jog.poseFixa = "idle"; jog.congelado = true; Proximo(jog); }
  }
  static void Resumo() {
    System.IO.File.WriteAllText(PASTA + "med_clipe_" + clipe + ".txt", med.ToString());
    // pular_correndo: só os quadros em que o clipe toca (antes é o correr, depois do pouso o correr de novo — não são deste clipe)
    var A = clipe == "pular_correndo" ? linhas.Where(x => x.anim == clipe).ToList() : linhas; bool ok = A.Count > 10; var sb = new StringBuilder();
    sb.AppendLine($"== {clipe}: {A.Count} quadros a 60 Hz; animações {string.Join(",", A.Select(x => x.anim).Distinct())}; fotos {nFoto}");
    if (!A.Any(x => x.anim == clipe)) { ok = false; sb.AppendLine($"   FALHA: o clipe {clipe} não tocou"); }
    if (clipe == "pular_correndo" && !pulou) { ok = false; sb.AppendLine("   FALHA: não pulou"); }
    foreach (var (nome, f) in new[] { ("pé esq", (System.Func<Amostra, float>)(x => x.dE)), ("pé dir", (System.Func<Amostra, float>)(x => x.dD)), ("corpo", (System.Func<Amostra, float>)(x => x.dC)) }) {
      var val = A.Where(x => !float.IsInfinity(f(x))).ToList();
      if (val.Count == 0) { ok = false; sb.AppendLine($"   {nome}: SEM MALHA VISÍVEL do chão embaixo — não medido FALHA"); continue; }
      var pior = val.OrderByDescending(f).First(); int ruins = val.Count(x => f(x) > TOL_DENTRO); ok = ok && ruins == 0;
      sb.AppendLine($"   {nome}: mais dentro do chão {Mathf.Max(0f, f(pior)) * 1000:F1} mm (t {pior.t:F2} s, {pior.anim}{(nome == "corpo" ? ", vértice " + pior.oC.ToString("F3") : "")}); quadros com algo dentro > 1 mm: {ruins} {(ruins == 0 ? "OK" : "FALHA")}");
    }
    foreach (var (nome, tor, gap) in new[] { ("esq", (System.Func<Amostra, Vector3>)(x => x.tE), (System.Func<Amostra, float>)(x => x.gE)), ("dir", (System.Func<Amostra, Vector3>)(x => x.tD), (System.Func<Amostra, float>)(x => x.gD)) }) {
      var par = new bool[A.Count];
      for (int i = 1; i < A.Count; i++) { var d = tor(A[i]) - tor(A[i - 1]); d.y = 0f; par[i] = d.magnitude * 60f < 0.25f && gap(A[i]) < 0.03f; }
      var aps = new List<string>(); bool okA = true; int i0 = 1, n = 0;
      while (i0 < A.Count) {
        if (!par[i0]) { i0++; continue; }
        int j = i0; while (j < A.Count && par[j]) j++;
        if (j - i0 >= 4) {
          var w = A.Skip(i0).Take(j - i0).ToList(); var p0 = tor(w[0]); float desl = w.Max(x => { var d = tor(x) - p0; d.y = 0f; return d.magnitude; });
          float gmin = w.Min(gap), gmax = w.Max(gap); bool okw = desl <= TOL_DESLIZE && gmin >= -TOL_DENTRO && gmax <= TOL_APOIO; okA = okA && okw; n++;
          if (!okw || aps.Count < 4) aps.Add($"{(okw ? "" : "FORA ")}{w[0].t:F2}–{w[w.Count - 1].t:F2} s: deslize {desl * 100:F1} cm, sola {gmin * 1000:F1}…{gmax * 1000:F1} mm");
        }
        i0 = j;
      }
      ok = ok && okA;
      sb.AppendLine($"   pé {nome} — apoios ({n}): {(n == 0 ? "nenhum (pé no ar o tempo todo)" : string.Join("; ", aps))} {(okA ? "OK" : "FALHA")}");
    }
    sb.AppendLine($"   => {clipe} {(ok ? "PASSOU" : "FALHOU")}");
    res.Append(sb); veredito.Add(ok); nomesV.Add(clipe); Gravar();
  }
  static void Encerrar(PipaVerse.Jogador jog, string motivo) {
    EditorApplication.update -= Q;
    Time.captureDeltaTime = 0f; teclas = new Key[0]; encerrar = true;
    var rg = Rig(); if (rg != null) { rg.retrato = null; rg.yaw = yaw0; rg.pitch = pitch0; rg.distancia = dist0; rg.primeiraPessoa = pp0; }
    Cartao(false);
    if (jog != null) { jog.poseFixa = pose0; jog.congelado = cong0; jog.Teleportar(seedOrig + Vector3.up * 0.05f); jog.facing = facingOrig; jog.transform.rotation = PipaVerse.Tri.Rot(facingOrig); Physics.SyncTransforms(); }
    if (motivo != null) res.AppendLine(motivo);
    bool tudo = motivo == null && veredito.Count == CLIPES.Length && veredito.All(x => x);
    res.AppendLine($"T17_CLIPES={(tudo ? "PASSOU" : "FALHOU")} ({string.Join("; ", nomesV.Select((n, i) => $"{n} {(veredito[i] ? "ok" : "FALHOU")}"))})");
    res.AppendLine($"FIM {System.DateTime.Now:HH:mm:ss}: teclas soltas, relógio devolvido, câmera/cartão devolvidos, poseFixa/congelado como estavam, jogador devolvido a {seedOrig.ToString("F2")}.");
    Gravar();
  }
  static void Gravar() { System.IO.File.WriteAllText(PASTA + "prova_clipes_resumo.txt", res.ToString()); }
}
