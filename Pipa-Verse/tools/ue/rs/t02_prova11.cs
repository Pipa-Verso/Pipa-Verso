// 13/11/2026 (t02 — RODADA 10). = prova9 + quadB= (quadril − raiz da bike, m: só a pose, sem o pulo físico) em todo quadro e sobeSola=
// (Pedalar.sobeSola, mm) na pose parada. Conferência: rodada11/conferir_pulo.py.
// 13/11/2026 (t02 — RODADA 9). = prova8 com saída em rodada11/ MAIS, em todo quadro do pulo: quad= altura do quadril sobre o chão de verdade (m)
// e rodaT/rodaF = vértice mais baixo da roda de trás/da frente × chão (mm; negativo = DENTRO), para medir o TOQUE no chão e a DECOLAGEM
// quadro a quadro (Δcotovelo/joelho/quadril) e conferir que nenhuma roda entra no chão. qP= com 2 casas. Conferência: rodada11/conferir_pulo.py.
// 13/11/2026 (t02 — RODADA 8, avaliador da Fase H). = prova7 com saída em rodada11/ MAIS: (a) qP= (Pedalar.qPulo) em todo quadro, para
// separar o TOQUE no chão (ar 1→0, Pedalar.cs:430) do FIM do clipe (pul 1→0); (b) pose PARADA: os dois pés ficam NO CHÃO (pose aprovada
// 13/11 com o tênis, rodada6_parado) — mede SOLA×CHÃO na malha (Bicicleta.ChaoY embaixo do vértice mais baixo de cada pé), não pé×pedal.
// Conferência: python agentes_12-11/t02_manobras_bike1/rodada11/conferir_pouso.py (prova.sh chama).
// 13/11/2026 (t02 — RODADA 7, avaliador da Fase G). = prova6 com saída em rodada11/ e o ÂNGULO DO GUIDÃO VISÍVEL (guid=, GuidaoBike.Angulo)
// em todo quadro, para conferir o estalo no pouso (prova6: cotovelo de fora 133→159→177° em 2 quadros no 1º quadro sem pulo).
// Conferência: python agentes_12-11/t02_manobras_bike1/rodada11/conferir_pouso.py (prova.sh chama).
// 13/11/2026 (t02 — RODADA 6, avaliador da Fase F). Igual à prova5 (abaixo) MAIS: (a) câmera DO JOGO de lado (CameraRig.retrato,
// o mesmo do -conferir/t17; nada de câmera temporária) seguindo a bike — as fotos da prova5 saíram sem o ciclista; (b) depois dos
// 2 pulos, W+Shift: 5 amostras de contato no RÁPIDO (5,0–6,5 m/s) e 5 no SPRINT (sprint ≥ 0,95), com foto; (c) 2 fotos por pulo
// (decolagem +0,22 s e +0,30 s = onde a prova5 viu a mão sair 22 mm da manopla); (d) mão×manopla no resumo por fase.
// Histórico da prova5:
// 13/11/2026 (t02 — RODADA 5 da prova; preparada pelo avaliador da Fase E). A prova4 (08:53) saiu com 3 defeitos DA PROVA:
//  1) "dentro 61,9 mm" pedalando e "dentro 89,5 mm" no ar são IMPOSSÍVEIS: o pedal da BMX (Pedal.002/.003, BMX_Vermelha.fbx, 48 vért.)
//     mede 94,8 × 16,8 × 76,9 mm — um vértice dentro dele fica no máximo a 8,4 mm (meia espessura) da face mais perta. O Pedal.003 tem
//     escala NEGATIVA (-0,0427; -0,0052; -0,0334 no prefab): (lp − min) × escala dava negativo, o Min pegava o MAIS negativo e o Abs
//     devolvia a distância à face MAIS LONGE (47–95 mm). E cada pé era medido contra os DOIS pedais com raio de 25 cm (o vértice do
//     outro pé contava: esq e dir deram o mesmo 61,9).
//     Agora: escala em módulo; cada vértice é do pé cujo tornozelo está mais perto; cada pé só contra o SEU pedal (o mais perto do
//     tornozelo); sai a distância (fora) OU a profundidade real (dentro), com o nome do pedal.
//  2) "pedalando há 1,5 s" foi medido com o corpo ainda fora da pose de pedalar (joelhos 158/158 fixos, mãos a 516–669 mm das
//     manoplas até k≈3,5 s) e o Espaço do pulo D caiu nesse trecho (pul=0 o tempo todo). Agora o registro sai desde k=0 com o estado do
//     Pedalar (parado, manobra, chão) e cada Espaço só é apertado com o Pedalar PRONTO (sem manobra, parado < 0,01, no chão, v ≥ 4,4)
//     — até 3 tentativas por pulo; o contato "pedalando" é amostrado 10× em 1 s (uma volta de pedivela) já pronto.
//  3) A pose parada (montado) é medida também, como antes.
// CRITÉRIO (Lei do Eduardo, CLAUDE.md item 5): contato pé×pedal NA MALHA ≤ 8 mm e NADA DENTRO > 1 mm, em todos os instantes medidos.
// Roda DENTRO de um Play já aberto com a cidade carregada (não entra/sai do Play, não grava .cs, não troca o save). ~16 s de jogo.
// Resultado: tools/agentes_12-11/t02_manobras_bike1/rodada11/play_prova11_pronto.txt (+ play_prova11.txt quadro a quadro, fotos/).
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel;
public static class Script {
  const string D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t02_manobras_bike1/rodada11/";
  static readonly Vector3 PONTO = new Vector3(770.75f, 0.50f, 38.08f); static readonly Vector3 DIR = new Vector3(0.92f, 0f, -0.38f);
  const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
  static double tK, tSub; static int fase, sub, ip, ipMed, tentPulo, amostras, ultQuadro, fotos, tentativas; static float tF0; static System.Text.StringBuilder log = new System.Text.StringBuilder();
  static Key[] teclas = new Key[0]; static PipaVerse.Bicicleta bk; static Vector3 bkPos0; static float bkYaw0, ruaYaw; static Vector3 ruaP;
  static readonly Key[] LADO = { Key.D, Key.A };
  static float[] baseDif = new float[2], maxDif = new float[2], maxInc = new float[2], maxRollB = new float[2], maxRollC = new float[2], yawIni = new float[2], yawFim = new float[2];
  static float[] basePe = new float[2], maxPe = new float[2], baseMao = new float[2], maxMao = new float[2];
  static bool[] noArVisto = new bool[2], viuPul = new bool[2]; static double[] tDecolou = new double[2]; static bool antPul; static float difAnt, peAnt, maoAnt;
  static Transform gripE, gripD; static string motivoMalha;
  static int amR, amS; static float maoMinChao = 9999f, maoMaxChao = 0f, maoMinR = 9999f, maoMaxR = 0f, maoMinS = 9999f, maoMaxS = 0f, vMax;
  static PipaVerse.CameraRig Rig() { var jg = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var f = typeof(PipaVerse.Jogo).GetField("rig", BF); return jg == null || f == null ? null : f.GetValue(jg) as PipaVerse.CameraRig; }
  static void CameraDeLado(PipaVerse.Bicicleta b) {
    var rg = Rig(); if (rg == null || b == null) return;
    var lado = b.transform.right; lado.y = 0; if (lado.sqrMagnitude < 1e-6f) return;
    rg.primeiraPessoa = false; rg.retrato = (b.transform.position + Vector3.up * 0.75f, lado.normalized, 3.2f);
  }

  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    Application.runInBackground = true; log.Clear(); fase = 0; sub = 0; ip = 0; ipMed = 0; tentPulo = 0; amostras = 0; fotos = 0; ultQuadro = -1; tentativas = 0; motivoMalha = null; antPul = false;
    amR = amS = 0; maoMinChao = maoMinR = maoMinS = 9999f; maoMaxChao = maoMaxR = maoMaxS = 0f; vMax = 0f;

    for (int i = 0; i < 2; i++) { maxDif[i] = maxInc[i] = maxRollB[i] = maxRollC[i] = maxPe[i] = maxMao[i] = 0; noArVisto[i] = viuPul[i] = false; }
    System.IO.Directory.CreateDirectory(D + "fotos");
    if (System.IO.File.Exists(D + "play_prova11_pronto.txt")) System.IO.File.Delete(D + "play_prova11_pronto.txt");
    Time.captureDeltaTime = 1f / 60f;
    EditorApplication.update -= Tick; EditorApplication.update += Tick;
    InputSystem.onBeforeUpdate -= B; InputSystem.onBeforeUpdate += B; teclas = new Key[0];
    return "t02 prova11 iniciada (~16 s de jogo; relógio 1/60) → " + D + "play_prova11_pronto.txt";
  }
  static void B() {
    var kb = Keyboard.current; if (kb == null) return;
    if (!Application.isPlaying) { InputSystem.onBeforeUpdate -= B; return; }
    if (InputState.currentUpdateType == InputUpdateType.Dynamic) InputState.Change(kb, teclas.Length > 0 ? new KeyboardState(teclas) : new KeyboardState(), InputUpdateType.Dynamic);
  }
  static T F<T>(object o, string n) => (T)o.GetType().GetField(n, BF).GetValue(o);
  static float GuidAng(PipaVerse.Pedalar p) { var g = FO(p, "guidaoBike") as PipaVerse.GuidaoBike; return g == null ? float.NaN : g.Angulo; }
  static object FO(object o, string n) { var f = o.GetType().GetField(n, BF); return f == null ? null : f.GetValue(o); }
  static float Roll(Vector3 v, Vector3 fh) { var p = Vector3.ProjectOnPlane(v, fh); return Vector3.SignedAngle(Vector3.up, p, fh); }
  static float Ang(Transform a, Transform b, Transform c) => (a && b && c) ? Vector3.Angle(a.position - b.position, c.position - b.position) : -1;
  static Vector3 C(Transform g) { var r = g ? g.GetComponent<Renderer>() : null; return r ? r.bounds.center : (g ? g.position : Vector3.zero); }
  static void FecharFala() {
    var dl = Object.FindFirstObjectByType<PipaVerse.Demo.Dialogo>();
    if (dl != null && dl.Ativo) { dl.Cancelar(); log.AppendLine($"  [fala aberta fechada (Dialogo.Cancelar) em q{Time.frameCount}]"); }
  }
  static void AcharManoplas(PipaVerse.Bicicleta b) {
    var gs = b.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Grip")).OrderBy(t => b.transform.InverseTransformPoint(C(t)).x).ToList();
    gripE = gs.Count > 0 ? gs[0] : null; gripD = gs.Count > 1 ? gs[gs.Count - 1] : null;
    log.AppendLine($"manoplas: {gs.Count} ({string.Join(",", gs.Select(g => g.name))}) E={gripE?.name} D={gripD?.name}");
  }
  /// <summary>Estado do Pedalar que decide se o Espaço vira pulo (Pedalar.cs:321).</summary>
  static string Estado(PipaVerse.Pedalar ped, out bool pronto) {
    var man = FO(ped, "man"); float parado = F<float>(ped, "parado"), v = F<float>(ped, "v"); var cc = FO(ped, "cc") as CharacterController;
    bool chao = cc != null && cc.isGrounded;
    string nomeMan = man == null ? "-" : (FO(man, "id") as string ?? "?");
    pronto = man == null && parado < 0.01f && !ped.Pulando && chao && v >= 4.4f;
    return $"man={nomeMan} parado={parado:F2} chão={(chao ? 1 : 0)} fase={FO(ped, "fase")}";
  }
  static Vector3[] vRodaT, vRodaF; static Transform tRodaT, tRodaF;
  /// <summary>Vértice mais baixo da roda × chão de verdade embaixo dele (mm; negativo = dentro do chão).</summary>
  static float RodaChao(PipaVerse.Bicicleta b, bool tras) {
    if (tRodaT == null || tRodaF == null || !tRodaT.IsChildOf(b.transform)) {
      foreach (var mf in b.GetComponentsInChildren<MeshFilter>(true)) {
        if (mf.sharedMesh == null) continue;
        if (mf.name.StartsWith("Back Wheel")) { tRodaT = mf.transform; vRodaT = mf.sharedMesh.vertices; }
        if (mf.name.StartsWith("Front Wheel")) { tRodaF = mf.transform; vRodaF = mf.sharedMesh.vertices; }
      }
    }
    var tr = tras ? tRodaT : tRodaF; var vs = tras ? vRodaT : vRodaF; if (tr == null || vs == null) return float.NaN;
    Vector3 baixo = Vector3.zero; float yMin = float.MaxValue;
    for (int i = 0; i < vs.Length; i++) { var w = tr.TransformPoint(vs[i]); if (w.y < yMin) { yMin = w.y; baixo = w; } }
    return PipaVerse.Bicicleta.ChaoY(baixo + Vector3.up * 0.3f, out float yc) ? (yMin - yc) * 1000f : float.NaN;
  }
  static Mesh assada;
  /// <summary>Contato de UM pé com o SEU pedal, na malha assada do avatar: só vértices a ≤ 25 cm deste tornozelo e mais perto dele que
  /// do outro tornozelo; o pedal é o de centro mais perto deste tornozelo. gap = menor distância de um vértice de fora até a caixa da
  /// malha do pedal (mm); dentro = profundidade do vértice mais fundo (mm, distância à face mais perto, escala em MÓDULO).
  /// O pedal é uma caixa chanfrada de 48 vértices (94,8 × 16,8 × 76,9 mm), então a caixa da malha é a própria malha (± chanfro).</summary>
  static string ContatoPe(PipaVerse.Bicicleta bike, Animator an, bool esq, out float gap, out float dentro) {
    gap = 999f; dentro = 0f;
    var osso = an.GetBoneTransform(esq ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot); var outro = an.GetBoneTransform(esq ? HumanBodyBones.RightFoot : HumanBodyBones.LeftFoot);
    if (osso == null || outro == null) return "sem osso do pé";
    var pf = bike.GetComponentsInChildren<MeshFilter>().Where(m => m.name.StartsWith("Pedal") && m.sharedMesh != null).OrderBy(m => (C(m.transform) - osso.position).sqrMagnitude).FirstOrDefault();
    if (pf == null) return "sem pedal";
    var b = pf.sharedMesh.bounds; var sc = pf.transform.lossyScale; sc = new Vector3(Mathf.Abs(sc.x), Mathf.Abs(sc.y), Mathf.Abs(sc.z));
    if (assada == null) assada = new Mesh();
    int n = 0, nDentro = 0;
    foreach (var smr in an.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r.enabled && r.gameObject.activeInHierarchy && r.sharedMesh != null)) {
      smr.BakeMesh(assada, true); var vs = assada.vertices; var tr = smr.transform;
      for (int i = 0; i < vs.Length; i++) {
        var w = tr.position + tr.rotation * vs[i];
        float dO = (w - osso.position).sqrMagnitude; if (dO > 0.0625f || dO > (w - outro.position).sqrMagnitude) continue;
        n++;
        var lp = pf.transform.InverseTransformPoint(w);
        var c = new Vector3(Mathf.Clamp(lp.x, b.min.x, b.max.x), Mathf.Clamp(lp.y, b.min.y, b.max.y), Mathf.Clamp(lp.z, b.min.z, b.max.z));
        float d = (w - pf.transform.TransformPoint(c)).magnitude;
        if (d > 1e-6f) { gap = Mathf.Min(gap, d * 1000f); continue; }
        nDentro++; gap = 0f;
        float dp = Mathf.Min(Mathf.Min((lp.x - b.min.x) * sc.x, (b.max.x - lp.x) * sc.x), Mathf.Min(Mathf.Min((lp.y - b.min.y) * sc.y, (b.max.y - lp.y) * sc.y), Mathf.Min((lp.z - b.min.z) * sc.z, (b.max.z - lp.z) * sc.z)));
        dentro = Mathf.Max(dentro, dp * 1000f);
      }
    }
    var tam = Vector3.Scale(b.size, sc) * 1000f;
    return $"{(esq ? "esq" : "dir")}×{pf.name} ({tam.x:F0}×{tam.y:F0}×{tam.z:F0} mm): {(nDentro > 0 ? $"DENTRO {dentro:F1} mm ({nDentro} vért.)" : $"folga {gap:F1} mm")} [{n} vért. do pé]";
  }
  static string Contatos(PipaVerse.Bicicleta bike, Animator an, string onde, bool soOMaisPerto) {
    string e = ContatoPe(bike, an, true, out float ge, out float de), d = ContatoPe(bike, an, false, out float gd, out float dd);
    float gap = soOMaisPerto ? Mathf.Min(ge, gd) : Mathf.Max(ge, gd), den = Mathf.Max(de, dd);
    if (gap > 8f) motivoMalha = (motivoMalha == null ? "" : motivoMalha + "; ") + $"{onde}: pé a {gap:F1} mm do pedal (> 8 mm)";
    if (den > 1f) motivoMalha = (motivoMalha == null ? "" : motivoMalha + "; ") + $"{onde}: pé {den:F1} mm DENTRO do pedal (> 1 mm)";
    return $"{onde}: {e} | {d}";
  }
  /// <summary>Pose PARADA (os 2 pés no chão): sola × chão NA MALHA — o vértice mais baixo do pé (≤ 25 cm do tornozelo e mais perto dele
  /// que do outro) contra o chão de verdade embaixo dele (Bicicleta.ChaoY, ignora a bike). Lei: folga ≤ 8 mm e nada dentro > 1 mm.</summary>
  static string SolaChao(Animator an, bool esq) {
    var osso = an.GetBoneTransform(esq ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot); var outro = an.GetBoneTransform(esq ? HumanBodyBones.RightFoot : HumanBodyBones.LeftFoot);
    if (osso == null || outro == null) return "sem osso do pé";
    if (assada == null) assada = new Mesh();
    Vector3 baixo = Vector3.zero; float yMin = float.MaxValue; int n = 0;
    foreach (var smr in an.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r.enabled && r.gameObject.activeInHierarchy && r.sharedMesh != null)) {
      smr.BakeMesh(assada, true); var vs = assada.vertices; var tr = smr.transform;
      for (int i = 0; i < vs.Length; i++) {
        var w = tr.position + tr.rotation * vs[i];
        float dO = (w - osso.position).sqrMagnitude; if (dO > 0.0625f || dO > (w - outro.position).sqrMagnitude) continue;
        n++; if (w.y < yMin) { yMin = w.y; baixo = w; }
      }
    }
    if (n == 0) return (esq ? "esq" : "dir") + ": sem vértices do pé";
    if (!PipaVerse.Bicicleta.ChaoY(baixo, out float yc)) return (esq ? "esq" : "dir") + ": sem chão embaixo";
    float d = (yMin - yc) * 1000f;
    string onde = "pose parada sola " + (esq ? "esq" : "dir");
    if (d > 8f) motivoMalha = (motivoMalha == null ? "" : motivoMalha + "; ") + $"{onde}: {d:F1} mm ACIMA do chão (> 8 mm)";
    if (d < -1f) motivoMalha = (motivoMalha == null ? "" : motivoMalha + "; ") + $"{onde}: {-d:F1} mm DENTRO do chão (> 1 mm)";
    return $"sola {(esq ? "esq" : "dir")}×chão {(d >= 0 ? $"folga {d:F1} mm" : $"DENTRO {-d:F1} mm")} [{n} vért.]";
  }
  /// <summary>Rodada9: chão de verdade embaixo de cada pé (osso do pé e dos dedos) MENOS o chão da linha das rodas (Bicicleta.ChaoY no
  /// centro da bike, onde a pose parada é posta) — mostra se a rua ao lado é mais alta (causa da sola dentro do chão).</summary>
  static string ChaoPes(PipaVerse.Bicicleta b, Animator an) {
    if (b == null || !PipaVerse.Bicicleta.ChaoY(b.transform.position, out float yb)) return "chão da bike: ?";
    string Um(HumanBodyBones h) { var o = an.GetBoneTransform(h); return o != null && PipaVerse.Bicicleta.ChaoY(o.position, out float y) ? $"{(y - yb) * 1000f:F1}" : "?"; }
    return $"chão sob o pé − chão da bike (mm): E pé {Um(HumanBodyBones.LeftFoot)} dedos {Um(HumanBodyBones.LeftToes)} | D pé {Um(HumanBodyBones.RightFoot)} dedos {Um(HumanBodyBones.RightToes)}";
  }
  static float PePedal(PipaVerse.Bicicleta bike, Animator an) {
    var pedais = bike.GetComponentsInChildren<Renderer>().Where(r => r.name.StartsWith("Pedal")).Select(r => r.bounds.center).ToArray();
    float Pe(Transform f) => pedais.Length == 0 || f == null ? -1 : pedais.Min(p => Vector3.Distance(p, f.position)) * 1000f;
    return Mathf.Max(Pe(an.GetBoneTransform(HumanBodyBones.LeftFoot)), Pe(an.GetBoneTransform(HumanBodyBones.RightFoot)));
  }

  static void Tick() {
    if (!EditorApplication.isPlaying) { Fim("saiu do Play"); return; }
    if (Time.frameCount == ultQuadro) return; ultQuadro = Time.frameCount;
    float t = Time.time;
    var j = PipaVerse.Jogador.Atual ?? Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return;
    var ped = j.GetComponent<PipaVerse.Pedalar>(); if (ped == null) return;
    var an = j.GetComponentsInChildren<Animator>().FirstOrDefault(x => x.isHuman && x.isActiveAndEnabled);
    FecharFala();
    if (fase == 0) {
      if (ped.Ativo) { ped.Desmontar(); return; }
      ruaYaw = PipaVerse.Tri.YawDe(DIR); ruaP = PONTO; if (PipaVerse.Bicicleta.ChaoY(PONTO + Vector3.up, out float y0)) ruaP.y = y0;
      bk = PipaVerse.Bicicleta.Todos.Where(x => x != null && !x.Montada && x.gameObject.activeInHierarchy).OrderBy(x => (x.transform.position - ruaP).sqrMagnitude).FirstOrDefault();
      if (bk == null) { Fim("PROVA INVÁLIDA: sem BMX livre"); return; }
      bkPos0 = bk.transform.position; bkYaw0 = PipaVerse.Tri.YawDe(bk.transform.forward);
      j.Teleportar(ruaP - (PipaVerse.Tri.Rot(ruaYaw) * Vector3.right) * 0.6f); j.Virar(ruaYaw);
      bk.Estacionar(ruaP, ruaYaw); Physics.SyncTransforms();
      log.AppendLine($"ponto {ruaP} rumo {ruaYaw * Mathf.Rad2Deg:F0}°, BMX {bk.name} (vinha de {bkPos0})");
      fase = 1; tF0 = t; return;
    }
    if (fase == 1) {
      if (ped.Ativo && !ped.Animando && t - tF0 > 1.2f) {
        if (an == null || ped.Bike == null) { if (t - tF0 > 8f) Fim("PROVA INVÁLIDA: sem Animator/bike"); return; }
        log.AppendLine($"montado em {t - tF0:F1} s (tentativas {tentativas}) — pose parada: " + SolaChao(an, true) + " | " + SolaChao(an, false) + " | " + ChaoPes(ped.Bike, an) + " | sobeSola=" + (F<float>(ped, "sobeSola") * 1000f).ToString("F1") + " mm");
        AcharManoplas(ped.Bike); CameraDeLado(ped.Bike);
        fase = 3; tK = tSub = t; sub = 0; return;
      }
      if (!ped.Ativo && t - tF0 > 0.5f + tentativas * 1.0f) {
        tentativas++; bool ok = ped.AlternarMontar(true);
        log.AppendLine($"montar tentativa {tentativas} -> {ok}");
        if (!ok) { j.Teleportar(ruaP - (PipaVerse.Tri.Rot(ruaYaw) * Vector3.right) * 0.6f); bk.Estacionar(ruaP, ruaYaw); Physics.SyncTransforms(); }
      }
      if (t - tF0 > 8f) Fim("PROVA INVÁLIDA: não montou em 8 s");
      return;
    }
    if (fase != 3) return;
    if (!ped.Ativo) { Fim($"PROVA INVÁLIDA: desmontou em k={t - tK:F2} s"); return; }
    var bike = ped.Bike; if (bike == null || an == null) return;
    double k = t - tK, ks = t - tSub;
    string est = Estado(ped, out bool pronto);
    if (k == 0) { ScreenCapture.CaptureScreenshot(D + "fotos/t02_prova11_parado.png"); log.AppendLine("  [foto t02_prova11_parado.png]"); }
    CameraDeLado(bike);
    float vAgora = F<float>(ped, "v"), sprAgora = F<float>(ped, "sprint"); vMax = Mathf.Max(vMax, vAgora);
    switch (sub) {
      case 0:   // W até o Pedalar ficar pronto para pular (e, antes do 1º pulo, 10 amostras de contato pedalando em 1 s)
        teclas = new[] { Key.W };
        if (ip == 0 && pronto && ks >= 1.0 && amostras < 10 && Time.frameCount % 6 == 0) {
          amostras++; log.AppendLine("  " + Contatos(bike, an, $"pedalando (amostra {amostras}/10)", false));
        }
        if (pronto && ks >= (ip == 0 ? 2.0 : 1.2) && (ip > 0 || amostras >= 10)) { sub = 1; tSub = t; tentPulo++; log.AppendLine($"  -> Espaço do pulo {(ip == 0 ? "D" : "A")} (tentativa {tentPulo}) com {est}"); }
        else if (ks > 8.0) { Fim($"PROVA INVÁLIDA: o Pedalar não ficou pronto para pular em 8 s ({est})"); return; }
        break;
      case 1: teclas = new[] { Key.W, Key.Space }; if (ks >= 0.12) { sub = 2; tSub = t; } break;
      case 2:
        teclas = new[] { Key.W, LADO[ip] };
        if (!viuPul[ip] && ks >= 0.4) {
          if (tentPulo < 3) { log.AppendLine($"  !! o Espaço não virou pulo ({est}) — de novo"); sub = 0; tSub = t; break; }
          Fim($"PROVA INVÁLIDA: 3 Espaços sem pulo no pulo {(ip == 0 ? "D" : "A")} ({est})"); return;
        }
        if (ks >= 1.2) { ip++; tentPulo = 0; sub = ip >= 2 ? 4 : 0; tSub = t; }
        break;
      case 4:   // W+Shift: RÁPIDO (5,0–6,5 m/s, em pé) e depois SPRINT (sprint ≥ 0,95) — 5 amostras de contato cada, com foto
        teclas = new[] { Key.W, Key.LeftShift };
        if (amR < 5 && vAgora >= 5.0f && vAgora <= 6.5f && Time.frameCount % 3 == 0) {
          amR++; log.AppendLine($"  {Contatos(bike, an, $"rápido v={vAgora:F1} (amostra {amR}/5)", false)}");
          if (amR == 3) { ScreenCapture.CaptureScreenshot(D + "fotos/t02_prova11_rapido.png"); log.AppendLine("  [foto t02_prova11_rapido.png]"); }
        }
        if (amS < 5 && sprAgora >= 0.95f && Time.frameCount % 6 == 0) {
          amS++; log.AppendLine($"  {Contatos(bike, an, $"sprint v={vAgora:F1} (amostra {amS}/5)", false)}");
          if (amS == 3) { ScreenCapture.CaptureScreenshot(D + "fotos/t02_prova11_sprint.png"); log.AppendLine("  [foto t02_prova11_sprint.png]"); }
        }
        if (amS >= 5 || ks > 10.0) { if (amS < 5) log.AppendLine($"  !! sprint não completou 5 amostras em 10 s (v máx {vMax:F1}, sprint {sprAgora:F2}, rápido {amR}/5)"); sub = 3; tSub = t; }
        break;
      case 3: teclas = new Key[0]; if (ks > 3.0) { Fim("ok"); return; } break;
    }
    Transform Bn(HumanBodyBones h) => an.GetBoneTransform(h);
    var fh = bike.transform.forward; fh.y = 0; fh.Normalize();
    float rollB = Roll(bike.transform.up, fh);
    var hips = Bn(HumanBodyBones.Hips); var neck = Bn(HumanBodyBones.Neck) ?? Bn(HumanBodyBones.Head);
    float rollC = Roll((neck.position - hips.position).normalized, fh);
    float pe = PePedal(bike, an);
    float mao = Mathf.Max(gripE ? Vector3.Distance(C(gripE), Bn(HumanBodyBones.LeftHand).position) * 1000f : -1, gripD ? Vector3.Distance(C(gripD), Bn(HumanBodyBones.RightHand).position) * 1000f : -1);
    bool pul = ped.Pulando, noAr = F<bool>(ped, "noAr"); float inc = F<float>(ped, "inclina"), yaw = F<float>(ped, "yaw") * Mathf.Rad2Deg, vNow = F<float>(ped, "v");
    float dif = rollC - rollB;
    float jE = Ang(Bn(HumanBodyBones.LeftUpperLeg), Bn(HumanBodyBones.LeftLowerLeg), Bn(HumanBodyBones.LeftFoot)), jD = Ang(Bn(HumanBodyBones.RightUpperLeg), Bn(HumanBodyBones.RightLowerLeg), Bn(HumanBodyBones.RightFoot));
    float cE = Ang(Bn(HumanBodyBones.LeftUpperArm), Bn(HumanBodyBones.LeftLowerArm), Bn(HumanBodyBones.LeftHand)), cD = Ang(Bn(HumanBodyBones.RightUpperArm), Bn(HumanBodyBones.RightLowerArm), Bn(HumanBodyBones.RightHand));
    if (pul && !antPul) { ipMed = Mathf.Min(ip, 1); viuPul[ipMed] = true; baseDif[ipMed] = difAnt; basePe[ipMed] = peAnt; baseMao[ipMed] = maoAnt; yawIni[ipMed] = yaw; log.AppendLine($"  -- pulo {(ipMed == 0 ? "D" : "A")}: base corpo−bike {difAnt:F1}°, pé(osso)×pedal {peAnt:F0} mm, mão×manopla {maoAnt:F0} mm"); }
    if (pul) {
      int i = ipMed; yawFim[i] = yaw;
      if (noAr) {
        if (!noArVisto[i]) { noArVisto[i] = true; tDecolou[i] = k; }
        maxInc[i] = Mathf.Max(maxInc[i], Mathf.Abs(inc)); maxRollB[i] = Mathf.Max(maxRollB[i], Mathf.Abs(rollB)); maxRollC[i] = Mathf.Max(maxRollC[i], Mathf.Abs(rollC));
        maxDif[i] = Mathf.Max(maxDif[i], Mathf.Abs(dif - baseDif[i])); maxPe[i] = Mathf.Max(maxPe[i], Mathf.Abs(pe - basePe[i])); maxMao[i] = Mathf.Max(maxMao[i], Mathf.Abs(mao - baseMao[i]));
        if (fotos <= 2 * i && k - tDecolou[i] >= 0.22) {
          log.AppendLine("  " + Contatos(bike, an, $"no ar, pulo {(i == 0 ? "D" : "A")}", false));
          fotos++; ScreenCapture.CaptureScreenshot(D + $"fotos/t02_prova11_pulo_{(i == 0 ? "D" : "A")}.png"); log.AppendLine($"  [foto t02_prova11_pulo_{(i == 0 ? "D" : "A")}.png]");
        } else if (fotos == 2 * i + 1 && k - tDecolou[i] >= 0.30) {
          log.AppendLine("  " + Contatos(bike, an, $"no ar +0,30 s, pulo {(i == 0 ? "D" : "A")}", false));
          fotos++; ScreenCapture.CaptureScreenshot(D + $"fotos/t02_prova11_pulo_{(i == 0 ? "D" : "A")}_030.png"); log.AppendLine($"  [foto t02_prova11_pulo_{(i == 0 ? "D" : "A")}_030.png, mão×manopla {mao:F0} mm]");
        }
      }
    }
    if (!pul && !noAr && mao > 0) {
      if (sub == 4 && sprAgora >= 0.95f) { maoMinS = Mathf.Min(maoMinS, mao); maoMaxS = Mathf.Max(maoMaxS, mao); }
      else if (sub == 4 && vAgora >= 5.0f) { maoMinR = Mathf.Min(maoMinR, mao); maoMaxR = Mathf.Max(maoMaxR, mao); }
      else if (sub == 0 && pronto) { maoMinChao = Mathf.Min(maoMinChao, mao); maoMaxChao = Mathf.Max(maoMaxChao, mao); }
    }
    antPul = pul; difAnt = dif; peAnt = pe; maoAnt = mao;
    log.AppendLine($"{k:F3}s q{Time.frameCount} sub{sub} tecla={string.Join("+", teclas)} {est} pul={(pul ? 1 : 0)} ar={(noAr ? 1 : 0)} v={vNow:F2} yaw={yaw:F1} inclina={inc:F1} | rollBike={rollB:F1} rollCorpo={rollC:F1} corpo−bike={dif:F1} | mão×manopla={mao:F0}mm | joelho E/D {jE:F0}/{jD:F0} cotovelo E/D {cE:F0}/{cD:F0} guid={GuidAng(ped):F1} qP={F<float>(ped, "qPulo"):F2} sai={F<float>(ped, "saiPulo"):F2} quad={(PipaVerse.Bicicleta.ChaoY(hips.position, out float yq) ? hips.position.y - yq : float.NaN):F3} rodaT={(pul ? RodaChao(bike, true) : float.NaN):F1} rodaF={(pul ? RodaChao(bike, false) : float.NaN):F1} quadB={hips.position.y - bike.transform.position.y:F3}");
  }
  static void Fim(string porque) {
    EditorApplication.update -= Tick; teclas = new Key[0]; Time.captureDeltaTime = 0f;
    try { var rg = Rig(); if (rg != null) rg.retrato = null; } catch { }
    InputSystem.onBeforeUpdate -= B; try { var kb = Keyboard.current; if (kb != null) InputState.Change(kb, new KeyboardState(), InputUpdateType.Dynamic); } catch { }
    if (porque == "ok" && (!noArVisto[0] || !noArVisto[1])) porque = "PROVA INVÁLIDA: pulo sem sair do chão (no ar=False)";
    var sb = new System.Text.StringBuilder();
    sb.AppendLine($"=== t02 prova11 {System.DateTime.Now:HH:mm:ss}: {porque}");
    for (int i = 0; i < 2; i++)
      sb.AppendLine($"PULO {(i == 0 ? "D" : "A")}: no ar={noArVisto[i]} | inclinação máx {maxInc[i]:F1}° | roll bike máx {maxRollB[i]:F1}° | roll corpo máx {maxRollC[i]:F1}° | DESVIO corpo×bike máx {maxDif[i]:F1}° | mão×manopla varia até {maxMao[i]:F0} mm | yaw no pulo {yawIni[i]:F1}→{yawFim[i]:F1} ({Mathf.DeltaAngle(yawIni[i], yawFim[i]):F1}°) | ANTES (corpo sem a inclinação) o desvio seria {maxInc[i]:F1}°");
    sb.AppendLine($"VELOCIDADES: devagar 4,5 m/s (10 amostras) | rápido 5,0–6,5 m/s: {amR}/5 amostras | sprint: {amS}/5 amostras | v máx {vMax:F1} m/s");
    sb.AppendLine($"MÃO×MANOPLA (pulso×centro da manopla) no chão: devagar {maoMinChao:F0}–{maoMaxChao:F0} mm | rápido {maoMinR:F0}–{maoMaxR:F0} mm | sprint {maoMinS:F0}–{maoMaxS:F0} mm");
    sb.AppendLine("CONTATO NA MALHA (Lei do Eduardo: folga ≤ 8 mm, nada dentro > 1 mm): " + (motivoMalha ?? "OK em todos os instantes medidos (pose parada sola×chão, 10 pedalando devagar, 5 rápido, 5 sprint, no ar D e A)"));
    sb.AppendLine("CRITÉRIO: no ar=True nos 2; inclinação máx > 5°; DESVIO ≤ 1° (fora o 1º 0,15 s da decolagem, ver quadro a quadro); mão×manopla varia ≤ 8 mm; contato acima.");
    try { var j = PipaVerse.Jogador.Atual; var ped = j != null ? j.GetComponent<PipaVerse.Pedalar>() : null; if (ped != null && ped.Ativo) ped.Desmontar(); if (bk != null) bk.Estacionar(bkPos0, bkYaw0); } catch { }
    System.IO.File.WriteAllText(D + "play_prova11.txt", sb.ToString() + "\n" + log.ToString());
    System.IO.File.WriteAllText(D + "play_prova11_pronto.txt", sb.ToString());
  }
}
