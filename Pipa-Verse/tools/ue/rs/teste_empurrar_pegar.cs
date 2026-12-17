// [16/10/2026] Teste em Play: Z empurrar a BMX (pegar o guidão → andar 3 s → virar 2 s → parar → soltar) e Z pegar/carregar/largar o skate.
// Mede a mão no espaço da bike (tem que ficar parada no guidão andando), a bike no chão, as rodas girando e o estado no fim.
// Log + prints: tools/ue/fotos_bmx/empurrar_*.
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script {
  static double tFase, espera, t0; static int fase, nPrint; static System.Text.StringBuilder log = new System.Text.StringBuilder();
  static string pasta = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_bmx/";
  static PipaVerse.Bicicleta bike; static PipaVerse.Skateboard board; static Transform maoD, maoE, roda; static Vector3 maoRefD, maoRefE, p0; static float derivaMao, minChao, maxChao; static Quaternion rodaRot0;
  const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Instance;
  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    System.IO.Directory.CreateDirectory(pasta); fase = 0; t0 = 0; log.Clear(); nPrint = 0; maoD = maoE = null; Application.runInBackground = true; espera = 1;
    var demo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    try { if (demo != null) { demo.GetType().GetMethod("ContinuarExplorando", BF)?.Invoke(demo, null); espera = 16; } } catch (System.Exception e) { log.AppendLine("menu: " + e.Message); }
    EditorApplication.update -= Tick; EditorApplication.update += Tick; return "teste iniciado";
  }
  static void Print(string n) { ScreenCapture.CaptureScreenshot(pasta + $"empurrar_{nPrint++:00}_{n}.png"); }
  static void Tick() {
    if (!EditorApplication.isPlaying) { Fim(); return; }
    double t = Time.time; var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return;
    var be = j.GetComponent<PipaVerse.BikeEmpurrar>(); var sc = j.GetComponent<PipaVerse.SkateCarregar>();
    if (t0 == 0) t0 = t;
    if (be == null || sc == null) { if (t > t0 + espera + 3) { log.AppendLine($"componentes: BikeEmpurrar={be != null} SkateCarregar={sc != null}"); Fim(); } return; }
    if (maoD == null) foreach (var tr in j.GetComponentsInChildren<Transform>(true)) { if (tr.name == "RightHand") maoD = tr; if (tr.name == "LeftHand") maoE = tr; }
    if (fase == 0 && t > t0 + espera + 3) {
      bike = Object.FindObjectsByType<PipaVerse.Bicicleta>(FindObjectsSortMode.None).Where(x => !x.Montada).OrderBy(x => (x.transform.position - j.transform.position).sqrMagnitude).FirstOrDefault();
      if (bike == null) { log.AppendLine("sem bike"); Fim(); return; }
      var y = j.facing; var rot = PipaVerse.Tri.Rot(y);
      bike.Estacionar(j.transform.position + rot * new Vector3(0.6f, 0f, 0.4f), y);
      roda = bike.GetComponentsInChildren<Transform>().FirstOrDefault(x => x.name.Contains("Wheel")); rodaRot0 = roda != null ? roda.localRotation : Quaternion.identity;
      log.AppendLine($"bike {bike.name} a {Vector3.Distance(bike.transform.position, j.transform.position):0.00} m; dist pelo componente {be.DistanciaEmpurrar():0.00}");
      fase = 1; tFase = t;
    }
    if (fase == 1 && t > tFase + 0.5) { bool ok = be.AlternarEmpurrar(); log.AppendLine($"{t:0.0}s Z pegar o guidão -> {ok}"); if (!ok) { Fim(); return; } Print("pegando_0"); fase = 2; tFase = t; }
    if (fase == 2) {
      if (nPrint == 1 && t > tFase + 0.25) Print("pegando_meio");
      if (be.Empurrando) {
        maoRefD = bike.transform.InverseTransformPoint(maoD.position); maoRefE = bike.transform.InverseTransformPoint(maoE.position); derivaMao = 0; minChao = 9; maxChao = -9; p0 = j.transform.position;
        log.AppendLine($"{t:0.0}s empurrando ({t - tFase:0.00} s de pegar); mão D no espaço da bike {maoRefD} E {maoRefE}"); Print("empurrando_parado"); fase = 3; tFase = t;
      }
      else if (t > tFase + 3) { log.AppendLine("não chegou a empurrar"); Fim(); return; }
    }
    if (fase >= 3 && fase <= 5) {
      if (!be.Empurrando) { log.AppendLine($"{t:0.0}s SOLTOU sozinho na fase {fase}"); Fim(); return; }
      derivaMao = Mathf.Max(derivaMao, (bike.transform.InverseTransformPoint(maoD.position) - maoRefD).magnitude, (bike.transform.InverseTransformPoint(maoE.position) - maoRefE).magnitude);
      if (PipaVerse.Bicicleta.ChaoY(bike.transform.position, out float cy)) { minChao = Mathf.Min(minChao, bike.transform.position.y - cy); maxChao = Mathf.Max(maxChao, bike.transform.position.y - cy); }
    }
    if (fase == 3) {
      PipaVerse.Jogo.DirTeste = PipaVerse.Tri.Rot(j.facing) * Vector3.forward; if (nPrint == 3 && t > tFase + 1.5) Print("andando");
      if (t > tFase + 3) { PipaVerse.Jogo.DirTeste = Quaternion.Euler(0, 70, 0) * PipaVerse.Jogo.DirTeste.Value; fase = 4; tFase = t; log.AppendLine($"  andou {Vector3.Distance(p0, j.transform.position):0.00} m em 3 s; roda girou {(roda != null ? Quaternion.Angle(rodaRot0, roda.localRotation) : -1):0} graus (mod 360)"); }
    }
    if (fase == 4) { if (nPrint == 4 && t > tFase + 1) Print("virando"); if (t > tFase + 2) { PipaVerse.Jogo.DirTeste = Vector3.zero; fase = 5; tFase = t; } }
    if (fase == 5 && t > tFase + 1.2) {
      log.AppendLine($"RESUMO empurrar: deriva máx da mão no guidão {derivaMao * 100:0.0} cm | bike acima do chão {minChao * 100:0.0}…{maxChao * 100:0.0} cm | bike montada={bike.Montada}");
      Print("parado"); bool ok = be.AlternarEmpurrar(); log.AppendLine($"{t:0.0}s Z soltar -> {ok}"); fase = 6; tFase = t;
    }
    if (fase == 6 && !be.Ocupado) { log.AppendLine($"{t:0.0}s soltou ({t - tFase:0.00} s); bike montada={bike.Montada} a {Vector3.Distance(bike.transform.position, j.transform.position):0.00} m; jogador congelado={j.congelado}"); Print("solto"); PipaVerse.Jogo.DirTeste = null; fase = 10; tFase = t; }
    if (fase == 6 && t > tFase + 3) { log.AppendLine("não terminou de soltar"); Fim(); return; }
    // skate
    if (fase == 10 && t > tFase + 1) {
      board = Object.FindObjectsByType<PipaVerse.Skateboard>(FindObjectsSortMode.None).Where(x => !x.Montado).OrderBy(x => (x.transform.position - j.transform.position).sqrMagnitude).FirstOrDefault();
      if (board == null) { log.AppendLine("sem skate"); Fim(); return; }
      var rot = PipaVerse.Tri.Rot(j.facing); board.Estacionar(j.transform.position + rot * new Vector3(-0.6f, 0f, 0.6f), j.facing);
      fase = 11; tFase = t;
    }
    if (fase == 11 && t > tFase + 0.5) { bool ok = sc.AlternarPegar(); log.AppendLine($"{t:0.0}s Z pegar o skate -> {ok}"); if (!ok) { Fim(); return; } fase = 12; tFase = t; }
    if (fase == 12) {
      if (nPrint == 7 && t > tFase + 0.4) Print("skate_pegando");
      if (sc.Carregando) { log.AppendLine($"{t:0.0}s carregando ({t - tFase:0.00} s)"); p0 = j.transform.position; derivaMao = 0; maoRefD = Vector3.zero; fase = 13; tFase = t; }
      else if (t > tFase + 4) { log.AppendLine("não chegou a carregar"); Fim(); return; }
    }
    if (fase == 13) {
      PipaVerse.Jogo.DirTeste = PipaVerse.Tri.Rot(j.facing) * Vector3.forward;
      if (t > tFase + 0.2 && maoRefD == Vector3.zero) maoRefD = maoD.InverseTransformPoint(board.transform.position);
      if (t > tFase + 0.2) derivaMao = Mathf.Max(derivaMao, (maoD.InverseTransformPoint(board.transform.position) - maoRefD).magnitude);
      if (nPrint == 8 && t > tFase + 1.5) Print("skate_carregando");
      if (t > tFase + 3) { PipaVerse.Jogo.DirTeste = Vector3.zero; log.AppendLine($"  andou {Vector3.Distance(p0, j.transform.position):0.00} m carregando; shape preso à mão (deriva {derivaMao * 100:0.0} cm)"); fase = 14; tFase = t; }
    }
    if (fase == 14 && t > tFase + 1) { bool ok = sc.AlternarPegar(); log.AppendLine($"{t:0.0}s Z largar -> {ok}"); fase = 15; tFase = t; }
    if (fase == 15) {
      if (nPrint == 9 && t > tFase + 0.4) Print("skate_largando");
      if (!sc.Ocupado) { log.AppendLine($"{t:0.0}s largou ({t - tFase:0.00} s); skate montado={board.Montado} a {Vector3.Distance(board.transform.position, j.transform.position):0.00} m; congelado={j.congelado}"); Print("skate_largado"); Fim(); return; }
      if (t > tFase + 4) { log.AppendLine("não terminou de largar"); Fim(); return; }
    }
  }
  static void Fim() { EditorApplication.update -= Tick; PipaVerse.Jogo.DirTeste = null; System.IO.File.WriteAllText(pasta + "empurrar_log.txt", log.ToString()); }
}
