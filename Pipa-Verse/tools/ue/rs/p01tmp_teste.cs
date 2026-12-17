// 23/11/2026 (P01, Eduardo: "pra subir essa rampinha aqui ele não tem força, tem que vir muito embalado pra ele conseguir e quase
// não sobe"; "não consigo fazer nada na pista porque a jogabilidade tá horrível"). Pente fino em TODOS os obstáculos da pista da
// Praça (Perto_13_1/Pista_skate), de skate e de bike. Teste em Play (cidade por setores).
// ARG = "nome veic obj eixo sinal lat modo valor cam"
//   veic = skate | bike; obj = Skate_funbox | Skate_bowl | Skate_quarter_leste | ... (nome do objeto da pista)
//   eixo = x | z (eixo do mundo do percurso); sinal = p | n (sentido + ou −); lat = deslocamento lateral do centro (m)
//   modo = W | WS  → parte parado 'valor' m antes da borda e SEGURA a tecla o percurso inteiro (como o jogador)
//          vel     → parte a 3 m da borda já com 'valor' m/s, sem tecla (só a física)
//   cam  = tras (como o jogador vê) | lado
// Mede a cada quadro: posição ao longo do percurso, altura acima do chão plano, velocidade, rampa/ar, folga rodas×chão e pé×shape
// (skate), batidas/rebotes/degraus/destravadas, quedas. Fotos a cada 0,25 s sobre o obstáculo.
using UnityEngine; using UnityEditor; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel; using System.Linq; using System.Reflection; using System.Collections.Generic;
public static class Script {
  const string ARG = "p01s6_skate_quarter_sul_zn_W_4_video skate Skate_quarter_sul z n 0 W 4 video";
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01_skate_rampa/medidas/";
  const string FOTOS = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-23/p01_skate_rampa/";
  static bool pulaSair; static string nome, veic, objNome, modo, cam; static float valor, lat; static int fase; static double t0, tFase, tFoto, tParado;
  static System.Text.StringBuilder log = new System.Text.StringBuilder(), csv = new System.Text.StringBuilder();
  static Key[] teclas = new Key[0]; static PipaVerse.Jogador j; static PipaVerse.Skate sk; static PipaVerse.Pedalar pd; static PipaVerse.Skateboard board; static PipaVerse.Bicicleta bike;
  static Vector3 dir, entrada, inicio; static float meia, yChao, hMin, hMax, vBorda = float.NaN, vMinSobre = 99, vSaida = float.NaN, sMax = -99, folgaMin = 9, folgaMax = -9, peMin = 9, peMax = -9, vMaxSobre;
  static int fotoN, nShape, nRampa, nHop, r0, rb0, ds0, dt0, nFolgaRuim, nPeRuim, nPe; static float imp0; static bool caiu, cruzou, voltou, travou; static string shapeEm = "";
  // LEI do CLAUDE.md (14–15/10/2026): pé×shape ≤ 1 mm; tornozelo: ponta do pé ≤ 20° p/ cima e ≤ 35° p/ baixo (em relação ao repouso
  // em pé), pé fora do plano da perna ≤ 45°; joelho 0…140°. Medido em TODO quadro sobre o obstáculo, nas duas pernas.
  static Transform[] osso; static float[] tornRep = new float[2]; static float tornCimaMax, tornBaixoMax, planoMax, joelhoMin, joelhoMax; static int nJuntaRuim, nPeFlutua, nJunta;
  static Quaternion[] peRep = new Quaternion[2]; static float giroMax;
  /// <summary>LEI: giro (°, com sinal) do pé em volta do eixo da canela desde o repouso em pé (inversão/eversão): parte "twist" de
  /// (pé no referencial da canela) × repouso⁻¹, em volta do eixo joelho→tornozelo. Limite ±30°.</summary>
  static float GiroPe(int k) {
    var canela = osso[k * 4 + 1]; var pe = osso[k * 4 + 2]; if (canela == null || pe == null) return float.NaN;
    var rel = Quaternion.Inverse(canela.rotation) * pe.rotation; var d = rel * Quaternion.Inverse(peRep[k]);
    if (d.w < 0f) { d.x = -d.x; d.y = -d.y; d.z = -d.z; d.w = -d.w; }
    var eixo = (Quaternion.Inverse(canela.rotation) * (pe.position - canela.position)).normalized;
    float pr = Vector3.Dot(new Vector3(d.x, d.y, d.z), eixo);
    return 2f * Mathf.Atan2(pr, d.w) * Mathf.Rad2Deg;
  }
  // LEI item 4 — MEMBRO×CORPO: malha assada (BakeMesh × localToWorldMatrix) de todas as malhas com pele do avatar; cada vértice é da
  // região do osso de maior peso. Braços/mãos × tronco/quadril; cada perna × a outra perna. "Dentro" = mais de 5 mm atrás da face
  // (pela normal) do vértice mais perto da região-alvo, procurado até 4 cm (grade de 3 cm). Na raiz do membro (ombro até 10 cm,
  // virilha até 18 cm do quadril) a pele encosta por natureza e fica fora da conta.
  static List<SkinnedMeshRenderer> smrs; static List<int[]> regioes; static List<string[]> ossoV; static readonly List<string> cOsso = new List<string>(); static readonly List<string> cMalha = new List<string>(); static Mesh assada; static int nMembroQ; static float membroProf; static string membroOnde = "";
  static readonly List<Vector3> vb = new List<Vector3>(), nb = new List<Vector3>();
  static readonly List<Vector3> cPos = new List<Vector3>(), cNor = new List<Vector3>(); static readonly List<int> cReg = new List<int>();
  static readonly Dictionary<Vector3Int, List<int>> grade = new Dictionary<Vector3Int, List<int>>();
  const int R_NADA = 0, R_TRONCO = 1, R_BRACO = 2, R_PERNA_E = 3, R_PERNA_D = 4;
  static Transform[] osso2; static int nParadoQ;
  // 24/11 (item 9, chão único): roda × CHÃO REAL (ChaoMundo.Medir na vertical de cada roda). No plano (as rodas no mesmo plano
  // horizontal, rolando, fora do ar e da rampa): folga ≤ 10 mm; enterrada = qualquer roda > 1 mm abaixo do chão real.
  static float chaoMin = 9f, chaoMax = -9f, pendT, pendS, pendMm; static int nChaoPlano, nFlutua, nEnterra, nSaidaQuina, pendFlut;
  static bool RodasChaoReal(out float mn, out float mx, out bool plano) {
    mn = 9f; mx = -9f; plano = true; int n = 0; float y0 = float.NaN;
    var pts = new System.Collections.Generic.List<Vector3>(); Transform dono;
    if (veic == "skate") { if (board == null) return false; dono = board.transform; var bt = board.transform; var b0 = bt.position - bt.up * board.AlturaOrigem; foreach (var pr in board.PosRodas) pts.Add(b0 + bt.rotation * pr); }
    else { if (bike == null) return false; dono = bike.transform; var eixoB = bike.transform.right; var baixo = Vector3.ProjectOnPlane(Vector3.down, eixoB); baixo = baixo.sqrMagnitude > 1e-6f ? baixo.normalized : Vector3.down;   // 24/11 V3: círculo inclinado
      foreach (var rd in bike.GetComponentsInChildren<Renderer>().Where(x => x.name.Contains("Wheel"))) pts.Add(rd.bounds.center + baixo * PipaVerse.Bicicleta.RAIO_RODA); }
    foreach (var q in pts) {
      if (!PipaVerse.ChaoMundo.Medir(q, dono, out float y, out var nrm, out var col, 0.3f) || y < q.y - 1f) { plano = false; continue; }
      if (col != null && (col.GetComponentInParent<PipaVerse.Jogador>() || col.GetComponentInParent<PipaVerse.Skateboard>() || col.GetComponentInParent<PipaVerse.Bicicleta>())) { plano = false; continue; }
      float g = q.y - y; mn = Mathf.Min(mn, g); mx = Mathf.Max(mx, g); n++;
      if (nrm.y < 0.995f) plano = false; if (float.IsNaN(y0)) y0 = y; else if (Mathf.Abs(y - y0) > 0.01f) plano = false;
    }
    if (n < 2) plano = false; return n > 0;
  } static float rodaBikeMin = 9f; static int nRodaBikeDentro, nB1, nAmostras, nFotoCarga; static string fotoPendente = ""; static double tQuadroAnt = -1, dtMax; static readonly System.Collections.Generic.Dictionary<Canvas, int> dispAntes = new System.Collections.Generic.Dictionary<Canvas, int>(); static double tFotoPendente; static readonly System.Collections.Generic.List<Canvas> uiDesligada = new System.Collections.Generic.List<Canvas>(); static string rodaPior = "";
  static string RodasAltura() { if (bike == null) return ""; var sb = new System.Text.StringBuilder(" |");
    var eixoB = bike.transform.right; var baixo = Vector3.ProjectOnPlane(Vector3.down, eixoB).normalized;
    foreach (var rd in bike.GetComponentsInChildren<Renderer>().Where(x => x.name.Contains("Wheel"))) { var q = rd.bounds.center + baixo * PipaVerse.Bicicleta.RAIO_RODA;
      if (PipaVerse.ChaoMundo.Medir(q, bike.transform, out float y, out var nrm, out var col, 0.3f)) sb.AppendFormat(IC, " {0}: {1:0.0} mm sobre '{2}'", rd.name, (q.y - y) * 1000f, col != null ? col.name : "-"); }
    return sb.ToString(); }
  static string EstadoBike() { if (bike == null || pd == null) return ""; var e = bike.transform.eulerAngles; float pitch = Mathf.DeltaAngle(0f, e.x), roll = Mathf.DeltaAngle(0f, e.z);
    var tp = pd.GetType(); System.Func<string, object> F = n => { var f = tp.GetField(n, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance); return f != null ? f.GetValue(pd) : "?"; };
    string extra = "";
    if (F("naRampa") is bool nr && nr && F("rampaOrigem") is Vector3 ro && F("rampaRot") is Quaternion rr)   // V4: o que o TirarRodasDaMalha conferiu × o que foi desenhado
      extra = string.Format(IC, ", origem da rampa × bike {0:0.0} mm, rotação da rampa × bike {1:0.0}°, giroVis {2}, rH {3}", (ro - bike.transform.position).magnitude * 1000f, Quaternion.Angle(rr, bike.transform.rotation), F("giroVis"), F("rH"));
    string ponto = "";
    if (rodaPior != "") foreach (var rd in bike.GetComponentsInChildren<Renderer>().Where(x => x.name == rodaPior)) {   // V4: o ponto mais fundo da roda pior (peça, ponto, normal)
      var c = rd.bounds.center; var vt = bike.transform; float R = PipaVerse.Bicicleta.RAIO_RODA, best = 9f; RaycastHit hb = default;
      for (int k = -16; k <= 16; k++) { float th = k * 5f * Mathf.Deg2Rad; var d = (-vt.up * Mathf.Cos(th) + vt.forward * Mathf.Sin(th)).normalized;
        foreach (var h in Physics.RaycastAll(c, d, R + 0.3f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) { if (Ignora(h.collider)) continue; if (h.distance < best) { best = h.distance; hb = h; } } }
      if (hb.collider != null) ponto = string.Format(IC, ", mais fundo em '{0}' ponto ({1:0.000},{2:0.000},{3:0.000}) normal ({4:0.00},{5:0.00},{6:0.00})", hb.collider.name, hb.point.x, hb.point.y, hb.point.z, hb.normal.x, hb.normal.y, hb.normal.z);
    }
    return string.Format(IC, " | roda {0}, arfagem {1:0.0}°, rolagem {2:0.0}°, naRampa={3}, vert={4}, cc.chão={5}", rodaPior, pitch, roll, F("naRampa"), F("rampaVert"), pd.GetComponent<CharacterController>() != null && pd.GetComponent<CharacterController>().isGrounded) + extra + ponto; }
  /// <summary>Bike: folga de cada roda até a malha (leque de raios no plano da roda, como o teste do T32); negativo = dentro.</summary>
  static float FolgaRodasBike() {
    if (bike == null) return float.NaN; var vt = bike.transform; float R = PipaVerse.Bicicleta.RAIO_RODA, mn = 9f; bool algum = false;
    foreach (var rd in bike.GetComponentsInChildren<Renderer>().Where(x => x.name.Contains("Wheel"))) {
      var c = rd.bounds.center; float best = 9f;
      for (int k = -16; k <= 16; k++) { float th = k * 5f * Mathf.Deg2Rad; var d = (-vt.up * Mathf.Cos(th) + vt.forward * Mathf.Sin(th)).normalized;
        foreach (var h in Physics.RaycastAll(c, d, R + 0.3f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) { if (Ignora(h.collider)) continue; best = Mathf.Min(best, h.distance); } }
      if (best < 9f) { if (best - R < mn) rodaPior = rd.name; mn = Mathf.Min(mn, best - R); algum = true; }
    }
    return algum ? mn : float.NaN;
  } static float shapeProfMax; static int nShapeProf;
  /// <summary>SHAPE×OBJETO: o quanto o baixo do shape (3 cm acima do plano das rodas, com o kick do nose/tail a 20° depois dos
  /// eixos) entra no cenário, sondando de cima em 17 pontos da linha do meio e das bordas (m; 0 = nada dentro).</summary>
  static float ShapeDentro() {
    if (board == null) return 0f; var bt = board.transform; var base0 = bt.position - bt.up * board.AlturaOrigem; float meioE = board.EntreEixos * 0.5f, pior = 0f;
    foreach (float x in new[] { -0.08f, 0f, 0.08f })
      for (int k = -8; k <= 8; k++) {
        float z = board.CentroRodas.z + k * (meioE + 0.2f) / 8f; float alem = Mathf.Max(0f, Mathf.Abs(z - board.CentroRodas.z) - meioE - 0.05f);
        var q = base0 + bt.right * x + bt.forward * z + bt.up * (0.03f + alem * 0.364f);
        foreach (var h in Physics.RaycastAll(q + bt.up * 0.25f, -bt.up, 0.25f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore))
          if (!Ignora(h.collider) && h.distance > 0f) pior = Mathf.Max(pior, 0.25f - h.distance);
      }
    return pior;
  } static float distRig = -1f;
  static int Regiao(string b) {
    if (b.Contains("Hips") || b.Contains("Spine") || b.Contains("Chest")) return R_TRONCO;
    if (b.Contains("Hand") || b.Contains("Arm")) return R_BRACO;
    if (b.Contains("Leg") || b.Contains("Foot") || b.Contains("Toe")) return b.Contains("Left") ? R_PERNA_E : R_PERNA_D;
    return R_NADA;
  }
  static void PrepararCorpo() {
    smrs = new List<SkinnedMeshRenderer>(); regioes = new List<int[]>(); ossoV = new List<string[]>(); if (assada == null) assada = new Mesh();
    foreach (var s in j.GetComponentsInChildren<SkinnedMeshRenderer>(false)) {
      if (s.sharedMesh == null || !s.enabled || s.bones == null || s.bones.Length == 0 || !s.sharedMesh.isReadable) continue;
      if (!s.name.StartsWith("AvatarBase")) continue;   // só a PELE do corpo: roupas/mochila se cruzam entre si até em pé parado (controle: 23,5 mm calça×calça)
      var bw = s.sharedMesh.boneWeights; if (bw == null || bw.Length != s.sharedMesh.vertexCount) continue;
      var rg = new int[bw.Length]; var on = new string[bw.Length];
      for (int i = 0; i < bw.Length; i++) { int bi = bw[i].boneIndex0; on[i] = bi >= 0 && bi < s.bones.Length && s.bones[bi] != null ? s.bones[bi].name : ""; rg[i] = on[i] != "" ? Regiao(on[i]) : R_NADA; }
      smrs.Add(s); regioes.Add(rg); ossoV.Add(on);
    }
    L($"MEMBRO×CORPO: {smrs.Count} malhas com pele ({string.Join(", ", smrs.Select(x => x.name + ":" + x.sharedMesh.vertexCount))})");
  }
  static void MembroCorpo(float t, float s) {
    if (smrs == null || smrs.Count == 0) return;
    cPos.Clear(); cNor.Clear(); cReg.Clear(); cOsso.Clear(); cMalha.Clear();
    for (int k = 0; k < smrs.Count; k++) {
      var smr = smrs[k]; if (smr == null || !smr.gameObject.activeInHierarchy) continue;
      smr.BakeMesh(assada); assada.GetVertices(vb); assada.GetNormals(nb); var m = smr.transform.localToWorldMatrix; var rg = regioes[k];
      for (int i = 0; i < vb.Count && i < rg.Length && i < nb.Count; i++) { if (rg[i] == R_NADA) continue; cPos.Add(m.MultiplyPoint3x4(vb[i])); cNor.Add(m.MultiplyVector(nb[i]).normalized); cReg.Add(rg[i]); cOsso.Add(ossoV[k][i]); cMalha.Add(smr.name); }
    }
    const float C = 0.03f; foreach (var l in grade.Values) l.Clear();
    for (int i = 0; i < cPos.Count; i++) { var c = Vector3Int.FloorToInt(cPos[i] / C); if (!grade.TryGetValue(c, out var l)) grade[c] = l = new List<int>(); l.Add(i); }
    var longe = Vector3.one * 1e6f;
    Vector3 ombroE = osso2[0] ? osso2[0].position : longe, ombroD = osso2[1] ? osso2[1].position : longe, quadril = osso2[2] ? osso2[2].position : longe;
    float pior = 0f; string onde = "";
    for (int i = 0; i < cPos.Count; i++) {
      int ri = cReg[i]; if (ri == R_TRONCO) continue;
      var p = cPos[i];
      if (ri == R_BRACO && (Vector3.Distance(p, ombroE) < 0.10f || Vector3.Distance(p, ombroD) < 0.10f)) continue;
      if (ri != R_BRACO && Vector3.Distance(p, quadril) < 0.18f) continue;
      var c0 = Vector3Int.FloorToInt(p / C); float melhor = 0.04f * 0.04f; int achou = -1;
      for (int dx = -1; dx <= 1; dx++) for (int dy = -1; dy <= 1; dy++) for (int dz = -1; dz <= 1; dz++)
        if (grade.TryGetValue(c0 + new Vector3Int(dx, dy, dz), out var l)) foreach (int q in l) {
          int rq = cReg[q]; bool alvo = ri == R_BRACO ? rq == R_TRONCO : rq == (ri == R_PERNA_E ? R_PERNA_D : R_PERNA_E);
          if (!alvo) continue; float d2 = (cPos[q] - p).sqrMagnitude; if (d2 < melhor) { melhor = d2; achou = q; } }
      if (achou < 0) continue;
      float prof = -Vector3.Dot(p - cPos[achou], cNor[achou]);
      if (prof > 0.005f && prof > pior) { pior = prof; onde = (ri == R_BRACO ? "braço/mão" : "perna") + "×" + (cReg[achou] == R_TRONCO ? "tronco/quadril" : "outra perna") + string.Format(IC, " [{0}/{1} × {2}/{3}, {4:0.00} m acima do quadril]", cMalha[i], cOsso[i], cMalha[achou], cOsso[achou], p.y - quadril.y); }
    }
    if (pior > 0f) { nMembroQ++; if (pior > membroProf) { membroProf = pior; membroOnde = onde; } if (nMembroQ <= 5) L(string.Format(IC, "  MEMBRO DENTRO t={0:0.00} s={1:0.00}: {2} {3:0.0} mm | pés (linha tornozelo→ponta) a {4:0.0} mm; AfastarPes agiu {5}×", t, s, onde, pior * 1000f, DistPes() * 1000f, Afastados())); }
  }
  static float DistPes() {
    if (osso == null || osso[2] == null || osso[3] == null || osso[6] == null || osso[7] == null) return float.NaN;
    Vector3 La = osso[2].position, Lb = osso[3].position + (osso[3].position - osso[2].position).normalized * 0.06f, Ra = osso[6].position, Rb = osso[7].position + (osso[7].position - osso[6].position).normalized * 0.06f;
    float d = float.MaxValue;
    for (int k = 0; k <= 8; k++) { var a = Vector3.Lerp(La, Lb, k / 8f); var ab = Rb - Ra; float tt = Mathf.Clamp01(Vector3.Dot(a - Ra, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude)); d = Mathf.Min(d, (a - (Ra + ab * tt)).magnitude); }
    return d;
  }
  static int Afastados() { var f = typeof(PipaVerse.Skate).GetField("PesAfastados"); return f != null && sk != null ? (int)f.GetValue(sk) : -1; }
  static Transform O(string n) { foreach (var x in j.GetComponentsInChildren<Transform>(true)) if (x.name == n) return x; return null; }
  static bool Perna(int k, out float torn, out float plano, out float joelho) {
    torn = plano = joelho = float.NaN; if (osso == null || osso[k * 4] == null || osso[k * 4 + 3] == null) return false;
    var vCoxa = osso[k * 4 + 1].position - osso[k * 4].position; var vCanela = osso[k * 4 + 2].position - osso[k * 4 + 1].position; var vPe = osso[k * 4 + 3].position - osso[k * 4 + 2].position;
    torn = Vector3.Angle(vCanela, vPe); joelho = Vector3.Angle(vCoxa, vCanela);
    var nPl = Vector3.Cross(vCoxa, vCanela); plano = nPl.sqrMagnitude > 1e-5f && joelho > 8f ? Mathf.Asin(Mathf.Clamp(Vector3.Dot(vPe.normalized, nPl.normalized), -1f, 1f)) * Mathf.Rad2Deg : 0f;
    return true;
  }
  // 23/11: o teclado simulado não chega com o editor sem foco (Input System desliga o teclado em segundo plano); as entradas de
  // teste do próprio Skate/Pedalar (FrenteTeste/CorrerTeste) valem no lugar das teclas, como W e Shift segurados.
  static void Segurar(bool w, bool shift) {
    PipaVerse.Skate.FrenteTeste = w ? 1f : (float?)null; PipaVerse.Skate.CorrerTeste = w ? shift : (bool?)null;
    PipaVerse.Pedalar.FrenteTeste = w ? 1f : (float?)null; PipaVerse.Pedalar.CorrerTeste = w ? shift : (bool?)null;
    if (!w) { PipaVerse.Skate.LadoTeste = null; PipaVerse.Pedalar.LadoTeste = null; }
  }
  static void L(string s) { log.AppendLine(s); }
  static readonly BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Instance;
  static System.Globalization.CultureInfo IC => System.Globalization.CultureInfo.InvariantCulture;
  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    var a = ARG.Split(' '); nome = a[0]; veic = a[1]; objNome = a[2];
    dir = (a[3] == "x" ? Vector3.right : Vector3.forward) * (a[4] == "n" ? -1f : 1f);
    lat = float.Parse(a[5], IC); modo = a[6]; pulaSair = modo.EndsWith("P"); if (pulaSair) modo = modo.Substring(0, modo.Length - 1); valor = float.Parse(a[7], IC); cam = a.Length > 8 ? a[8] : "tras";
    System.IO.Directory.CreateDirectory(DIR); System.IO.Directory.CreateDirectory(FOTOS);
    log.Clear(); csv.Clear(); nAmostras = 0; tQuadroAnt = -1; dtMax = 0; csv.AppendLine("t;s;lado;altura;v;naRampa;noAr;folga_rodas_mm;folga_pe_mm;shape_em;rebotes;raspoes;degraus;destravadas;pulando");
    fase = 0; hMax = 0; hMin = 0; vBorda = float.NaN; vMinSobre = 99; vSaida = float.NaN; sMax = -99; folgaMin = 9; folgaMax = -9; peMin = 9; peMax = -9; vMaxSobre = 0;
    fotoN = 0; nShape = 0; nRampa = 0; nHop = 0; nFolgaRuim = 0; nPeRuim = 0; nPe = 0; caiu = cruzou = voltou = travou = false; chaoMin = 9f; chaoMax = -9f; nChaoPlano = nFlutua = nEnterra = 0; nSaidaQuina = 0; pendFlut = 0; rodaBikeMin = 9f; nRodaBikeDentro = 0; nB1 = 0; shapeProfMax = 0; nShapeProf = 0; giroMax = 0; nMembroQ = 0; membroProf = 0; membroOnde = ""; smrs = null; tornCimaMax = tornBaixoMax = planoMax = 0; joelhoMin = 999; joelhoMax = -999; nJuntaRuim = nPeFlutua = nJunta = 0; osso = null; shapeEm = ""; tParado = -1;
    Application.runInBackground = true; EditorApplication.isPaused = false;
    j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return "sem Jogador";
    sk = j.GetComponent<PipaVerse.Skate>(); pd = j.GetComponent<PipaVerse.Pedalar>();
    if (sk != null && sk.Ativo) sk.Desmontar(); if (pd != null && pd.Ativo) pd.Desmontar();
    j.Teleportar(new Vector3(668f, 1.0f, 96f));
    t0 = EditorApplication.timeSinceStartup; fase = 1; tFase = 0;
    EditorApplication.update -= Tick; EditorApplication.update += Tick;
    InputSystem.onBeforeUpdate -= B; InputSystem.onBeforeUpdate += B;
    return "teste iniciado " + ARG;
  }
  static Transform Achar(string n) {
    foreach (var t in Resources.FindObjectsOfTypeAll<Transform>()) if (t.name == n && t.gameObject.scene.IsValid() && t.gameObject.activeInHierarchy && t.parent != null && t.parent.name == "Pista_skate") return t;
    return null;
  }
  static bool Ignora(Collider c) => c.GetComponentInParent<PipaVerse.Jogador>() || c.GetComponentInParent<PipaVerse.Skateboard>() || c.GetComponentInParent<PipaVerse.Bicicleta>();
  static bool ChaoV(Vector3 q, out RaycastHit hh) {
    hh = default; float melhor = -1e9f; bool ok = false;
    foreach (var h in Physics.RaycastAll(q + Vector3.up * 5f, Vector3.down, 12f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) {
      if (Ignora(h.collider)) continue;
      if (h.point.y > melhor) { melhor = h.point.y; hh = h; ok = true; } }
    return ok;
  }
  static string Caminho(Transform t) { var s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }
  static bool Geometria() {
    var t = Achar(objNome); if (t == null) { L("objeto não achado (setor não carregado?)"); return false; }
    var cols = t.GetComponentsInChildren<Collider>(); var rend = t.GetComponentInChildren<Renderer>();
    var b = rend ? rend.bounds : cols[0].bounds;
    L($"obj {Caminho(t)} pos={t.position.ToString("F2")} bounds={b.ToString("F2")}");
    foreach (var c in cols) { var mc = c as MeshCollider; L($"  colisor {c.GetType().Name} ativo={c.enabled && c.gameObject.activeInHierarchy} trigger={c.isTrigger} camada={LayerMask.LayerToName(c.gameObject.layer)} {(mc ? $"malha={(mc.sharedMesh ? mc.sharedMesh.name + " tri=" + mc.sharedMesh.triangles.Length / 3 : "NENHUMA")} convexo={mc.convex}" : "")}"); }
    meia = Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(dir.x), 0, Mathf.Abs(dir.z))));
    var lado = Vector3.Cross(Vector3.up, dir);
    var c0 = b.center + lado * lat; c0.y = 0;
    entrada = c0 - dir * meia;
    // 23/11 (aviso do P02): o piso da pista (Skate_deck) estava sem malha/colisor desde 13/10 — o chão era o terreno a −0,08 e
    // havia um degrau de 20 cm no pé de cada obstáculo (base em 0,12). Registra em que colisor o percurso começa e o degrau no pé.
    ChaoV(entrada - dir * 3f, out var h0); yChao = h0.point.y; entrada.y = yChao;
    float yPe = yChao; if (ChaoV(entrada + dir * 0.05f, out var hPe)) yPe = hPe.point.y;
    L(string.Format(IC, "chão de partida: colisor '{0}' y={1:0.000} | piso da pista (Skate_deck) {2} | degrau no pé do obstáculo {3:0.000} m",
      h0.collider ? Caminho(h0.collider.transform) : "-", yChao, h0.collider && h0.collider.name == "Skate_deck" ? "PRESENTE" : "AUSENTE (chão = terreno)", yPe - yChao));
    var perfil = new System.Text.StringBuilder();
    for (float s = -1f; s <= meia * 2f + 1.01f; s += 0.25f) if (ChaoV(entrada + dir * s, out var h)) perfil.Append(string.Format(IC, "{0:0.00}:{1:0.00}/{2:0}° ", s, h.point.y - yChao, Mathf.Acos(Mathf.Clamp(h.normal.y, -1, 1)) * Mathf.Rad2Deg));
    L($"percurso: entrada {entrada.ToString("F2")} rumo {dir.ToString("F0")} comprimento {meia * 2f:0.00} m, chão plano y={yChao:0.000}");
    L($"perfil (s: altura/inclinação): {perfil}");
    return true;
  }
  static void B() {
    if (!Application.isPlaying) { InputSystem.onBeforeUpdate -= B; return; }
    if (InputState.currentUpdateType != InputUpdateType.Dynamic) return;
    var kb = Keyboard.current; if (kb == null) return;
    InputState.Change(kb, new KeyboardState(teclas), InputUpdateType.Dynamic);
    if (fase >= 9) InputSystem.onBeforeUpdate -= B;
  }
  static void Camera() {
    Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var f = typeof(PipaVerse.Jogo).GetField("rig", BF);
    var rig = f?.GetValue(jogo) as PipaVerse.CameraRig; if (rig == null) { L("  (sem CameraRig)"); return; }
    var olhar = cam == "lado" || cam == "perto" || cam == "alto" ? Vector3.Cross(Vector3.up, dir) : dir;
    if (distRig < 0f) distRig = rig.distancia;
    rig.distancia = cam == "perto" ? 2.5f : cam == "lado" ? 4f : distRig;   // 25/11: de lado a 4 m (jogador + skate ≥ 15% do quadro)   // "perto": de lado e a 2,5 m (zoom nas juntas e no pé × shape)
    rig.yaw = Mathf.Atan2(olhar.x, -olhar.z);
    if (cam == "video") rig.pitch = -0.45f;
    if (cam == "alto") { rig.distancia = 5f; rig.pitch = -1.05f; }   // 25/11: bowl visto do alto, de lado (a borda não fica entre a câmera e o skate)
    if (cam == "perto") rig.pitch = -0.55f;   // de cima, para ver o shape, as rodas e os pés   // como no vídeo: atrás do jogador, uns 35° de cima, a funbox à frente
  }
  static bool Ativo() => veic == "skate" ? sk.Ativo : pd.Ativo;
  // 25/11 ~13:40 (P01): QUEM tira o jogador do skate. Quem pode: Jogador.Teleportar (Jogador.cs:1473–1474, desmonta antes de teleportar),
  // GatilhosCorpo.TirarDaBike (GatilhosCorpo.cs:70; chamado por GatilhosCorpo.cs:194 = batida/atropelamento e por QuedaBicicleta.cs:57 =
  // queda por desaceleração > bikeVelocidadeMin em ≤ 0,12 s), Skate.AlternarMontar (Skate.cs:361, tecla de montar/descer).
  // Guarda os últimos 12 quadros (dt real, Time.deltaTime, deslocamento do jogador, v, estado do corpo) e, na queda, despeja tudo.
  static readonly System.Collections.Generic.Queue<string> ultQ = new System.Collections.Generic.Queue<string>(); static Vector3 posAnt; static bool temPosAnt; static double tAntQ;
  static void HistoricoQuadro(double t) {
    var p = j.transform.position; float desl = temPosAnt ? (p - posAnt).magnitude : 0f; posAnt = p; temPosAnt = true;
    var cAt = j.GetComponent<PipaVerse.GTA4.CorpoAtivo>();
    string est = cAt != null ? cAt.Estado.ToString() : "-";
    ultQ.Enqueue(string.Format(IC, "t={0:0.000} dtReal={1:0.000} dtJogo={2:0.000} desl={3:0.000} m v={4:0.00} skate={5} congelado={6} chão={7} corpo={8}", t, t - tAntQ, Time.deltaTime, desl, V(), Ativo(), j.congelado, j.grounded, est));
    tAntQ = t; while (ultQ.Count > 12) ultQ.Dequeue();
  }
  static void DiagnosticoQueda() {
    L("  QUEDA — últimos quadros:"); foreach (var x in ultQ) L("    " + x);
    var qb = j.GetComponent<PipaVerse.GTA4.QuedaBicicleta>();
    float tQ = qb != null ? (float)(typeof(PipaVerse.GTA4.QuedaBicicleta).GetField("tQueda", BF)?.GetValue(qb) ?? -9f) : -9f;
    var cAt = j.GetComponent<PipaVerse.GTA4.CorpoAtivo>();
    var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>();
    float maxDesl = 0f; foreach (var x in ultQ) { var m = System.Text.RegularExpressions.Regex.Match(x, @"desl=([\d.]+)"); if (m.Success) maxDesl = Mathf.Max(maxDesl, float.Parse(m.Groups[1].Value, IC)); }
    L(string.Format(IC, "  QUEDA — QuedaBicicleta disparou há {0:0.00} s (tQueda={1:0.00}, agora={2:0.00}); corpo={3}; maior deslocamento num quadro {4:0.00} m ({5}); congelado={6}; chão={7}",
      Time.time - tQ, tQ, Time.time, cAt != null ? cAt.Estado.ToString() : "-", maxDesl, maxDesl > 3f ? "TELEPORTE" : "sem teleporte", j.congelado, j.grounded));
    L("  QUEDA — quem: " + (Time.time - tQ < 0.5f ? "QuedaBicicleta (desaceleração, QuedaBicicleta.cs:43–57)" : maxDesl > 3f ? "teleporte (Jogador.Teleportar, Jogador.cs:1473–1474)" : cAt != null && cAt.Estado.ToString() != "Animado" ? "CorpoAtivo/GatilhosCorpo (batida, GatilhosCorpo.cs:194 → 70)" : "nenhum dos três — tecla de descer (Skate.AlternarMontar, Skate.cs:361) ou outro"));
  }
  static float V() => veic == "skate" ? sk.Velocidade : pd.Velocidade;
  static bool NaRampa() => veic == "skate" ? sk.NaRampa : pd.NaRampa;
  static void Tick() {
    if (!EditorApplication.isPlaying) { Fim("saiu do Play"); return; }
    double t = EditorApplication.timeSinceStartup - t0;
    // 25/11 ~14:20: a HUD continuava nas fotos porque era religada no Tick SEGUINTE (o EditorApplication.update roda várias vezes por
    // quadro do jogo e o CaptureScreenshot só grava no FIM do quadro seguinte desenhado): agora só religa depois que o PNG existe (ou 3 s)
    if (uiDesligada.Count > 0 && (System.IO.File.Exists(fotoPendente) || t - tFotoPendente > 3.0)) { foreach (var cv in uiDesligada) if (cv != null && dispAntes.TryGetValue(cv, out int d0)) cv.targetDisplay = d0; uiDesligada.Clear(); dispAntes.Clear(); }
    if (fase >= 3 && j != null) HistoricoQuadro(t);
    if (fase == 1 && t > 8.0) {
      if (!Geometria()) { if (t > 30) Fim("sem objeto"); return; }
      inicio = entrada - dir * (modo == "vel" ? 3.0f : valor);
      if (ChaoV(inicio, out var hi)) inicio.y = hi.point.y;
      float yawV = PipaVerse.Tri.YawDe(dir);
      if (veic == "skate") {
        board = PipaVerse.Skateboard.Todos.Where(x => !x.Montado).OrderBy(x => (x.transform.position - j.transform.position).sqrMagnitude).FirstOrDefault();
        if (board == null) { Fim("sem skate"); return; }
        board.Estacionar(inicio + Vector3.up * 0.05f, yawV);
        foreach (var bk in Object.FindObjectsByType<PipaVerse.Bicicleta>(FindObjectsSortMode.None)) if (!bk.Montada && Vector3.Distance(bk.transform.position, inicio) < 16f) bk.Estacionar(bk.transform.position + Vector3.Cross(Vector3.up, dir) * 8f, yawV);
        j.Teleportar(inicio + Vector3.Cross(Vector3.up, dir) * 0.6f); j.facing = yawV;
      } else {
        bike = Object.FindObjectsByType<PipaVerse.Bicicleta>(FindObjectsSortMode.None).Where(x => !x.Montada).OrderBy(x => (x.transform.position - j.transform.position).sqrMagnitude).FirstOrDefault();
        if (bike == null) { Fim("sem bike"); return; }
        bike.Estacionar(inicio, yawV);
        foreach (var sb in PipaVerse.Skateboard.Todos) if (!sb.Montado && Vector3.Distance(sb.transform.position, inicio) < 16f) sb.Estacionar(sb.transform.position + Vector3.Cross(Vector3.up, dir) * 8f, yawV);
        j.Teleportar(inicio - Vector3.Cross(Vector3.up, dir) * 0.3f); j.facing = yawV;
      }
      L($"{t:0.0}s veículo em {inicio.ToString("F2")}");
      fase = 2; tFase = t;
    }
    if (fase == 2 && t > tFase + 0.5 && t <= tFase + 2.0) {
      if (smrs == null) { osso2 = new[] { O("LeftArm"), O("RightArm"), O("Hips") }; PrepararCorpo(); nMembroQ = 0; membroProf = 0; membroOnde = ""; nParadoQ = 0; }
      MembroCorpo((float)t, -99f); nParadoQ++;
    }
    if (fase == 2 && t > tFase + 2.0) {
      L(string.Format(IC, "CONTROLE em pé parado (antes de subir): MEMBRO×CORPO {0} de {1} q com vértice dentro, pior {2:0.0} mm {3}", nMembroQ, nParadoQ, membroProf * 1000f, membroOnde));
      nMembroQ = 0; membroProf = 0; membroOnde = "";
      osso = new[] { O("LeftUpLeg"), O("LeftLeg"), O("LeftFoot"), O("LeftToeBase"), O("RightUpLeg"), O("RightLeg"), O("RightFoot"), O("RightToeBase") };
      for (int k = 0; k < 2; k++) { Perna(k, out tornRep[k], out _, out _); if (osso[k * 4 + 1] && osso[k * 4 + 2]) peRep[k] = Quaternion.Inverse(osso[k * 4 + 1].rotation) * osso[k * 4 + 2].rotation; }
      L(string.Format(IC, "pose em pé (parado): canela×pé esq {0:0.0}° dir {1:0.0}°", tornRep[0], tornRep[1]));
      // neutro anatômico = pose de ligação do esqueleto (bindpose), não o parado (que já tem o pé dobrado e muda com a respiração)
      foreach (var smr in j.GetComponentsInChildren<SkinnedMeshRenderer>(false)) {
        if (smr.sharedMesh == null || smr.bones == null) continue; var bp = smr.sharedMesh.bindposes; var nomes = smr.bones.Select(x => x ? x.name : "").ToList();
        bool okB = true; var M = new Matrix4x4[8];
        string[] ns = { "LeftUpLeg", "LeftLeg", "LeftFoot", "LeftToeBase", "RightUpLeg", "RightLeg", "RightFoot", "RightToeBase" };
        for (int q = 0; q < 8 && okB; q++) { int ix = nomes.IndexOf(ns[q]); if (ix < 0 || ix >= bp.Length) okB = false; else M[q] = bp[ix].inverse; }
        if (!okB) continue;
        for (int k = 0; k < 2; k++) {
          Vector3 P(int q) => M[k * 4 + q].GetColumn(3);
          tornRep[k] = Vector3.Angle(P(2) - P(1), P(3) - P(2));
          peRep[k] = Quaternion.Inverse(M[k * 4 + 1].rotation) * M[k * 4 + 2].rotation;
        }
        L(string.Format(IC, "neutro (bindpose de '{0}'): canela×pé esq {1:0.0}° dir {2:0.0}°", smr.name, tornRep[0], tornRep[1])); break;
      }
      if (smrs == null) { osso2 = new[] { O("LeftArm"), O("RightArm"), O("Hips") }; PrepararCorpo(); }
      L(string.Format(IC, "repouso em pé: canela×pé esq {0:0.0}° dir {1:0.0}° (ossos {2})", tornRep[0], tornRep[1], osso.All(x => x != null) ? "ok" : "FALTANDO"));
      bool ok = veic == "skate" ? sk.AlternarMontar(true) : pd.AlternarMontar(true);
      L($"{t:0.0}s subir -> {ok}");
      if (!ok) {   // 25/11 12:30 (o skate não montou): o PORQUÊ, item por item das condições de Skate.AlternarMontar / Pedalar.AlternarMontar
        var tp = j.transform.position; string bs = "";
        if (veic == "skate") foreach (var b in PipaVerse.Skateboard.Todos) bs += string.Format(IC, "[{0} montado={1} dist.horiz={2:0.00} m dif.altura={3:0.00} m] ", b.name, b.Montado, Vector3.Distance(new Vector3(b.transform.position.x, 0f, b.transform.position.z), new Vector3(tp.x, 0f, tp.z)), b.transform.position.y - tp.y);
        var dlgN = Object.FindFirstObjectByType<PipaVerse.Demo.Dialogo>();
        L(string.Format(IC, "NÃO MONTOU — congelado por: diálogo aberto={0}, em cena={1}, em missão={2}", dlgN != null && dlgN.Ativo, PipaVerse.Historia.MotorHistoria.EmCena, PipaVerse.Historia.MotorHistoria.EmMissao));
        L(string.Format(IC, "NÃO MONTOU — congelado={0} no chão(grounded)={1} skate.Ativo={2} jogador=({3:0.00},{4:0.00},{5:0.00}) skates no mundo={6}: {7}", j.congelado, j.grounded, sk != null && sk.Ativo, tp.x, tp.y, tp.z, PipaVerse.Skateboard.Todos.Count(), bs));
        Fim("não subiu"); return; }
      if (veic == "bike") bike = pd.Bike;
      Camera(); fase = 3; tFase = t;
    }
    if (fase == 3 && t > tFase + 1.5) {
      var fy = (veic == "skate" ? typeof(PipaVerse.Skate) : typeof(PipaVerse.Pedalar)).GetField("yaw", BF); fy.SetValue(veic == "skate" ? (object)sk : pd, PipaVerse.Tri.YawDe(dir));
      if (modo == "vel") (veic == "skate" ? typeof(PipaVerse.Skate).GetField("v", BF) : typeof(PipaVerse.Pedalar).GetField("v", BF)).SetValue(veic == "skate" ? (object)sk : pd, valor);
      else { teclas = modo == "WS" ? new[] { Key.W, Key.LeftShift } : new[] { Key.W }; Segurar(true, modo == "WS"); }
      if (veic == "skate") { r0 = sk.Rebotes; rb0 = sk.Raspoes; ds0 = sk.DegrausSubidos; dt0 = sk.Destravadas; } else imp0 = pd.UltimoImpactoReal;
      L($"{t:0.0}s partida: modo {modo} {valor}"); fase = 4; tFase = t; tFoto = t;
    }
    if (fase == 4) {
      if (Cursor.lockState != CursorLockMode.Locked) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
      if (!Ativo()) { caiu = true; L($"{t:0.0}s CAIU/desceu do veículo"); DiagnosticoQueda(); teclas = new Key[0]; Segurar(false, false); fase = 9; tFase = t; return; }
      var p = j.transform.position; float s = Vector3.Dot(p - entrada, dir); float h = p.y - yChao; float v = V();
      bool sobre = s > -0.2f && s < meia * 2f + 0.2f;
      if (s > 0f && float.IsNaN(vBorda)) { vBorda = v; L($"{t:0.0}s chegou à borda: v={v:0.00} m/s"); }
      if (sobre) { vMinSobre = Mathf.Min(vMinSobre, v); vMaxSobre = Mathf.Max(vMaxSobre, v); }
      sMax = Mathf.Max(sMax, s); hMax = Mathf.Max(hMax, h); if (sobre) hMin = Mathf.Min(hMin, h);
      bool rampa = NaRampa(); if (rampa) nRampa++;
      // modo ...P: Espaço apertado na segunda metade do obstáculo (subindo a parede do outro lado) = ollie para sair no lábio
      // modo ...P: o "jogador" também mira o outro lado com A/D (no bowl a parede curva desvia o rumo, como no skate de verdade)
      if (pulaSair) {
        var fy = (veic == "skate" ? typeof(PipaVerse.Skate) : typeof(PipaVerse.Pedalar)).GetField("yaw", BF);
        var rumo = PipaVerse.Tri.Frente((float)fy.GetValue(veic == "skate" ? (object)sk : pd)); if (V() < 0f) rumo = -rumo;
        float c = Vector3.Cross(rumo, dir).y; float ldT = Mathf.Clamp(c * 4f, -1f, 1f);
        if (veic == "skate") PipaVerse.Skate.LadoTeste = ldT; else PipaVerse.Pedalar.LadoTeste = ldT;
      }
      if (pulaSair && rampa && s > meia) { if (veic == "skate") PipaVerse.Skate.PularTeste = true; else PipaVerse.Pedalar.PularTeste = true; }
      float folga = float.NaN, pe = float.NaN; string se = ""; int reb = 0, rasp = 0, deg = 0, des = 0; bool pul = false;
      if (veic == "skate") {
        folga = sk.FolgaRodas; se = sk.ShapeDentroDe ?? ""; pe = sk.FolgaPe; reb = sk.Rebotes - r0; rasp = sk.Raspoes - rb0; deg = sk.DegrausSubidos - ds0; des = sk.Destravadas - dt0;
        if (sobre && !sk.NoAr && !rampa && !float.IsNaN(folga)) { folgaMin = Mathf.Min(folgaMin, folga); folgaMax = Mathf.Max(folgaMax, folga); if (folga < -0.005f || folga > 0.03f) nFolgaRuim++; }
        if (!float.IsNaN(pe) && !float.IsInfinity(pe)) { nPe++; peMin = Mathf.Min(peMin, pe); peMax = Mathf.Max(peMax, pe); if (pe < -0.001f) nPeRuim++; }
        if (se != "") { nShape++; shapeEm = se; }
        if (sobre) { float sd = ShapeDentro(); if (sd > 0.001f) { nShapeProf++; if (sd > shapeProfMax) shapeProfMax = sd; if (nShapeProf <= 5) L(string.Format(IC, "  SHAPE DENTRO t={0:0.00} s={1:0.00} h={2:0.00} rampa={3}: {4:0.0} mm", t, s, h, rampa ? 1 : 0, sd * 1000f)); } }
        if (sobre && !float.IsNaN(pe) && !float.IsInfinity(pe) && pe > 0.008f) nPeFlutua++;
      } else { pul = pd.Pulando; if (pul && sobre) nHop++;
        if (veic == "bike" && bike != null && nB1 < 25 && pd.Velocidade > 0.01f) {   // V4 (1º passo): a parada da roda da frente na face, quadro a quadro
          var bt = bike.transform; float Rr = PipaVerse.Bicicleta.RAIO_RODA; var cF = bt.position + bt.forward * bike.ZFrente + bt.up * Rr; var fw = Vector3.ProjectOnPlane(bt.forward, Vector3.up).normalized;
          float dRaio = 9f, dEsf = 9f; int nEsf = 0;
          foreach (var hb in Physics.RaycastAll(cF, fw, Rr + 0.3f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) if (!Ignora(hb.collider) && hb.normal.y < 0.6f) dRaio = Mathf.Min(dRaio, hb.distance - Rr);
          foreach (var hb in Physics.SphereCastAll(cF, Rr - 0.003f, fw, 0.3f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) if (!Ignora(hb.collider) && hb.normal.y < 0.6f) { nEsf++; dEsf = Mathf.Min(dEsf, hb.distance); }
          if (dRaio < 0.05f) { nB1++; L(string.Format(IC, "  B1 t={0:0.00} s={1:0.000} v={2:0.00}: pneu a {3:0.0} mm da face (raio do centro); SphereCast R−3 mm: {4} contato(s), menor distância {5:0.0} mm (0 = já tocando no início)", t, s, pd.Velocidade, dRaio * 1000f, nEsf, dEsf * 1000f)); } }
        if (sobre) { float fr = FolgaRodasBike(); if (!float.IsNaN(fr)) { rodaBikeMin = Mathf.Min(rodaBikeMin, fr); if (fr < -0.005f) { nRodaBikeDentro++; if (nRodaBikeDentro <= 12) L(string.Format(IC, "  RODA DA BIKE DENTRO t={0:0.00} s={1:0.00} h={2:0.00}: {3:0.0} mm", t, s, h, fr * 1000f) + EstadoBike()); } } } }
      if (sobre) MembroCorpo((float)t, s);
      { bool noArAgora = veic == "skate" ? sk.NoAr : (pd.Pulando || !pd.GetComponent<CharacterController>().isGrounded);   // 24/11 V3: bike caindo de degrau = voo
        // critério escrito (24/11): "flutuando" = roda > 10 mm acima do chão real NO PLANO num quadro em que o veículo segue no chão nos 3 quadros
        // seguintes. Se ele sai do chão (noAr) num desses 3 quadros, é a saída física da quina (voo): conta à parte, não é defeito.
        if (pendFlut > 0) { if (noArAgora) { nSaidaQuina++; if (nSaidaQuina <= 3) L(string.Format(IC, "  SAÍDA DA QUINA t={0:0.00} s={1:0.00}: {2:0.0} mm (voo no quadro seguinte)", pendT, pendS, pendMm)); pendFlut = 0; }
          else if (--pendFlut == 0) { nFlutua++; if (nFlutua <= 3) L(string.Format(IC, "  RODA FLUTUANDO t={0:0.00} s={1:0.00}: {2:0.0} mm", pendT, pendS, pendMm) + (veic == "bike" ? EstadoBike() + RodasAltura() : "")); } }
        if (s > -1.0f && !noArAgora && !rampa && RodasChaoReal(out float cmn, out float cmx, out bool cpl)) {
          chaoMin = Mathf.Min(chaoMin, cmn); if (cmn < -0.001f) { nEnterra++; if (nEnterra <= 3) L(string.Format(IC, "  RODA ENTERRADA t={0:0.00} s={1:0.00}: {2:0.0} mm", t, s, cmn * 1000f) + (veic == "bike" ? EstadoBike() : "")); }
          if (cpl) { nChaoPlano++; chaoMax = Mathf.Max(chaoMax, cmx); if (cmx > 0.010f && pendFlut <= 0) { pendFlut = 3; pendT = (float)t; pendS = s; pendMm = cmx * 1000f; } }
        } }
      if (sobre) for (int k = 0; k < 2; k++) if (Perna(k, out float tn, out float pl, out float jo)) {
        nJunta++; float cima = tornRep[k] - tn, baixo = tn - tornRep[k]; float gp = GiroPe(k); if (!float.IsNaN(gp)) giroMax = Mathf.Max(giroMax, Mathf.Abs(gp));
        tornCimaMax = Mathf.Max(tornCimaMax, cima); tornBaixoMax = Mathf.Max(tornBaixoMax, baixo); planoMax = Mathf.Max(planoMax, Mathf.Abs(pl)); joelhoMin = Mathf.Min(joelhoMin, jo); joelhoMax = Mathf.Max(joelhoMax, jo);
        if (cima > 20f || baixo > 35f || Mathf.Abs(pl) > 45f || jo > 140f || Mathf.Abs(gp) > 30f) { nJuntaRuim++; if (nJuntaRuim <= 5) L(string.Format(IC, "  JUNTA FORA t={0:0.00} s={1:0.00} {2}: tornozelo cima {3:0.0}° baixo {4:0.0}° fora do plano {5:0.0}° joelho {6:0.0}° giro em volta da canela {7:0.0}°", t, s, k == 0 ? "esq" : "dir", cima, baixo, pl, jo, gp)); }
      }
      if (cam != "fixa") Camera();
      csv.AppendLine(string.Format(IC, "{0:0.000};{1:0.000};{14:0.000};{2:0.000};{3:0.000};{4};{5};{6:0.0};{7:0.0};{8};{9};{10};{11};{12};{13}", t, s, h, v, rampa ? 1 : 0, (veic == "skate" ? sk.NoAr : pul) ? 1 : 0, folga * 1000f, pe * 1000f, se, reb, rasp, deg, des, pul ? 1 : 0, Vector3.Dot(p - entrada, Vector3.Cross(Vector3.up, dir))));
      // 25/11 19:35: quarter sul (p01s4) teve 1 quadro em 13,10 s e o seguinte em 28,67 s — prova de travada fica no log, quadro a quadro
      if (tQuadroAnt > 0 && t - tQuadroAnt > 0.5) L(string.Format(IC, "  TRAVADA: {0:0.00} s sem quadro (de t={1:0.00} a {2:0.00}), s={3:0.00} v={4:0.00}", t - tQuadroAnt, tQuadroAnt, t, s, v));
      dtMax = System.Math.Max(dtMax, tQuadroAnt > 0 ? t - tQuadroAnt : 0); tQuadroAnt = t;
      nAmostras++; if (nAmostras == 1 || nAmostras % 20 == 0) System.IO.File.WriteAllText(DIR + nome + "_amostras.txt", nAmostras.ToString());   // V4: conferência "0 amostras em 10 s"
      if (s > -1.0f && t >= tFoto && fotoN < 16 && !cruzou) {
        var tc = Object.FindFirstObjectByType<PipaVerse.Demo.TelaCarregando>();
        if (uiDesligada.Count > 0) { }   // foto anterior ainda gravando: espera
        else if (tc != null && tc.Aberta) { nFotoCarga++; tFoto = t + 0.25; }   // tela de carregamento na frente: não fotografa
        else {
          // 25/11 19:05: desligar o Canvas não tirou a HUD das fotos (p01s4); agora a HUD vai para OUTRO monitor (targetDisplay 7) só na foto —
          // a overlay deixa de ser desenhada na tela 1 sem OnDisable em ninguém
          foreach (var cv in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) if (cv.enabled && cv.isRootCanvas && cv.targetDisplay != 7) { dispAntes[cv] = cv.targetDisplay; cv.targetDisplay = 7; uiDesligada.Add(cv); }   // HUD, cartão da missão, balão: fora SÓ neste quadro
          fotoN++; fotoPendente = $"{FOTOS}{nome}_{fotoN:00}.png"; tFotoPendente = t; if (System.IO.File.Exists(fotoPendente)) System.IO.File.Delete(fotoPendente);
          ScreenCapture.CaptureScreenshot(fotoPendente); tFoto = t + 0.25;
        }
      }
      if (!cruzou && s > meia * 2f + 1.0f) { cruzou = true; vSaida = v; L($"{t:0.0}s CRUZOU o obstáculo: v={v:0.00} m/s"); tFase = t; }
      if (!voltou && !float.IsNaN(vBorda) && s < -1.0f && sMax > 0f) { voltou = true; vSaida = v; L($"{t:0.0}s VOLTOU (rebateu/desceu de volta): v={v:0.00} m/s, foi até s={sMax:0.00}"); tFase = t; }
      if (Mathf.Abs(v) < 0.1f && sMax > -0.5f) { if (tParado < 0) tParado = t; if (t - tParado > 2.0 && !travou) { travou = true; L($"{t:0.0}s TRAVOU parado em s={s:0.00} h={h:0.00}"); tFase = t; } } else tParado = -1;
      if (((cruzou || voltou) && t > tFase + 0.6) || travou || t > tFase + 16) { teclas = new Key[0]; Segurar(false, false); fase = 9; tFase = t; }
    }
    if (fase == 9 && t > tFase + 0.5) Fim("ok");
  }
  static void Fim(string porque) {
    try { var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var rig = typeof(PipaVerse.Jogo).GetField("rig", BF)?.GetValue(jogo) as PipaVerse.CameraRig; if (rig != null && distRig > 0f) rig.distancia = distRig; } catch { }
    EditorApplication.update -= Tick; teclas = new Key[0]; Segurar(false, false);
    string extra = veic == "skate"
      ? $"rebotes={sk.Rebotes - r0} raspões={sk.Raspoes - rb0} degraus={sk.DegrausSubidos - ds0} destravadas={sk.Destravadas - dt0} | folga rodas×chão (fora da rampa) {folgaMin * 1000f:0.0}…{folgaMax * 1000f:0.0} mm, ruins {nFolgaRuim} | pé×shape {peMin * 1000f:0.0}…{peMax * 1000f:0.0} mm em {nPe} q, dentro {nPeRuim} | shape dentro de colisor: {nShape} q {shapeEm}"
      : $"pulos automáticos sobre o obstáculo: {nHop} q | batida real: {(pd.UltimoImpactoReal > imp0 ? "SIM" : "não")} | RODAS×OBJETO (bike) {nRodaBikeDentro} q com roda > 5 mm dentro, menor folga {rodaBikeMin * 1000f:0.0} mm";
    extra += string.Format(IC, " | JUNTAS ({0} medidas): tornozelo cima máx {1:0.0}° (≤20) baixo máx {2:0.0}° (≤35), pé fora do plano máx {3:0.0}° (≤45), joelho {4:0.0}…{5:0.0}° (≤140), inversão/eversão (giro em volta da canela) máx {8:0.0}° (≤30), fora do limite {6} | pé flutuando >8 mm {7} q",
      nJunta, tornCimaMax, tornBaixoMax, planoMax, joelhoMin, joelhoMax, nJuntaRuim, nPeFlutua, giroMax);
    extra += string.Format(IC, " | MEMBRO×CORPO: {0} q com vértice dentro (0 = passa), pior {1:0.0} mm {2}", nMembroQ, membroProf * 1000f, membroOnde);
    if (veic == "skate") extra += string.Format(IC, " | PÉ×OBJETO (pé×shape) máx dentro {0:0.0} mm (≤ 1 mm) | SHAPE×OBJETO (baixo do shape × cenário) {1} q, máx {2:0.0} mm", Mathf.Max(0f, -peMin) * 1000f, nShapeProf, shapeProfMax * 1000f);
    extra += string.Format(IC, " | RODA×CHÃO REAL (ChaoMundo): no plano {0} q, folga máx {1:0.0} mm (≤ 10), flutuando {2} q, enterrada {3} q (menor {4:0.0} mm), saída da quina {5} q", nChaoPlano, chaoMax * 1000f, nFlutua, nEnterra, chaoMin * 1000f, nSaidaQuina);
    L($"RESUMO {nome}: {veic} {objNome} rumo={dir.ToString("F0")} lat={lat} modo={modo} {valor} | v na borda {vBorda:0.00} | v mín. sobre {vMinSobre:0.00} máx {vMaxSobre:0.00} | altura máx {hMax:0.00} m mín {hMin:0.00} m | foi até s={sMax:0.00}/{meia * 2f:0.00} | {(cruzou ? "CRUZOU" : voltou ? "VOLTOU" : travou ? "TRAVOU" : caiu ? "CAIU" : "?")} v saída {vSaida:0.00} | quadros em modo rampa {nRampa} | {extra}");
    L(string.Format(IC, "maior intervalo entre quadros: {0:0.00} s", dtMax));
    L("fim: " + porque);
    System.IO.File.WriteAllText(DIR + nome + "_log.txt", log.ToString());
    System.IO.File.WriteAllText(DIR + nome + "_quadros.csv", csv.ToString());
  }
}
