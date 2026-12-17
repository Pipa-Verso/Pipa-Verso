// t17 rodada15: conferência só da passada NOVO (o clipe que está no jogo) depois do aplicar da rodada 15. Base: rodada14 (16/11/2026; base rodada13: lugar = só o círculo de 1,5 m + calçadas conhecidas, avatar VISÍVEL na medida) — COMPARAÇÃO no Play (cidade já aberta) dos clipes que FALHARAM na conferência da rodada 12 (02:27):
// cadeira_sentar/sentado/levantar, reacao_cambalear/cair/levantar, pegar_chao (+ recolher como controle, que passou).
// Para cada clipe, no MESMO lugar e do mesmo jeito (Jogador.poseFixa, relógio 1/60, câmera de lado), 3 passadas:
//   NOVO       — o .anim regerado na rodada 11 (Resources/AnimacoesJogadorGenies), PesNoChao como no jogo;
//   NOVO_SEMIK — o mesmo com o PesNoChao do avatar desligado (só nesta passada) → separa clipe × IK;
//   ANTES      — o .anim de ANTES da rodada 11 (cópia temporária em Assets/PipaVerse/Animacoes/t17_comparar/<nome>_antes.anim, posta pelo
//                rodada15/clipes/aplicar.sh comparar), trocado só no dicionário do Personagem do jogador durante a passada (reflexão).
// Mede o mesmo da rodada 12 (malha do corpo e dos pés × malha VISÍVEL do chão; apoio e deslize) e mais: altura do tornozelo, da PONTA
// do pé (osso Toes) e do quadril sobre o chão e o ângulo do pé (calcanhar→ponta × horizontal). Veredito por clipe: NOVO pior / igual /
// melhor que ANTES; e se o defeito some sem o IK (= o PesNoChao causa). Lugar: chão plano com malha visível = colisor num círculo de
// 1,5 m em volta das poses (a rodada 12 caiu no Hall, ao lado de um tapete) e de preferência calçada/praça.
// Linha final T17_COMPARA=<clipe>:<veredito>;…  (não é PASSOU/FALHOU: é o diagnóstico (a)/(b)/(c) que o coordenador pediu).
using UnityEngine; using UnityEditor; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel;
using System.Collections.Generic; using System.Linq; using System.Text; using System.Reflection;
public static class Script {
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t17_andar/rodada15/clipes/";
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
  const int MASK = ~((1 << 8) | (1 << 9) | (1 << 10) | (1 << 11) | (1 << 12));
  const float CAM_ALT = 0.8f, CAM_DIST = 3.2f, CAMINHO = 1.5f;   // r14: a comparação só precisa do círculo de 1,5 m
  const float TOL_DENTRO = 0.001f, TOL_APOIO = 0.008f, TOL_DESLIZE = 0.010f;
  static readonly string[] CLIPES = { "recolher", "cadeira_sentar", "cadeira_sentado", "cadeira_levantar", "reacao_cambalear", "reacao_cair", "reacao_levantar", "pegar_chao" };
  static readonly string[] VAR = { "NOVO" };   // r15: só como fica no jogo (depois do IK bloqueado em cadeira_*/reacao_*)
  const string COMPARAR = "Assets/PipaVerse/Animacoes/t17_comparar/";
  static (string c, string v)[] RUNS => CLIPES.SelectMany(c => VAR.Select(v => (c, v))).ToArray();
  static string variante; static AnimationClip clipOrig; static System.Func<bool> ativoOrig; static PipaVerse.PesNoChao pesJ;
  static readonly Dictionary<string, Dictionary<string, (float dentro, float desl, float tornMin, float pontaMin, float angMin)>> tab = new Dictionary<string, Dictionary<string, (float, float, float, float, float)>>();
  static Dictionary<string, AnimationClip> PorNome(PipaVerse.Personagem m) => typeof(PipaVerse.Personagem).GetField("porNome", F).GetValue(m) as Dictionary<string, AnimationClip>;
  static void Devolver(PipaVerse.Jogador jog) {
    if (clipOrig != null && jog != null && jog.personagem != null) { var d = PorNome(jog.personagem); if (d != null) d[clipe] = clipOrig; }
    clipOrig = null;
    if (pesJ != null) { pesJ.ativo = ativoOrig; pesJ = null; }
  }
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
  static readonly string[] PROIBIDO = { "canteiro", "grama", "grass", "terra", "jardim", "agua", "água", "rua", "asfalt", "hall", "tapete", "interior" };
  static bool Proibido(Collider c) { if (c == null) return true; var n = (c.name + " " + (c.transform.parent != null ? c.transform.parent.name : "")).ToLowerInvariant(); return PROIBIDO.Any(x => n.Contains(x) && !(x == "terra" && n.Contains("terrac"))); }

  // ---------------------------------------------------------------- lugar: 14 m retos, planos (±2 cm), malha visível = colisor, livre, seco
  static bool AcharLugar(Vector3 seed) {
    var cand = new List<(Vector3 p, float d)>();
    foreach (var ex in new[] { seed, new Vector3(4.00f, 0.16f, 74.50f), new Vector3(769.98f, 0.12f, 82.63f) })   // r14: calçadas já usadas
      if (Chao(ex + Vector3.up * 1f, 0f, 3f, out var he) && !Proibido(he.collider)) cand.Add((he.point, -1f));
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
        for (int k = 0; k < 16 && ok; k++) for (float rr = 0.5f; rr <= 1.51f && ok; rr += 0.5f) {
          var q = p + Quaternion.Euler(0f, k * 22.5f, 0f) * Vector3.forward * rr;
          if (!Chao(q, 0.5f, 0.5f, out var hq) || Mathf.Abs(hq.point.y - p.y) > 0.01f || Proibido(hq.collider)) { ok = false; break; }
          float yq = TopoVisivel(q + Vector3.up * 0.02f); if (float.IsNaN(yq) || Mathf.Abs(yq - hq.point.y) > 0.01f) ok = false;
        }
        if (!ok) continue;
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
    foreach (var f in System.IO.Directory.GetFiles(PASTA + "fotos", "t17r15_clipe_*.png")) System.IO.File.Delete(f);
    res.Clear(); res.AppendLine($"t17 rodada15 conferência (NOVO, como no jogo) NOVO × NOVO sem IK × ANTES {System.DateTime.Now:HH:mm:ss}; jogador em {jog.transform.position.ToString("F2")}");
    seedOrig = jog.transform.position; facingOrig = jog.facing; cong0 = jog.congelado; pose0 = jog.poseFixa;
    if (!AcharLugar(seedOrig)) { res.AppendLine("T17_CLIPES=FALHOU (nenhum círculo plano de 1,5 m, livre e seco até 60 m nem nas calçadas conhecidas; jogador não foi movido)"); res.AppendLine("FIM"); Gravar(); return res.ToString(); }
    var m = jog.personagem;
    foreach (var c in CLIPES) res.AppendLine($"  {c}: {(m != null && m.Tem(c) ? $"{m.Duracao(c):F2} s" : "o jogador NÃO tem o clipe")}; ANTES {(AssetDatabase.LoadAssetAtPath<AnimationClip>(COMPARAR + c + "_antes.anim") != null ? "achado" : "NÃO ACHADO (rode aplicar.sh comparar)")}");
    tab.Clear();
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
    Devolver(jog);
    idx++; fase = 0; nFoto = 0; kq = 0; med.Clear(); linhas.Clear(); teclas = new Key[0]; pulou = viuPulo = false;
    if (idx >= RUNS.Length) return;
    clipe = RUNS[idx].c; variante = RUNS[idx].v;
    jog.poseFixa = "idle"; jog.congelado = true;
    jog.Teleportar(S + Vector3.up * 0.05f); jog.facing = PipaVerse.Tri.YawDe(dirC); jog.transform.rotation = PipaVerse.Tri.Rot(jog.facing); Physics.SyncTransforms();
    ateT = Time.time + 0.8f;
  }
  struct Amostra { public float t, dE, gE, dD, gD, dC, torn, ponta, ang, quad; public Vector3 tE, tD, oC; public string anim; public bool tecla; }
  static readonly List<Amostra> linhas = new List<Amostra>();
  static void Q() {
    var jog = PipaVerse.Jogador.Atual;
    if (!Application.isPlaying || jog == null) { Encerrar(null, "ABORTADO: Play parou no meio"); return; }
    float t = Time.time; if (t == ultT) return; ultT = t;
    if (idx >= RUNS.Length) { Encerrar(jog, null); return; }
    Segurar();
    var m = jog.personagem; var an = m != null ? m.Animator : null;
    // rodada14: o avatar VISÍVEL (há dois PesNoChao com raiz = jogador: o do motor escondido e o do Genies) — Animator humano com mais
    // malha ligada que a câmera vê; o PesNoChao é o desse Animator
    Animator anV = null; { int melhor = -1; foreach (var an0 in jog.GetComponentsInChildren<Animator>()) { if (!an0.isHuman || !an0.gameObject.activeInHierarchy) continue;
      int nv = an0.GetComponentsInChildren<SkinnedMeshRenderer>().Where(s => s.enabled && s.isVisible && s.sharedMesh != null).Sum(s => s.sharedMesh.vertexCount); if (nv > melhor) { melhor = nv; anV = an0; } } }
    var pes = Object.FindObjectsByType<PipaVerse.PesNoChao>(FindObjectsSortMode.None).FirstOrDefault(p => p.raiz == jog.transform && anV != null && (anV.transform.IsChildOf(p.transform) || p.transform.IsChildOf(anV.transform)));
    if (anV == null) anV = an;
    if (m == null || anV == null || !m.Tem(clipe)) { res.AppendLine($"== {clipe} [{variante}]: NÃO TOCOU (o jogador não tem o clipe / sem avatar) FALHA"); veredito.Add(false); nomesV.Add(clipe); Gravar(); Proximo(jog); return; }
    if (fase == 0) {
      if (t < ateT) return;
      EscolherVertices(anV); fase = 1; t0 = t;
      if (clipe == "pular_correndo") { jog.poseFixa = null; jog.congelado = false; teclas = new[] { Key.D, Key.LeftShift }; ateT = t + 8f; }
      else {
        if (variante == "ANTES") {
          var ca = AssetDatabase.LoadAssetAtPath<AnimationClip>(COMPARAR + clipe + "_antes.anim"); var dic = PorNome(m);
          if (ca == null || dic == null || !dic.ContainsKey(clipe)) { res.AppendLine($"== {clipe} [ANTES]: sem a cópia de antes em {COMPARAR} — pulado"); fase = 0; Proximo(jog); return; }
          clipOrig = dic[clipe]; dic[clipe] = ca;
        }
        if (variante == "NOVO_SEMIK" && pes != null) { pesJ = pes; ativoOrig = pes.ativo; pes.ativo = () => false; }
        jog.poseFixa = clipe; float d = m.Duracao(clipe); ateT = t + Mathf.Clamp(d, 1f, 4f) + 0.3f;
      }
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
    float chao0 = TopoVisivel(S + Vector3.up * 0.05f);
    foreach (var lado in new[] { "Left", "Right" }) {
      var pe = anV.GetBoneTransform(lado == "Left" ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot); var po = anV.GetBoneTransform(lado == "Left" ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes);
      if (pe == null || po == null) continue; var v = po.position - pe.position; float ang = Mathf.Atan2(v.y, new Vector2(v.x, v.z).magnitude) * Mathf.Rad2Deg;
      a.torn = Mathf.Min(a.torn == 0f ? 9f : a.torn, pe.position.y - chao0); a.ponta = Mathf.Min(a.ponta == 0f ? 9f : a.ponta, po.position.y - chao0); a.ang = Mathf.Min(a.ang == 0f ? 90f : a.ang, ang);
    }
    var hq0 = anV.GetBoneTransform(HumanBodyBones.Hips); a.quad = hq0 != null ? hq0.position.y - chao0 : 0f;
    linhas.Add(a);
    med.AppendLine(string.Format(ci, "{0:F4} anim {1} dentroE {2:F4} gapE {3:F4} dentroD {4:F4} gapD {5:F4} dentroCorpo {6:F4} onde {7:F3} {8:F3} {9:F3} tor_e {10:F4} {11:F4} {12:F4} tor_d {13:F4} {14:F4} {15:F4} pos {16:F3} {17:F3} {18:F3}",
      tt, a.anim, dE, gE, dD, gD, dC, oC.x, oC.y, oC.z, a.tE.x, a.tE.y, a.tE.z, a.tD.x, a.tD.y, a.tD.z, jog.transform.position.x, jog.transform.position.y, jog.transform.position.z) +
      string.Format(ci, " tornozelo_min {0:F4} ponta_min {1:F4} angpe_min {2:F1} quadril {3:F4} ik {4}", a.torn, a.ponta, a.ang, a.quad, pes != null && pes.ativo != null ? (pes.ativo() ? 1 : 0) : -1));
    if (nFoto < 3 && kq % 25 == 12) { nFoto++; ScreenCapture.CaptureScreenshot(PASTA + $"fotos/t17r15_clipe_{clipe}_{variante}_{nFoto:00}.png"); }
    kq++;
    if (t >= ateT) { teclas = new Key[0]; Resumo(); jog.poseFixa = "idle"; jog.congelado = true; Proximo(jog); }
  }
  static void Resumo() {
    System.IO.File.WriteAllText(PASTA + "med_clipe_" + clipe + "_" + variante + ".txt", med.ToString());
    // pular_correndo: só os quadros em que o clipe toca (antes é o correr, depois do pouso o correr de novo — não são deste clipe)
    var A = clipe == "pular_correndo" ? linhas.Where(x => x.anim == clipe).ToList() : linhas; bool ok = A.Count > 10; var sb = new StringBuilder();
    sb.AppendLine($"== {clipe} [{variante}]: {A.Count} quadros a 60 Hz; animações {string.Join(",", A.Select(x => x.anim).Distinct())}; fotos {nFoto}");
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
    float dMax = A.Count == 0 ? 0f : A.Max(x => Mathf.Max(float.IsInfinity(x.dE) ? 0f : x.dE, float.IsInfinity(x.dD) ? 0f : x.dD, float.IsInfinity(x.dC) ? 0f : x.dC));
    float deslMax = 0f; foreach (var ln in sb.ToString().Split('\n')) foreach (System.Text.RegularExpressions.Match mm in System.Text.RegularExpressions.Regex.Matches(ln, @"deslize ([0-9.,]+) cm")) deslMax = Mathf.Max(deslMax, float.Parse(mm.Groups[1].Value.Replace(',', '.'), ci) / 100f);
    float tMin = A.Count == 0 ? 0f : A.Min(x => x.torn), pMin = A.Count == 0 ? 0f : A.Min(x => x.ponta), angMin = A.Count == 0 ? 0f : A.Min(x => x.ang), qMin = A.Count == 0 ? 0f : A.Min(x => x.quad);
    sb.AppendLine($"   tornozelo mais baixo {tMin * 1000:F0} mm, ponta do pé mais baixa {pMin * 1000:F0} mm, pé mais apontado para baixo {angMin:F0}°, quadril mais baixo {qMin * 1000:F0} mm sobre o chão");
    sb.AppendLine($"   => {clipe} [{variante}] {(ok ? "PASSOU" : "FALHOU")} (pior dentro {Mathf.Max(0f, dMax) * 1000:F1} mm, pior deslize {deslMax * 100:F1} cm)");
    if (!tab.ContainsKey(clipe)) tab[clipe] = new Dictionary<string, (float, float, float, float, float)>();
    tab[clipe][variante] = (Mathf.Max(0f, dMax), deslMax, tMin, pMin, angMin);
    res.Append(sb); veredito.Add(ok); nomesV.Add(clipe + "[" + variante + "]"); Gravar();
  }
  static void Encerrar(PipaVerse.Jogador jog, string motivo) {
    EditorApplication.update -= Q;
    Devolver(jog);
    Time.captureDeltaTime = 0f; teclas = new Key[0]; encerrar = true;
    var rg = Rig(); if (rg != null) { rg.retrato = null; rg.yaw = yaw0; rg.pitch = pitch0; rg.distancia = dist0; rg.primeiraPessoa = pp0; }
    Cartao(false);
    if (jog != null) { jog.poseFixa = pose0; jog.congelado = cong0; jog.Teleportar(seedOrig + Vector3.up * 0.05f); jog.facing = facingOrig; jog.transform.rotation = PipaVerse.Tri.Rot(facingOrig); Physics.SyncTransforms(); }
    if (motivo != null) res.AppendLine(motivo);
    // diagnóstico por clipe: (b) NOVO pior que ANTES | (c) já existia (ANTES igual ou pior) | IK = some sem o PesNoChao | ok
    var diag = new List<string>();
    foreach (var c in CLIPES) {
      if (!tab.TryGetValue(c, out var tv) || !tv.ContainsKey("NOVO")) { diag.Add($"{c}:sem medida"); continue; }
      var n = tv["NOVO"]; string v;
      bool okN = n.dentro <= TOL_DENTRO && n.desl <= TOL_DESLIZE;
      if (okN) v = "ok";
      else {
        var parts = new List<string>();
        if (tv.TryGetValue("NOVO_SEMIK", out var si) && si.dentro + 0.002f < n.dentro) parts.Add($"IK piora ({n.dentro * 1000:F0}→{si.dentro * 1000:F0} mm sem IK)");
        if (tv.TryGetValue("ANTES", out var an)) {
          if (n.dentro > an.dentro + 0.003f || n.desl > an.desl + 0.005f) parts.Add($"(b) NOVO PIOR que ANTES (dentro {n.dentro * 1000:F0}×{an.dentro * 1000:F0} mm, deslize {n.desl * 100:F1}×{an.desl * 100:F1} cm)");
          else parts.Add($"(c) já existia: ANTES dentro {an.dentro * 1000:F0} mm, deslize {an.desl * 100:F1} cm × NOVO {n.dentro * 1000:F0} mm, {n.desl * 100:F1} cm");
        } else parts.Add("sem ANTES");
        v = string.Join(" + ", parts);
      }
      diag.Add($"{c}:{v}");
      res.AppendLine($"  DIAGNÓSTICO {c}: {v}");
    }
    res.AppendLine("T17_COMPARA=" + string.Join("; ", diag));
    res.AppendLine("T17_PIORES=" + string.Join(" ", diag.Where(d => d.Contains("(b)")).Select(d => d.Split(':')[0])));
    res.AppendLine("T17_CLIPES15=" + (diag.Count == CLIPES.Length && diag.All(d => d.EndsWith(":ok")) ? "PASSOU" : "FALHOU (" + string.Join(" ", diag.Where(d => !d.EndsWith(":ok")).Select(d => d.Split(':')[0])) + ")"));
    res.AppendLine($"FIM {System.DateTime.Now:HH:mm:ss}: teclas soltas, relógio devolvido, câmera/cartão devolvidos, poseFixa/congelado como estavam, jogador devolvido a {seedOrig.ToString("F2")}.");
    Gravar();
  }
  static void Gravar() { System.IO.File.WriteAllText(PASTA + "prova_compara_resumo.txt", res.ToString()); }
}
