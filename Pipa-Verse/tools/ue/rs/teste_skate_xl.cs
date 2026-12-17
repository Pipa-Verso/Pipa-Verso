// [15/10/2026] Teste em Play do skate com os clipes do Skater XL: W sozinho NÃO rema; Shift rema (entra → ciclo → sai);
// mede em todo quadro a altura da ponta do pé e do tornozelo acima do TOPO do shape (pé sobre o shape) — negativo = pé dentro;
// ollie (altura do shape, shape seguindo os pés), curva (clipe misturado), freio (clipe Frear). Prints da câmera em cada fase.
// Log + prints: tools/ue/fotos_bmx/skate_xl_*.
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection; using System.Collections.Generic;
public static class Script {
  static double t0, tFase, tLog; static int fase; static System.Text.StringBuilder log = new System.Text.StringBuilder();
  static string pasta = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_bmx/";
  static string piorPe = ""; static float minPeChao, yBase, yMaxShape, minPontaShape, minTornShape, vAntes, minPeArShape; static string ultAnim = ""; static double espera; static int nPrint; static int nq; static double tFps; static float fps;
  static Dictionary<string, Transform> ossos; static HashSet<string> estados = new HashSet<string>();
  const float TOPO_PLANO = 0.070f;
  const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Instance;
  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    System.IO.Directory.CreateDirectory(pasta); t0 = 0; fase = 0; log.Clear(); ultAnim = ""; ossos = null; estados.Clear(); nPrint = 0;
    Application.runInBackground = true; espera = 1;
    var demo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    try { if (demo != null) { demo.GetType().GetMethod("ContinuarExplorando", BF)?.Invoke(demo, null); espera = 16; } } catch (System.Exception e) { log.AppendLine("menu: " + e.Message); }
    EditorApplication.update -= Tick; EditorApplication.update += Tick; return "teste iniciado";
  }
  static void Print(string nome) { ScreenCapture.CaptureScreenshot(pasta + $"skate_xl_{nPrint++:00}_{nome}.png"); }
  static void Tick() {
    if (!EditorApplication.isPlaying) { Fim(); return; }
    double t = Time.time; if (fase == 0 && t0 > 1e5) t0 = 0; nq++; if (t - tFps > 1) { fps = nq / (float)(t - tFps); tFps = t; nq = 0; }
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return;
    var sk = j.GetComponent<PipaVerse.Skate>(); if (sk == null) { if (t > espera + 3) { log.AppendLine("sem componente Skate"); Fim(); } return; }
    if (ossos == null) { ossos = new Dictionary<string, Transform>(); foreach (var tr in j.GetComponentsInChildren<Transform>(true)) if (!ossos.ContainsKey(tr.name)) ossos[tr.name] = tr; }
    if (fase == 0 && t0 == 0) t0 = t;
    if (fase == 0 && t > t0 + espera + 3) {
      var b = Object.FindObjectsByType<PipaVerse.Skateboard>(FindObjectsSortMode.None).Where(x => !x.Montado).OrderBy(x => (x.transform.position - j.transform.position).sqrMagnitude).FirstOrDefault();
      if (b == null) { log.AppendLine("sem skate"); Fim(); return; }
      b.Estacionar(new Vector3(-2.0f, 0.05f, 64.65f), PipaVerse.Tri.YawDe(Vector3.left));
      j.Teleportar(b.transform.position + Vector3.forward * 0.6f); j.facing = PipaVerse.Tri.YawDe(Vector3.left);
      log.AppendLine($"ossos: LeftFoot={ossos.ContainsKey("LeftFoot")} RightToeBase={ossos.ContainsKey("RightToeBase")}");
      fase = 1; tFase = t;
    }
    if (fase == 1 && t > tFase + 0.5) { bool ok = sk.AlternarMontar(true); log.AppendLine($"{t:0.0}s subir -> {ok}"); fase = ok ? 2 : 99; tFase = t; tLog = t; yBase = j.transform.position.y; Zerar(); }
    if (fase >= 2 && fase < 10 && !sk.Ativo) { log.AppendLine($"{t:0.0}s SAIU DO SKATE na fase {fase} (anim {ultAnim})"); Fim(); return; }
    if (fase >= 2 && fase < 10) Medir(sk, t);
    // 2) só W por 2 s: não pode remar
    if (fase == 2) {
      PipaVerse.Skate.FrenteTeste = 1f; PipaVerse.Skate.CorrerTeste = false;
      if (t > tFase + 0.6 && nPrint == 0) Print("parado_W");
      if (t > tFase + 2.0) { log.AppendLine($"RESUMO só W 2 s: v={sk.Velocidade:0.00} m/s (tem que ser 0) estados={string.Join(",", estados)}"); PipaVerse.Skate.FrenteTeste = 0f; fase = 3; tFase = t; estados.Clear(); }
    }
    // 3) Shift por 5 s: rema
    if (fase == 3) {
      PipaVerse.Skate.CorrerTeste = true;
      if (Anim(sk) == "Remar" && nPrint == 1) { float q = Mathf.Repeat(F<float>(sk, "tAnim") * 30f, 41f); if (q > 8f && q < 10f) Print("remando_pe_no_chao"); }
      if (t > tLog + 0.5) { tLog = t; log.AppendLine($"  shift {t - tFase:0.0}s v={sk.Velocidade:0.00} anim={Anim(sk)} empurrando={sk.Remando} fps={fps:0}"); }
      if (t > tFase + 5.0) { PipaVerse.Skate.CorrerTeste = false; log.AppendLine($"RESUMO Shift 5 s: v={sk.Velocidade:0.00} estados={string.Join(",", estados)}"); fase = 4; tFase = t; estados.Clear(); }
    }
    if (fase == 4 && t > tFase + 1.5) { log.AppendLine($"  soltou Shift: anim={Anim(sk)} v={sk.Velocidade:0.00} estados={string.Join(",", estados)}"); if (nPrint == 2) Print("andando"); fase = 5; tFase = t; }
    // 5) ollie
    if (fase == 5 && t > tFase + 0.3) { PipaVerse.Skate.PularTeste = true; vAntes = sk.Velocidade; yBase = j.transform.position.y; yMaxShape = -9; minPeArShape = 9; fase = 6; tFase = t; estados.Clear(); log.AppendLine($"{t:0.0}s ESPAÇO v={vAntes:0.00}"); }
    if (fase == 6) {
      var b = F<PipaVerse.Skateboard>(sk, "board"); yMaxShape = Mathf.Max(yMaxShape, b.transform.position.y - (yBase - b.AlturaShape + b.AlturaOrigem));
      if (sk.NoAr) { float d = PeAcimaShape(sk, true); minPeArShape = Mathf.Min(minPeArShape, d); if (nPrint == 3 && F<float>(sk, "tAr") > 0.15f) Print("ollie_ar"); }
      if (t > tFase + 1.5) { log.AppendLine($"RESUMO ollie: estados={string.Join(",", estados)} shape subiu {yMaxShape:0.000} m | no ar, menor osso da ponta→topo do shape {minPeArShape * 100:0.0} cm (SOLA ≈ {(minPeArShape - 0.0135f) * 100:0.0} cm) | pousou={!sk.NoAr}"); fase = 7; tFase = t; estados.Clear(); }
    }
    // 7) curva à direita
    if (fase == 7) {
      PipaVerse.Skate.LadoTeste = 1f; if (t > tFase + 0.8 && nPrint == 4) Print("curva");
      if (t > tFase + 1.5) { log.AppendLine($"RESUMO curva: inclinação {sk.Inclinacao:0.0}° estados={string.Join(",", estados)} clipe2={j.PoseClipe2 ?? "-"} mistura={j.PoseMistura:0.00} clipe={j.PoseClipe}"); PipaVerse.Skate.LadoTeste = 0f; fase = 8; tFase = t; estados.Clear(); }
    }
    // 8) freio
    if (fase == 8) {
      PipaVerse.Skate.FrenteTeste = -1f; if (t > tFase + 0.6 && nPrint == 5) Print("freio");
      if (sk.Velocidade < 0.02f || t > tFase + 4) { log.AppendLine($"RESUMO freio: v={sk.Velocidade:0.00} em {t - tFase:0.00}s estados={string.Join(",", estados)}"); PipaVerse.Skate.FrenteTeste = null; fase = 9; tFase = t; }
    }
    if (fase == 9 && t > tFase + 0.5) {
      log.AppendLine($"RESUMO PÉ × SHAPE no chão (todo quadro, pé sobre o shape): menor ponta do pé acima do topo {minPontaShape * 100:0.0} cm (SOLA ≈ {(minPontaShape - 0.0135f) * 100:0.0} cm) | menor tornozelo acima do topo {minTornShape * 100:0.0} cm (negativo = dentro) PIOR: {piorPe} | pé no chão perto do shape: menor ponta acima do chão {minPeChao * 100:0.0} cm");
      sk.AlternarMontar(false); fase = 10; tFase = t;
    }
    if (fase == 10 && t > tFase + 1.0) { log.AppendLine($"desceu: ativo={sk.Ativo}"); Fim(); return; }
    if (fase == 99) Fim();
  }
  static void Zerar() { minPontaShape = 9; minTornShape = 9; minPeChao = 9; }
  static void Medir(PipaVerse.Skate sk, double t) {
    string a = Anim(sk); estados.Add(a);
    if (a != ultAnim) { log.AppendLine($"    {t:0.00}s anim {ultAnim} → {a} v={sk.Velocidade:0.00}"); ultAnim = a; }
    if (!sk.NoAr) {
      var b = F<PipaVerse.Skateboard>(sk, "board"); var topo = b.transform.position + b.transform.up * (TOPO_PLANO - b.AlturaOrigem);
      foreach (var l in new[] { "Left", "Right" }) {
        if (!ossos.TryGetValue(l + "Foot", out var pe) || !ossos.TryGetValue(l + "ToeBase", out var ponta)) continue;
        var dd = pe.position - b.transform.position;                                                          // metros no mundo (o shape tem escala 2,2)
        if (Mathf.Abs(Vector3.Dot(dd, b.transform.forward.normalized)) > 0.36f || Mathf.Abs(Vector3.Dot(dd, b.transform.right.normalized)) > 0.095f) continue;   // pé fora da área plana do shape (meia largura 10,5 cm)
        if (Vector3.Dot(pe.position - topo, b.transform.up) < 0.03f) { minPeChao = Mathf.Min(minPeChao, ponta.position.y - (b.transform.position.y - b.AlturaOrigem)); continue; }
        var dp = ponta.position - b.transform.position;
        if (Mathf.Abs(Vector3.Dot(dp, b.transform.forward.normalized)) > 0.36f || Mathf.Abs(Vector3.Dot(dp, b.transform.right.normalized)) > 0.095f) continue;
        float hp = Vector3.Dot(ponta.position - topo, b.transform.up);
        if (hp < minPontaShape) { minPontaShape = hp; piorPe = $"{l} anim={Anim(sk)} q={F<float>(sk, "tAnim") * 30f:0.0} trans={F<float>(sk, "tTrans"):0.00} clipe={sk.GetComponent<PipaVerse.Jogador>().PoseClipe} clipe2={sk.GetComponent<PipaVerse.Jogador>().PoseClipe2} mistura={sk.GetComponent<PipaVerse.Jogador>().PoseMistura:0.00} incl={sk.Inclinacao:0.0} tornozelo={Vector3.Dot(pe.position - topo, b.transform.up) * 100:0.0}cm"; }
        minTornShape = Mathf.Min(minTornShape, Vector3.Dot(pe.position - topo, b.transform.up));
      }
    }
  }
  static float PeAcimaShape(PipaVerse.Skate sk, bool ar) {
    var b = F<PipaVerse.Skateboard>(sk, "board"); var topo = b.transform.position + b.transform.up * (TOPO_PLANO - b.AlturaOrigem); float m = 9;
    foreach (var l in new[] { "Left", "Right" }) if (ossos.TryGetValue(l + "ToeBase", out var ponta)) m = Mathf.Min(m, Vector3.Dot(ponta.position - topo, b.transform.up));
    return m;
  }
  static string Anim(PipaVerse.Skate sk) { var f = sk.GetType().GetField("anim", BF); return f != null ? f.GetValue(sk).ToString() : "?"; }
  static T F<T>(object o, string n) { var f = o.GetType().GetField(n, BF); return f != null ? (T)f.GetValue(o) : default; }
  static void Fim() { EditorApplication.update -= Tick; PipaVerse.Skate.FrenteTeste = null; PipaVerse.Skate.LadoTeste = null; PipaVerse.Skate.CorrerTeste = null; System.IO.File.WriteAllText(pasta + "skate_xl_log.txt", log.ToString()); }
}
