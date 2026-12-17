// 14/10/2026: sonda do pulo da BMX — registra quadro a quadro (frameCount, deltaTime, y do jogador, vy, qPulo, noAr, y da bike)
// para achar por que o jogador sobe ~0,6 m com vy inicial de 3,66 m/s (esperado 0,305). Log: tools/ue/fotos_bmx/sonda_pulo.txt
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script {
  static double t0; static int fase, ultFrame; static System.Text.StringBuilder log = new System.Text.StringBuilder(); static string arq = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_bmx/sonda_pulo.txt";
  static double tFase, tLog; static float yBase, yAnt; static double espera; static string ultEst = "";
  const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Instance;
  public static string Run() { if (!EditorApplication.isPlaying) return "fora do Play"; t0 = EditorApplication.timeSinceStartup; fase = 0; log.Clear(); espera = 1;
    var demo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); try { if (demo != null && Time.timeScale == 0f) { demo.GetType().GetMethod("ContinuarExplorando", BF)?.Invoke(demo, null); espera = 16; } } catch { }
    EditorApplication.update -= Tick; EditorApplication.update += Tick; return "sonda iniciada"; }
  static void Tick() {
    if (!EditorApplication.isPlaying) { Fim(); return; }
    double t = EditorApplication.timeSinceStartup - t0;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return; var ped = j.GetComponent<PipaVerse.Pedalar>(); if (ped == null) return;
    if (fase == 0 && t > espera + 3) { var b = Object.FindObjectsByType<PipaVerse.Bicicleta>(FindObjectsSortMode.None).Where(x => !x.Montada).OrderBy(x => (x.transform.position - j.transform.position).sqrMagnitude).First();
      b.Estacionar(new Vector3(6.0f, 0.05f, 64.65f), PipaVerse.Tri.YawDe(Vector3.left)); j.Teleportar(b.transform.position - b.transform.forward * 0.3f + Vector3.forward * 0.5f); j.facing = PipaVerse.Tri.YawDe(Vector3.left); fase = 1; tFase = t; }
    if (fase == 1 && t > tFase + 0.5) { ped.AlternarMontar(true); fase = 2; tFase = t; yBase = j.transform.position.y; yAnt = yBase; log.AppendLine($"MONTOU em {j.transform.position:F3} bike={F<PipaVerse.Bicicleta>(ped,"bike")?.name}"); }
    if (fase >= 2 && fase <= 3) { var bk = F<PipaVerse.Bicicleta>(ped, "bike"); float y = j.transform.position.y - yBase; string est = $"pulando={ped.Pulando} noAr={F<bool>(ped,"noAr")} meioFio={ped.PuloMeioFio} empina={ped.Empinando:0.0}";
      bool muda = est != ultEst, sobe = Mathf.Abs(y - (yAnt - yBase)) > 0.02f; ultEst = est;
      if (muda || sobe || t > tLog + 0.25) { tLog = t; log.AppendLine($"[{fase}] t={t - tFase:0.00} fr={Time.frameCount} dt={Time.deltaTime:0.000} {est} q={F<float>(ped,"qPulo"):0.0} v={F<float>(ped,"v"):0.00} vy={F<float>(ped,"vy"):0.00} y={y:0.000} dy={y - (yAnt - yBase):+0.000} pos={j.transform.position:F2} bikeY={(bk != null ? bk.transform.position.y - yBase : 0):0.000} ground={j.cc.isGrounded}"); }
      yAnt = j.transform.position.y; }
    if (fase == 2 && t > tFase + 2.5) { PipaVerse.Pedalar.FrenteTeste = 1f; fase = 3; tFase = t; }
    if (fase == 3 && t > tFase + 2.0) { PipaVerse.Pedalar.PularTeste = true; yBase = j.transform.position.y; yAnt = yBase; fase = 4; tFase = t; log.AppendLine($"ESPAÇO v={F<float>(ped,"v"):0.00} g={j.gravidade} y0={yBase:0.000} fixedDT={Time.fixedDeltaTime} maxDT={Time.maximumDeltaTime}"); }
    if (fase == 4) {
      var bike = F<PipaVerse.Bicicleta>(ped, "bike"); float y = j.transform.position.y - yBase;
      log.AppendLine($"t={t - tFase:0.000} frame={Time.frameCount}{(Time.frameCount == ultFrame ? " (MESMO QUADRO)" : "")} dt={Time.deltaTime:0.000} y={y:0.000} dy={y - (yAnt - yBase):+0.000} vy={F<float>(ped,"vy"):0.00} q={F<float>(ped,"qPulo"):0.0} noAr={F<bool>(ped,"noAr")} decolou={F<bool>(ped,"decolou")} bikeY={(bike != null ? bike.transform.position.y - yBase : 0):0.000} grounded={j.cc.isGrounded}");
      yAnt = j.transform.position.y; ultFrame = Time.frameCount;
      if (t > tFase + 1.4) { PipaVerse.Pedalar.FrenteTeste = null; Fim(); }
    }
  }
  static T F<T>(object o, string n) { var f = o.GetType().GetField(n, BF); return f != null ? (T)f.GetValue(o) : default; }
  static void Fim() { EditorApplication.update -= Tick; PipaVerse.Pedalar.FrenteTeste = null; System.IO.File.WriteAllText(arq, log.ToString()); }
}
