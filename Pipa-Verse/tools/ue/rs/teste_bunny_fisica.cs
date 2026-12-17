// [13/10/2026] Teste em Play: bunny hop com a física do BMX Streets — monta na BMX mais perto, pedala, Espaço; mede altura do jogador,
// inclinação da bike, velocidade e fases (no chão / no ar / pouso). Log: tools/ue/fotos_bmx/bunny_fisica_log.txt
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script {
  static double t0; static int fase; static System.Text.StringBuilder log = new System.Text.StringBuilder(); static string pasta = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_bmx/";
  static float yBase, yMax, pitchMax; static double tPulo; static string ult = ""; static double espera;
  const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Instance;
  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    System.IO.Directory.CreateDirectory(pasta); t0 = EditorApplication.timeSinceStartup; fase = 0; log.Clear(); yMax = -999; pitchMax = 0; ult = "";
    Application.runInBackground = true; espera = 1;
    var demo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    try { if (demo != null && Time.timeScale == 0f) { demo.GetType().GetMethod("ContinuarExplorando", BF)?.Invoke(demo, null); espera = 16; } } catch { }
    EditorApplication.update -= Tick; EditorApplication.update += Tick; return "teste iniciado";
  }
  static void Tick() {
    if (!EditorApplication.isPlaying) { Fim(); return; }
    double t = EditorApplication.timeSinceStartup - t0;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return;
    var ped = j.GetComponent<PipaVerse.Pedalar>(); if (ped == null) return;
    if (fase == 0 && t > espera + 3) {
      var b = Object.FindObjectsByType<PipaVerse.Bicicleta>(FindObjectsSortMode.None).Where(x => !x.Montada).OrderBy(x => (x.transform.position - j.transform.position).sqrMagnitude).FirstOrDefault();
      if (b == null) { log.AppendLine("sem BMX"); Fim(); return; }
      // rua reta e livre da Vila (medida no teste da luta), bike virada para a esquerda (−x)
      b.Estacionar(new Vector3(-2.0f, 0.05f, 64.65f), PipaVerse.Tri.YawDe(Vector3.left));
      j.Teleportar(b.transform.position - b.transform.forward * 0.3f + Vector3.forward * 0.5f); j.facing = PipaVerse.Tri.YawDe(Vector3.left);
      log.AppendLine($"{t:0.0}s BMX {b.name} em {b.transform.position}"); fase = 1; tPulo = t;
    }
    if (fase == 1 && t > tPulo + 0.5) { bool ok = ped.AlternarMontar(true); log.AppendLine($"{t:0.0}s montar -> {ok}"); fase = ok ? 2 : 9; tPulo = t; }
    if (fase == 2 && t > tPulo + 2.5) { PipaVerse.Pedalar.FrenteTeste = 1f; log.AppendLine($"{t:0.0}s pedalando"); fase = 3; tPulo = t; yBase = j.transform.position.y; }
    if (fase == 3 && t > tPulo + 3.0) { PipaVerse.Pedalar.PularTeste = true; log.AppendLine($"{t:0.0}s ESPAÇO (v={F<float>(ped,"v"):0.00} m/s, y0={j.transform.position.y:0.000})"); fase = 4; tPulo = t; yBase = j.transform.position.y; }
    if (fase >= 4 && fase < 6) {
      var bike = F<PipaVerse.Bicicleta>(ped, "bike"); float pitch = bike != null ? Mathf.Asin(Mathf.Clamp(bike.transform.forward.y, -1f, 1f)) * Mathf.Rad2Deg : 0;
      float y = j.transform.position.y - yBase; yMax = Mathf.Max(yMax, y); pitchMax = Mathf.Max(pitchMax, Mathf.Abs(pitch));
      string est = $"pulando={ped.Pulando} noAr={F<bool>(ped,"noAr")} q={F<float>(ped,"qPulo"):0}";
      if (est != ult) { log.AppendLine($"{t - tPulo:0.00}s {est} y={y:0.000} pitch={pitch:0.0} vy={F<float>(ped,"vy"):0.00} v={F<float>(ped,"v"):0.00}"); ult = est; }
      if (t > tPulo + 2.0) { log.AppendLine($"RESUMO: altura máx {yMax:0.000} m (clipe 0,305) | inclinação máx {pitchMax:0.0}° (clipe 19,5)"); fase = 6; tPulo = t; }
    }
    if (fase == 6 && t > tPulo + 0.5) { PipaVerse.Pedalar.LadoTeste = 1f; fase = 7; tPulo = t; log.AppendLine($"curva à direita a {F<float>(ped,"v"):0.0} m/s, yaw0={F<float>(ped,"yaw")*Mathf.Rad2Deg:0.0}°"); }
    if (fase == 7 && t > tPulo + 1.5) { log.AppendLine($"inclina={F<float>(ped,"inclina"):0.0}° v={F<float>(ped,"v"):0.0} yaw={F<float>(ped,"yaw")*Mathf.Rad2Deg:0.0}°"); PipaVerse.Pedalar.LadoTeste = null; PipaVerse.Pedalar.FrenteTeste = null; fase = 8; tPulo = t; }
    if (fase == 8 && t > tPulo + 1.0) { Fim(); return; }
    if (fase == 9) Fim();
  }
  static T F<T>(object o, string n) { var f = o.GetType().GetField(n, BF); return f != null ? (T)f.GetValue(o) : default; }
  static void Fim() { EditorApplication.update -= Tick; PipaVerse.Pedalar.FrenteTeste = null; PipaVerse.Pedalar.LadoTeste = null; System.IO.File.WriteAllText(pasta + "bunny_fisica_log.txt", log.ToString()); }
}
