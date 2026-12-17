// [14/10/2026] Teste em Play: skate com a física do Skater XL — estaciona o skate mais perto na rua reta da Vila, sobe, rema (W) por
// 4 s, ollie (Espaço), curva à direita, freia (S) e desce (E). Mede velocidade, altura, inclinação, guinada e se o shape ficou
// embaixo dos pés. Log: tools/ue/fotos_bmx/skate_fisica_log.txt
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script {
  static double t0; static int fase; static System.Text.StringBuilder log = new System.Text.StringBuilder(); static string pasta = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_bmx/";
  static float yBase, yMax, yaw0, incMax; static double tFase, tLog; static string ult = ""; static double espera;
  const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Instance;
  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    System.IO.Directory.CreateDirectory(pasta); t0 = EditorApplication.timeSinceStartup; fase = 0; log.Clear(); yMax = -999; incMax = 0; ult = "";
    Application.runInBackground = true; espera = 1;
    var demo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    try { if (demo != null && Time.timeScale == 0f) { demo.GetType().GetMethod("ContinuarExplorando", BF)?.Invoke(demo, null); espera = 16; } } catch { }
    EditorApplication.update -= Tick; EditorApplication.update += Tick; return "teste iniciado";
  }
  static void Tick() {
    if (!EditorApplication.isPlaying) { Fim(); return; }
    double t = EditorApplication.timeSinceStartup - t0;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return;
    var sk = j.GetComponent<PipaVerse.Skate>(); if (sk == null) { if (t > espera + 3) { log.AppendLine("sem componente Skate"); Fim(); } return; }
    if (fase == 0 && t > espera + 3) {
      var todos = Object.FindObjectsByType<PipaVerse.Skateboard>(FindObjectsSortMode.None);
      log.AppendLine($"{t:0.0}s skates na cena: {todos.Length} -> " + string.Join(" | ", todos.Select(x => $"{x.name} {x.transform.position:F2}")));
      var b = todos.Where(x => !x.Montado).OrderBy(x => (x.transform.position - j.transform.position).sqrMagnitude).FirstOrDefault();
      if (b == null) { log.AppendLine("sem skate"); Fim(); return; }
      b.Estacionar(new Vector3(-2.0f, 0.05f, 64.65f), PipaVerse.Tri.YawDe(Vector3.left));
      log.AppendLine($"{t:0.0}s skate {b.name} em {b.transform.position:F3} rodas={b.PosRodas.Length} raio={b.RaioRoda:0.000} origem={b.AlturaOrigem:0.000} shape={b.AlturaShape:0.000} eixos={b.EntreEixos:0.000}");
      j.Teleportar(b.transform.position + Vector3.forward * 0.6f); j.facing = PipaVerse.Tri.YawDe(Vector3.left);
      fase = 1; tFase = t;
    }
    if (fase == 1 && t > tFase + 0.5) { bool ok = sk.AlternarMontar(true); log.AppendLine($"{t:0.0}s subir -> {ok} pés y={j.transform.position.y:0.000}"); fase = ok ? 2 : 9; tFase = t; tLog = t; yBase = j.transform.position.y; }
    if (fase == 2) {
      if (t > tFase + 0.5 && PipaVerse.Skate.FrenteTeste == null) { PipaVerse.Skate.FrenteTeste = 1f; log.AppendLine($"{t:0.0}s remando (W)"); }
      if (t > tLog + 0.5) { tLog = t; log.AppendLine($"  {t - tFase:0.0}s v={sk.Velocidade:0.00} remando={sk.Remando} rodasChao={F<int>(sk,"rodasNoChao")} shape-pés={DistShape(sk, j):0.000} y={j.transform.position.y - yBase:0.000}"); }
      if (t > tFase + 4.5) { PipaVerse.Skate.FrenteTeste = 0f; fase = 3; tFase = t; log.AppendLine($"{t:0.0}s solta o W, v={sk.Velocidade:0.00}"); }
    }
    if (fase == 3 && t > tFase + 0.5) { PipaVerse.Skate.PularTeste = true; log.AppendLine($"{t:0.0}s ESPAÇO (ollie) v={sk.Velocidade:0.00} y0={j.transform.position.y:0.000}"); fase = 4; tFase = t; yBase = j.transform.position.y; yMax = -999; }
    if (fase == 4) {
      float y = j.transform.position.y - yBase; yMax = Mathf.Max(yMax, y);
      string est = $"noAr={sk.NoAr}";
      if (est != ult) { log.AppendLine($"  {t - tFase:0.00}s {est} y={y:0.000} vy={F<float>(sk,"vy"):0.00} v={sk.Velocidade:0.00} shape-pés={DistShape(sk, j):0.000}"); ult = est; }
      if (t > tFase + 1.5) { log.AppendLine($"RESUMO ollie: altura máx {yMax:0.000} m (alvo 0,35) | no chão de novo: {!sk.NoAr}"); fase = 5; tFase = t; yaw0 = F<float>(sk, "yaw"); incMax = 0; }
    }
    if (fase == 5) {
      PipaVerse.Skate.LadoTeste = 1f; incMax = Mathf.Max(incMax, Mathf.Abs(sk.Inclinacao));
      if (t > tFase + 1.5) { float dy = Mathf.DeltaAngle(yaw0 * Mathf.Rad2Deg, F<float>(sk, "yaw") * Mathf.Rad2Deg); log.AppendLine($"RESUMO curva à direita 1,5 s a v={sk.Velocidade:0.0}: inclinação máx {incMax:0.0}° (alvo 18) | guinada {dy:0.0}° ({dy / 1.5f:0.0}°/s)"); PipaVerse.Skate.LadoTeste = 0f; fase = 6; tFase = t; tLog = t; }
    }
    if (fase == 6) {
      PipaVerse.Skate.FrenteTeste = -1f;
      if (t > tLog + 0.25) { tLog = t; log.AppendLine($"  freio {t - tFase:0.00}s v={sk.Velocidade:0.00}"); }
      if (sk.Velocidade < 0.02f || t > tFase + 3) { log.AppendLine($"RESUMO freio: parou em {t - tFase:0.00}s (6 m/s²)"); PipaVerse.Skate.FrenteTeste = null; fase = 7; tFase = t; }
    }
    if (fase == 7 && t > tFase + 0.5) { var p0 = j.transform.position; bool ok = sk.AlternarMontar(false); log.AppendLine($"{t:0.0}s descer (E) -> {ok}"); fase = 8; tFase = t; yBase = p0.y; }
    if (fase == 8 && t > tFase + 1.0) { log.AppendLine($"{t:0.0}s ativo={sk.Ativo} jogador y={j.transform.position.y:0.000} congelado={j.congelado} poseFixa={j.poseFixa ?? "null"}"); Fim(); return; }
    if (fase == 9) Fim();
  }
  static float DistShape(PipaVerse.Skate sk, PipaVerse.Jogador j) { var b = F<PipaVerse.Skateboard>(sk, "board"); if (b == null) return -1f; var pes = j.transform.position; var topo = b.transform.position + b.transform.up * (b.AlturaShape - b.AlturaOrigem); return Vector3.Distance(pes, topo); }
  static T F<T>(object o, string n) { var f = o.GetType().GetField(n, BF); return f != null ? (T)f.GetValue(o) : default; }
  static void Fim() { EditorApplication.update -= Tick; PipaVerse.Skate.FrenteTeste = null; PipaVerse.Skate.LadoTeste = null; System.IO.File.WriteAllText(pasta + "skate_fisica_log.txt", log.ToString()); }
}
