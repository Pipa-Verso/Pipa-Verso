// 13/11/2026 (t02 — RODADA 4 da prova). A prova3 (02:10) saiu "montado mas nenhum pé no pedal (mais perto 159 mm)" — de novo erro
// DA PROVA: ela media do osso LeftFoot/RightFoot (= a ARTICULAÇÃO DO TORNOZELO, ~8 cm acima da sola) até o centro da caixa do pedal.
// Com o pé certo no pedal, a bola do pé fica ~13–14 cm à frente do tornozelo e o tornozelo ~8 cm acima: raiz(0,08² + 0,14²) ≈ 0,16 m,
// ou seja, 159 mm é o pé apoiado. O osso não serve para a Lei do Eduardo (contato na MALHA ≤ 8 mm). Esta versão mede na MALHA:
//  • malha do avatar assada (SkinnedMeshRenderer.BakeMesh), só os vértices a ≤ 25 cm do tornozelo (sapato/pé), contra a caixa da
//    malha de cada pedal (MeshFilter "Pedal*", no espaço do pedal): distância mínima em mm e penetração (vértice dentro do pedal);
//  • confere o próprio método: se nenhum vértice ficar perto do osso, tenta a outra conversão (escala) e registra qual usou;
//  • montado (pose parada) = o pé do pedal com contato ≤ 8 mm; pedalando 1,5 s = os DOIS pés ≤ 8 mm; no meio de cada pulo, idem;
//  • penetração > 8 mm também reprova (objeto sólido). Saída em rodada4/.
// 13/11/2026 (t02 — RODADA 3 da prova). A prova2 (00:47) saiu "PROVA INVÁLIDA: montado mas pé×pedal=381 mm" — erro DA PROVA:
// ao terminar de montar a bike fica na pose parada (Pedalar.cs:242 "ao terminar de montar já está na pose parada", pose_parado_bmx)
// com UM pé no chão; a prova exigia os DOIS pés no pedal (máximo dos dois ≤ 80 mm) antes de apertar W. O mesmo 381 mm constante
// aparece na Fase B parado; a t31 montou a MESMA bike (BMX_Vermelha_oficina) na mesma sessão e fez 9 manobras. Agora:
//  • montado = fase Andando + o pé MAIS PERTO no pedal (≤ 80 mm);
//  • depois de 1,5 s de W (pedalando) os DOIS pés têm que estar no pedal (≤ 80 mm) — senão "PROVA INVÁLIDA: pé fora do pedal pedalando".
// 12/11/2026 23:xx (t02 — "Manobras de bike 1", RODADA 2). A prova 1 (21:56) foi INVÁLIDA: a BMX da oficina (4,0;67) fica no
// gatilho da missão do Cap. 1 — abriu a fala do Marreco ("Esse é o Marreco...") e o jogador ficou parado (v=0,00, pé×pedal 381 mm,
// "no ar=False" nos dois pulos). Esta versão:
//  • vai para a reta aberta do campo do parque (770,75; 0,50; 38,08) rumo (0,92;0;−0,38), 80 m livres (onde t17/t31 rodaram sem fala);
//  • fecha qualquer fala aberta (Dialogo.Cancelar) e registra que fechou;
//  • monta com repetição até 8 s e SÓ começa se estiver montado de verdade (Ativo, fase Andando, pé×pedal ≤ 80 mm); senão escreve
//    "PROVA INVÁLIDA: não montou" (nunca zeros);
//  • relógio fixo de 1/60 s (Time.captureDeltaTime) durante a prova: com o editor a ~13 fps o pulo inteiro (~0,6 s) tinha só ~8
//    quadros; com o relógio fixo são ~36 quadros medidos (igual a um PC a 60 fps);
//  • manoplas achadas pelo nome que COMEÇA com "Grip" em qualquer nível (a BMX vermelha tem Grip.002/Grip.003, não "Grip"/"Grip.001"),
//    esquerda/direita pelo lado (x local); registra também quantas peças o GuidaoBike achou (diagnóstico do guidão);
//  • confere que a bike andou (v ≥ 3 m/s antes do 1º Espaço) — senão INVÁLIDA.
// Roda DENTRO de um Play já aberto com a cidade carregada (não entra/sai do Play, não grava .cs, não troca o save). ~14 s.
// Resultado: tools/agentes_12-11/t02_manobras_bike1/rodada4/play_prova4_pronto.txt (+ play_prova4.txt quadro a quadro, fotos/).
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel;
public static class Script {
  const string D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t02_manobras_bike1/rodada4/";
  static readonly Vector3 PONTO = new Vector3(770.75f, 0.50f, 38.08f); static readonly Vector3 DIR = new Vector3(0.92f, 0f, -0.38f);
  const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
  static double tK; static int fase, ultQuadro, fotos, tentativas; static float tF0; static System.Text.StringBuilder log = new System.Text.StringBuilder();
  static Key[] teclas = new Key[0]; static PipaVerse.Bicicleta bk; static Vector3 bkPos0; static float bkYaw0, ruaYaw; static Vector3 ruaP;
  static float[] baseDif = new float[2], maxDif = new float[2], maxInc = new float[2], maxRollB = new float[2], maxRollC = new float[2], yawIni = new float[2], yawFim = new float[2];
  static float[] basePe = new float[2], maxPe = new float[2], baseMao = new float[2], maxMao = new float[2];
  static bool[] noArVisto = new bool[2]; static double[] tDecolou = new double[2]; static bool antPul; static float difAnt, peAnt, maoAnt, vAntesPulo;
  static Transform gripE, gripD; static string invalida = null; static bool conferiuPes; static string motivoMalha;

  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    Application.runInBackground = true; log.Clear(); fase = 0; fotos = 0; ultQuadro = -1; tentativas = 0; invalida = null; conferiuPes = false; motivoMalha = null; vAntesPulo = 0f; antPul = false;
    for (int i = 0; i < 2; i++) { maxDif[i] = maxInc[i] = maxRollB[i] = maxRollC[i] = maxPe[i] = maxMao[i] = 0; noArVisto[i] = false; }
    System.IO.Directory.CreateDirectory(D + "fotos");
    if (System.IO.File.Exists(D + "play_prova4_pronto.txt")) System.IO.File.Delete(D + "play_prova4_pronto.txt");
    Time.captureDeltaTime = 1f / 60f;
    EditorApplication.update -= Tick; EditorApplication.update += Tick;
    InputSystem.onBeforeUpdate -= B; InputSystem.onBeforeUpdate += B; teclas = new Key[0];
    return "t02 prova4 iniciada (~14 s de jogo; relógio 1/60) → " + D + "play_prova4_pronto.txt";
  }
  static void B() {
    var kb = Keyboard.current; if (kb == null) return;
    if (!Application.isPlaying) { InputSystem.onBeforeUpdate -= B; return; }
    if (InputState.currentUpdateType == InputUpdateType.Dynamic) InputState.Change(kb, teclas.Length > 0 ? new KeyboardState(teclas) : new KeyboardState(), InputUpdateType.Dynamic);
  }
  static T F<T>(object o, string n) => (T)o.GetType().GetField(n, BF).GetValue(o);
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
    string guid = "?";
    try { var gb = typeof(PipaVerse.Pedalar).GetField("guidaoBike", BF).GetValue(PipaVerse.Jogador.Atual.GetComponent<PipaVerse.Pedalar>());
      var ts = gb.GetType().GetField("ts", BF).GetValue(gb) as Transform[];
      guid = $"GuidaoBike achou {(ts == null ? 0 : ts.Length)} peças de 9 (temE={gb.GetType().GetField("temE", BF).GetValue(gb)} temD={gb.GetType().GetField("temD", BF).GetValue(gb)})"; } catch (System.Exception e) { guid = "GuidaoBike: " + e.Message; }
    log.AppendLine($"manoplas: {gs.Count} ({string.Join(",", gs.Select(g => g.name))}) E={gripE?.name} D={gripD?.name} | {guid} | filhos da bike: {string.Join(",", b.transform.Cast<Transform>().Select(t => t.name))}");
  }
  static Mesh assada; static string metodo = "?";
  /// <summary>Contato pé×pedal NA MALHA (mm): menor distância dos vértices do sapato/pé (≤ 25 cm do tornozelo) à caixa da malha dos
  /// pedais; penetracao = o quanto o vértice mais fundo está dentro do pedal (mm). -1 = não achou a malha.</summary>
  static float ContatoMalha(PipaVerse.Bicicleta bike, Animator an, bool esq, out float penetracao, out int nVert) {
    penetracao = 0f; nVert = 0; var osso = an.GetBoneTransform(esq ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot); if (osso == null) return -1f;
    var pedais = bike.GetComponentsInChildren<MeshFilter>().Where(m => m.name.StartsWith("Pedal") && m.sharedMesh != null).ToArray(); if (pedais.Length == 0) return -1f;
    var smrs = an.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r.enabled && r.gameObject.activeInHierarchy && r.sharedMesh != null).ToArray();
    if (assada == null) assada = new Mesh();
    float melhor = 9.99f;
    for (int modo = 0; modo < 2 && nVert == 0; modo++) {
      foreach (var smr in smrs) {
        smr.BakeMesh(assada, modo == 0); var vs = assada.vertices; var tr = smr.transform; var m = tr.localToWorldMatrix;
        for (int i = 0; i < vs.Length; i++) {
          var w = modo == 0 ? tr.position + tr.rotation * vs[i] : m.MultiplyPoint3x4(vs[i]);
          if ((w - osso.position).sqrMagnitude > 0.0625f) continue;
          nVert++;
          foreach (var pf in pedais) {
            var lp = pf.transform.InverseTransformPoint(w); var b = pf.sharedMesh.bounds;
            var c = new Vector3(Mathf.Clamp(lp.x, b.min.x, b.max.x), Mathf.Clamp(lp.y, b.min.y, b.max.y), Mathf.Clamp(lp.z, b.min.z, b.max.z));
            float d = (w - pf.transform.TransformPoint(c)).magnitude;
            if (d < 1e-6f) {
              var sc = pf.transform.lossyScale;
              float dp = Mathf.Min(Mathf.Min((lp.x - b.min.x) * sc.x, (b.max.x - lp.x) * sc.x), Mathf.Min(Mathf.Min((lp.y - b.min.y) * sc.y, (b.max.y - lp.y) * sc.y), Mathf.Min((lp.z - b.min.z) * sc.z, (b.max.z - lp.z) * sc.z)));
              penetracao = Mathf.Max(penetracao, Mathf.Abs(dp));
            }
            melhor = Mathf.Min(melhor, d);
          }
        }
      }
      metodo = modo == 0 ? "BakeMesh(escala)+pos/rot" : "BakeMesh+localToWorld";
    }
    penetracao *= 1000f;
    return nVert == 0 ? -1f : melhor * 1000f;
  }
  static string Contatos(PipaVerse.Bicicleta bike, Animator an, out float pior, out float melhorPe, out float penMax) {
    float e = ContatoMalha(bike, an, true, out float pe_, out int ne), d = ContatoMalha(bike, an, false, out float pd_, out int nd);
    pior = (e < 0f || d < 0f) ? 999f : Mathf.Max(e, d); melhorPe = (e < 0f && d < 0f) ? 999f : Mathf.Min(e < 0f ? 999f : e, d < 0f ? 999f : d); penMax = Mathf.Max(pe_, pd_);
    return $"MALHA pé×pedal: esq {e:F1} mm (dentro {pe_:F1} mm, {ne} vért.) | dir {d:F1} mm (dentro {pd_:F1} mm, {nd} vért.) | método {metodo}";
  }
  static float PePedalMin(PipaVerse.Bicicleta bike, Animator an) {
    var pedais = bike.GetComponentsInChildren<Renderer>().Where(r => r.name.StartsWith("Pedal")).Select(r => r.bounds.center).ToArray();
    float Pe(Transform f) => pedais.Length == 0 || f == null ? 9999f : pedais.Min(p => Vector3.Distance(p, f.position)) * 1000f;
    return Mathf.Min(Pe(an.GetBoneTransform(HumanBodyBones.LeftFoot)), Pe(an.GetBoneTransform(HumanBodyBones.RightFoot)));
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
    if (fase == 1) {   // monta: tenta a cada 1 s até 8 s; só segue montado de verdade
      if (ped.Ativo && !ped.Animando && t - tF0 > 1.2f) {
        if (an == null || ped.Bike == null) { if (t - tF0 > 8f) Fim("PROVA INVÁLIDA: sem Animator/bike"); return; }
        string cm = Contatos(ped.Bike, an, out float piorM, out float melhorM, out float penM);
        log.AppendLine($"montado (pose parada, um pé no chão) em {t - tF0:F1} s (tentativas {tentativas}): {cm} | osso tornozelo×centro do pedal {PePedalMin(ped.Bike, an):F0} mm (só referência)");
        if (melhorM > 8f) motivoMalha = $"pose parada: o pé do pedal está a {melhorM:F1} mm da malha do pedal (> 8 mm)";
        if (penM > 8f) motivoMalha = (motivoMalha == null ? "" : motivoMalha + "; ") + $"pé {penM:F1} mm DENTRO do pedal";
        AcharManoplas(ped.Bike);
        fase = 3; tK = t; log.AppendLine("teclas: 0–2,5 s W | 2,5 Espaço | 2,62–3,8 D | 3,8–5,5 W | 5,5 Espaço | 5,62–6,8 A | 6,8–7,5 W"); return;
      }
      if (!ped.Ativo && t - tF0 > 0.5f + tentativas * 1.0f) {
        tentativas++; bool ok = ped.AlternarMontar(true);
        log.AppendLine($"montar tentativa {tentativas} -> {ok} (congelado={j.congelado} noChão={j.grounded})");
        if (!ok) { j.Teleportar(ruaP - (PipaVerse.Tri.Rot(ruaYaw) * Vector3.right) * 0.6f); bk.Estacionar(ruaP, ruaYaw); Physics.SyncTransforms(); }
      }
      if (t - tF0 > 8f) Fim("PROVA INVÁLIDA: não montou em 8 s");
      return;
    }
    if (fase != 3) return;
    double k = t - tK;
    if (k < 2.5) teclas = new[] { Key.W };
    else if (k < 2.62) teclas = new[] { Key.W, Key.Space };
    else if (k < 3.8) teclas = new[] { Key.W, Key.D };
    else if (k < 5.5) teclas = new[] { Key.W };
    else if (k < 5.62) teclas = new[] { Key.W, Key.Space };
    else if (k < 6.8) teclas = new[] { Key.W, Key.A };
    else if (k < 7.5) teclas = new[] { Key.W };
    else { teclas = new Key[0]; if (k > 8.5) { Fim(invalida ?? "ok"); } return; }
    if (!ped.Ativo) { Fim($"PROVA INVÁLIDA: desmontou em k={k:F2} s"); return; }
    float vNow = F<float>(ped, "v");
    if (k < 2.5) { vAntesPulo = vNow; if (k < 2.2) return; }
    if (k >= 1.5 && !conferiuPes && an != null && ped.Bike != null) { conferiuPes = true; string cm = Contatos(ped.Bike, an, out float pp, out _, out float pen); log.AppendLine($"  pedalando há 1,5 s: {cm}"); if (pp > 8f) motivoMalha = (motivoMalha == null ? "" : motivoMalha + "; ") + $"pedalando: pior pé a {pp:F1} mm do pedal (> 8 mm)"; if (pen > 8f) motivoMalha = (motivoMalha == null ? "" : motivoMalha + "; ") + $"pedalando: pé {pen:F1} mm dentro do pedal"; }
    if (k >= 2.5 && k < 2.52 && vAntesPulo < 3f && invalida == null) invalida = $"PROVA INVÁLIDA: a bike não andou (v={vAntesPulo:F2} m/s antes do Espaço)";
    int i = k < 5.2 ? 0 : 1;
    var bike = ped.Bike; if (bike == null || an == null) return;
    Transform Bn(HumanBodyBones h) => an.GetBoneTransform(h);
    var fh = bike.transform.forward; fh.y = 0; fh.Normalize();
    float rollB = Roll(bike.transform.up, fh);
    var hips = Bn(HumanBodyBones.Hips); var neck = Bn(HumanBodyBones.Neck) ?? Bn(HumanBodyBones.Head);
    float rollC = Roll((neck.position - hips.position).normalized, fh);
    float pe = PePedal(bike, an);
    float mao = Mathf.Max(gripE ? Vector3.Distance(C(gripE), Bn(HumanBodyBones.LeftHand).position) * 1000f : -1, gripD ? Vector3.Distance(C(gripD), Bn(HumanBodyBones.RightHand).position) * 1000f : -1);
    bool pul = ped.Pulando, noAr = F<bool>(ped, "noAr"); float inc = F<float>(ped, "inclina"), yaw = F<float>(ped, "yaw") * Mathf.Rad2Deg, gui = F<float>(ped, "guidao");
    float dif = rollC - rollB;
    float jE = Ang(Bn(HumanBodyBones.LeftUpperLeg), Bn(HumanBodyBones.LeftLowerLeg), Bn(HumanBodyBones.LeftFoot)), jD = Ang(Bn(HumanBodyBones.RightUpperLeg), Bn(HumanBodyBones.RightLowerLeg), Bn(HumanBodyBones.RightFoot));
    float cE = Ang(Bn(HumanBodyBones.LeftUpperArm), Bn(HumanBodyBones.LeftLowerArm), Bn(HumanBodyBones.LeftHand)), cD = Ang(Bn(HumanBodyBones.RightUpperArm), Bn(HumanBodyBones.RightLowerArm), Bn(HumanBodyBones.RightHand));
    if (pul && !antPul) { baseDif[i] = difAnt; basePe[i] = peAnt; baseMao[i] = maoAnt; yawIni[i] = yaw; log.AppendLine($"  -- pulo {(i == 0 ? "D" : "A")}: base corpo−bike {difAnt:F1}°, pé×pedal {peAnt:F0} mm, mão×manopla {maoAnt:F0} mm"); }
    if (pul) {
      yawFim[i] = yaw;
      if (noAr) {
        if (!noArVisto[i]) { noArVisto[i] = true; tDecolou[i] = k; }
        maxInc[i] = Mathf.Max(maxInc[i], Mathf.Abs(inc)); maxRollB[i] = Mathf.Max(maxRollB[i], Mathf.Abs(rollB)); maxRollC[i] = Mathf.Max(maxRollC[i], Mathf.Abs(rollC));
        maxDif[i] = Mathf.Max(maxDif[i], Mathf.Abs(dif - baseDif[i])); maxPe[i] = Mathf.Max(maxPe[i], Mathf.Abs(pe - basePe[i])); maxMao[i] = Mathf.Max(maxMao[i], Mathf.Abs(mao - baseMao[i]));
        if (fotos <= i && k - tDecolou[i] >= 0.22) { string cmA = Contatos(bike, an, out float ppA, out _, out float penA); log.AppendLine($"  no ar (pulo {(i == 0 ? "D" : "A")}): {cmA}"); if (ppA > 8f || penA > 8f) motivoMalha = (motivoMalha == null ? "" : motivoMalha + "; ") + $"no ar pulo {(i == 0 ? "D" : "A")}: pior {ppA:F1} mm, dentro {penA:F1} mm"; fotos++; ScreenCapture.CaptureScreenshot(D + $"fotos/t02_prova4_pulo_{(i == 0 ? "D" : "A")}.png"); log.AppendLine($"  [foto t02_prova4_pulo_{(i == 0 ? "D" : "A")}.png]"); }
      }
    }
    antPul = pul; difAnt = dif; peAnt = pe; maoAnt = mao;
    log.AppendLine($"{k:F3}s q{Time.frameCount} tecla={string.Join("+", teclas)} pul={(pul ? 1 : 0)} ar={(noAr ? 1 : 0)} v={vNow:F2} yaw={yaw:F1} guidão={gui:F2} inclina={inc:F1} | rollBike={rollB:F1} rollCorpo={rollC:F1} corpo−bike={dif:F1} | pé×pedal={pe:F0}mm mão×manopla={mao:F0}mm | joelho E/D {jE:F0}/{jD:F0} cotovelo E/D {cE:F0}/{cD:F0}");
  }
  static void Fim(string porque) {
    EditorApplication.update -= Tick; teclas = new Key[0]; Time.captureDeltaTime = 0f;
    InputSystem.onBeforeUpdate -= B; try { var kb = Keyboard.current; if (kb != null) InputState.Change(kb, new KeyboardState(), InputUpdateType.Dynamic); } catch { }
    if (porque == "ok" && (!noArVisto[0] || !noArVisto[1])) porque = "PROVA INVÁLIDA: pulo sem sair do chão (no ar=False)";
    var sb = new System.Text.StringBuilder();
    sb.AppendLine($"=== t02 prova4 {System.DateTime.Now:HH:mm:ss}: {porque}");
    for (int i = 0; i < 2; i++)
      sb.AppendLine($"PULO {(i == 0 ? "D" : "A")}: no ar={noArVisto[i]} | inclinação máx {maxInc[i]:F1}° | roll bike máx {maxRollB[i]:F1}° | roll corpo máx {maxRollC[i]:F1}° | DESVIO corpo×bike máx {maxDif[i]:F1}° | pé×pedal varia até {maxPe[i]:F0} mm | mão×manopla varia até {maxMao[i]:F0} mm | yaw no pulo {yawIni[i]:F1}→{yawFim[i]:F1} ({Mathf.DeltaAngle(yawIni[i], yawFim[i]):F1}°) | ANTES (corpo sem a inclinação) o desvio seria {maxInc[i]:F1}°");
    sb.AppendLine("CONTATO NA MALHA (Lei do Eduardo, ≤ 8 mm, nada dentro > 8 mm): " + (motivoMalha ?? "OK em todos os pontos medidos (montado, pedalando, no ar)"));
    sb.AppendLine("CRITÉRIO: no ar=True nos 2; inclinação máx > 5° (D/A inclinou); DESVIO ≤ 1°; pé×pedal e mão×manopla variam ≤ 8 mm; |yaw| muda no ar.");
    try { var j = PipaVerse.Jogador.Atual; var ped = j != null ? j.GetComponent<PipaVerse.Pedalar>() : null; if (ped != null && ped.Ativo) ped.Desmontar(); if (bk != null) bk.Estacionar(bkPos0, bkYaw0); } catch { }
    System.IO.File.WriteAllText(D + "play_prova4.txt", sb.ToString() + "\n" + log.ToString());
    System.IO.File.WriteAllText(D + "play_prova4_pronto.txt", sb.ToString());
  }
}
