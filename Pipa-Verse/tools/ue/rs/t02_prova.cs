// 12/11/2026 (t02 — "Manobras de bike 1"): EM PLAY, com TECLAS REAIS (Input System, como o a9_zb): monta na BMX numa rua
// livre perto, W 2,5 s, Espaço (toque) e D segurado no ar; W; Espaço e A segurado no ar. Registra QUADRO A QUADRO a inclinação da
// bike × a do corpo (quadril→pescoço), pé×pedal, mão×manopla, joelhos/cotovelos, yaw. Prints no meio de cada pulo.
// t02_prova: roda DENTRO de um Play já aberto com a cidade carregada (não entra/sai do Play, não grava nada). Resultado em ~15 s: play_depois_pronto.txt
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel;
public static class Script {
  const string ARG = "depois"; const string D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t02_manobras_bike1/";
  const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
  static double t0, tK; static int fase, ultQuadro, fotos; static System.Text.StringBuilder log = new System.Text.StringBuilder();
  static Key[] teclas = new Key[0]; static PipaVerse.Bicicleta bk; static Vector3 bkPos0; static float bkYaw0;
  static Vector3 ruaP; static float ruaYaw;
  // resumo por pulo (0 = D, 1 = A)
  static float[] baseDif = new float[2], maxDif = new float[2], maxInc = new float[2], maxRollB = new float[2], maxRollC = new float[2], yawIni = new float[2], yawFim = new float[2];
  static float[] basePe = new float[2], maxPe = new float[2], baseMao = new float[2], maxMao = new float[2];
  static bool[] noArVisto = new bool[2]; static double[] tDecolou = new double[2]; static bool antPul;
  static float difAnt, peAnt, maoAnt;

  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    Application.runInBackground = true; log.Clear(); fase = 0; fotos = 0; ultQuadro = -1; t0 = EditorApplication.timeSinceStartup;
    for (int i = 0; i < 2; i++) { maxDif[i] = maxInc[i] = maxRollB[i] = maxRollC[i] = maxPe[i] = maxMao[i] = 0; noArVisto[i] = false; }
    EditorApplication.update -= Tick; EditorApplication.update += Tick;
    InputSystem.onBeforeUpdate -= B; InputSystem.onBeforeUpdate += B; teclas = new Key[0];
    return "t02 teste " + ARG + " iniciado";
  }
  static void B() {
    var kb = Keyboard.current; if (kb == null) return;
    if (!Application.isPlaying) { InputSystem.onBeforeUpdate -= B; return; }
    if (InputState.currentUpdateType == InputUpdateType.Dynamic) InputState.Change(kb, teclas.Length > 0 ? new KeyboardState(teclas) : new KeyboardState(), InputUpdateType.Dynamic);
  }
  static T F<T>(object o, string n) => (T)o.GetType().GetField(n, BF).GetValue(o);
  static float Roll(Vector3 v, Vector3 fh) { var p = Vector3.ProjectOnPlane(v, fh); return Vector3.SignedAngle(Vector3.up, p, fh); }
  static float Ang(Transform a, Transform b, Transform c) => (a && b && c) ? Vector3.Angle(a.position - b.position, c.position - b.position) : -1;

  static bool AcharRua(Vector3 p, out Vector3 pos, out float yaw) {
    pos = p; yaw = 0;
    for (int h = 0; h < 24; h++) {
      var dir = Quaternion.Euler(0, h * 15f, 0) * Vector3.forward; var dirR = Vector3.Cross(Vector3.up, dir); bool ok = true;
      if (!PipaVerse.Bicicleta.ChaoY(p, out float y0)) return false;
      for (int d = 0; d <= 36 && ok; d += 1)
        for (int s = -4; s <= 4 && ok; s += 2) {
          var q = p + dir * d + dirR * s;
          if (!PipaVerse.Bicicleta.ChaoY(q, out float y) || Mathf.Abs(y - y0) > 0.35f) ok = false;
          else if (Physics.CheckSphere(new Vector3(q.x, y + 1.0f, q.z), 0.7f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) ok = false;
        }
      if (ok) { pos = new Vector3(p.x, y0, p.z); yaw = PipaVerse.Tri.YawDe(dir); return true; }
    }
    return false;
  }

  static void Tick() {
    if (!EditorApplication.isPlaying) { Fim("saiu do Play"); return; }
    double t = EditorApplication.timeSinceStartup - t0;
    var j = PipaVerse.Jogador.Atual ?? Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return;
    var ped = j.GetComponent<PipaVerse.Pedalar>(); if (ped == null) return;
    if (fase == 0) {
      if (ped.Ativo) { ped.Desmontar(); return; }
      // procura a rua livre: primeiro em volta do jogador, depois em círculos de 10 m
      bool achou = false;
      for (int r = 0; r <= 60 && !achou; r += 10)
        for (int a = 0; a < (r == 0 ? 1 : 8) && !achou; a++) {
          var c = j.transform.position + Quaternion.Euler(0, a * 45f, 0) * Vector3.forward * r;
          if (AcharRua(c, out ruaP, out ruaYaw)) achou = true;
        }
      if (!achou) { Fim("sem rua livre de 36 m perto do jogador " + j.transform.position); return; }
      bk = PipaVerse.Bicicleta.Todos.Where(x => x != null && !x.Montada && x.gameObject.activeInHierarchy).OrderBy(x => (x.transform.position - j.transform.position).sqrMagnitude).FirstOrDefault();
      if (bk == null) { Fim("sem BMX"); return; }
      bkPos0 = bk.transform.position; bkYaw0 = PipaVerse.Tri.YawDe(bk.transform.forward);
      j.Teleportar(ruaP - (PipaVerse.Tri.Rot(ruaYaw) * Vector3.right) * 0.6f); j.Virar(ruaYaw);
      bk.Estacionar(ruaP, ruaYaw);
      log.AppendLine($"rua livre em {ruaP} rumo {ruaYaw * Mathf.Rad2Deg:F0}°, BMX {bk.name}");
      fase = 1; tK = t; return;
    }
    if (fase == 1 && t > tK + 0.8) { bool ok = ped.AlternarMontar(true); log.AppendLine($"montar -> {ok}"); if (!ok) { Fim("não montou"); return; } fase = 2; tK = t; return; }
    if (fase == 2 && t > tK + 2.0) { fase = 3; tK = t; log.AppendLine("teclas: 0–2,5 s W | 2,5 Espaço | 2,62–3,8 D | 3,8–5,5 W | 5,5 Espaço | 5,62–6,8 A | 6,8–7,5 W"); }
    if (fase != 3) return;
    double k = t - tK;
    if (k < 2.5) teclas = new[] { Key.W };
    else if (k < 2.62) teclas = new[] { Key.W, Key.Space };
    else if (k < 3.8) teclas = new[] { Key.W, Key.D };
    else if (k < 5.5) teclas = new[] { Key.W };
    else if (k < 5.62) teclas = new[] { Key.W, Key.Space };
    else if (k < 6.8) teclas = new[] { Key.W, Key.A };
    else if (k < 7.5) teclas = new[] { Key.W };
    else { teclas = new Key[0]; if (k > 8.5) { Fim("ok"); } return; }
    if (Time.frameCount == ultQuadro || k < 2.2) return; ultQuadro = Time.frameCount;
    int i = k < 5.2 ? 0 : 1;
    var bike = ped.Bike; if (bike == null) return;
    var an = j.GetComponentsInChildren<Animator>().FirstOrDefault(x => x.isHuman && x.isActiveAndEnabled); if (an == null) return;
    Transform Bn(HumanBodyBones h) => an.GetBoneTransform(h);
    var fh = bike.transform.forward; fh.y = 0; fh.Normalize();
    float rollB = Roll(bike.transform.up, fh);
    var hips = Bn(HumanBodyBones.Hips); var neck = Bn(HumanBodyBones.Neck) ?? Bn(HumanBodyBones.Head);
    float rollC = Roll((neck.position - hips.position).normalized, fh);
    var pedais = bike.GetComponentsInChildren<Renderer>().Where(r => r.name.StartsWith("Pedal")).Select(r => r.bounds.center).ToArray();
    float Pe(Transform f) => pedais.Length == 0 || f == null ? -1 : pedais.Min(p => Vector3.Distance(p, f.position)) * 1000f;
    float pe = Mathf.Max(Pe(Bn(HumanBodyBones.LeftFoot)), Pe(Bn(HumanBodyBones.RightFoot)));
    var gE = bike.transform.Find("Grip"); var gD = bike.transform.Find("Grip.001");
    Vector3 C(Transform g) { var r = g ? g.GetComponent<Renderer>() : null; return r ? r.bounds.center : (g ? g.position : Vector3.zero); }
    float mao = Mathf.Max(gE ? Vector3.Distance(C(gE), Bn(HumanBodyBones.LeftHand).position) * 1000f : -1, gD ? Vector3.Distance(C(gD), Bn(HumanBodyBones.RightHand).position) * 1000f : -1);
    bool pul = ped.Pulando, noAr = F<bool>(ped, "noAr"); float inc = F<float>(ped, "inclina"), yaw = F<float>(ped, "yaw") * Mathf.Rad2Deg, v = F<float>(ped, "v"), gui = F<float>(ped, "guidao");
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
        if (fotos <= i && k - tDecolou[i] >= 0.22) { fotos++; ScreenCapture.CaptureScreenshot(D + $"fotos/PLAY_{ARG}_pulo_{(i == 0 ? "D" : "A")}.png"); log.AppendLine($"  [foto PLAY_{ARG}_pulo_{(i == 0 ? "D" : "A")}.png]"); }
      }
    }
    antPul = pul; difAnt = dif; peAnt = pe; maoAnt = mao;
    log.AppendLine($"{k:F3}s q{Time.frameCount} tecla={string.Join("+", teclas)} pul={(pul ? 1 : 0)} ar={(noAr ? 1 : 0)} v={v:F2} yaw={yaw:F1} guidão={gui:F2} inclina={inc:F1} | rollBike={rollB:F1} rollCorpo={rollC:F1} corpo−bike={dif:F1} | pé×pedal={pe:F0}mm mão×manopla={mao:F0}mm | joelho E/D {jE:F0}/{jD:F0} cotovelo E/D {cE:F0}/{cD:F0}");
  }
  static void Fim(string porque) {
    EditorApplication.update -= Tick; teclas = new Key[0]; InputSystem.onBeforeUpdate -= B; try { var kb = Keyboard.current; if (kb != null) InputState.Change(kb, new KeyboardState(), InputUpdateType.Dynamic); } catch { }
    var sb = new System.Text.StringBuilder();
    sb.AppendLine($"=== t02 {ARG}: {porque}");
    for (int i = 0; i < 2; i++)
      sb.AppendLine($"PULO {(i == 0 ? "D" : "A")}: no ar={noArVisto[i]} | inclinação máx {maxInc[i]:F1}° | roll bike máx {maxRollB[i]:F1}° | roll corpo máx {maxRollC[i]:F1}° | DESVIO corpo×bike máx {maxDif[i]:F1}° | pé×pedal varia até {maxPe[i]:F0} mm | mão×manopla varia até {maxMao[i]:F0} mm | yaw no pulo {yawIni[i]:F1}→{yawFim[i]:F1} ({Mathf.DeltaAngle(yawIni[i], yawFim[i]):F1}°) | ANTES (código antigo: corpo sem a inclinação) o desvio seria {maxInc[i]:F1}°");
    try { if (bk != null) { var j = PipaVerse.Jogador.Atual; var ped = j != null ? j.GetComponent<PipaVerse.Pedalar>() : null; if (ped != null && ped.Ativo) ped.Desmontar(); bk.Estacionar(bkPos0, bkYaw0); } } catch { }
    System.IO.File.WriteAllText(D + $"play_{ARG}.txt", sb.ToString() + "\n" + log.ToString());
    System.IO.File.WriteAllText(D + $"play_{ARG}_pronto.txt", sb.ToString());
  }
}
