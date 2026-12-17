// [14/10/2026] Teste em Play das manobras da BMX (BMX Streets): bunny hop conferindo a DIREÇÃO da bike no ar (bug do yaw 2×), a
// visibilidade (renderers) e a distância bike–jogador; pulo lateral (A/D + Espaço); empinar (C); meio-fio de 15 cm (caixa
// temporária na rua, só em Play) com o pulo automático. Log: tools/ue/fotos_bmx/bmx_manobras_log.txt
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script {
  static double t0; static int fase; static System.Text.StringBuilder log = new System.Text.StringBuilder(); static string pasta = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_bmx/";
  static float yBase, yMax, dotMin, distMax, pitchMax, zBase, dyMax; static double tFase, tLog; static string ult = ""; static double espera; static GameObject caixa; static Vector3 pLado0;
  const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Instance;
  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    System.IO.Directory.CreateDirectory(pasta); t0 = EditorApplication.timeSinceStartup; fase = 0; log.Clear(); ult = "";
    Application.runInBackground = true; espera = 1;
    var demo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    try { if (demo != null && Time.timeScale == 0f) { demo.GetType().GetMethod("ContinuarExplorando", BF)?.Invoke(demo, null); espera = 16; } } catch { }
    EditorApplication.update -= Tick; EditorApplication.update += Tick; return "teste iniciado";
  }
  static void Medir(PipaVerse.Pedalar ped, PipaVerse.Jogador j) {
    var bike = F<PipaVerse.Bicicleta>(ped, "bike"); if (bike == null) return;
    float yaw = F<float>(ped, "yaw"); var f = PipaVerse.Tri.Frente(yaw); var bf = bike.transform.forward; bf.y = 0f; bf.Normalize();
    dotMin = Mathf.Min(dotMin, Vector3.Dot(f, bf));
    distMax = Mathf.Max(distMax, Vector3.Distance(bike.transform.position, j.transform.position));
    pitchMax = Mathf.Max(pitchMax, Mathf.Asin(Mathf.Clamp(bike.transform.forward.y, -1f, 1f)) * Mathf.Rad2Deg);
    int vis = bike.GetComponentsInChildren<Renderer>().Count(r => r.enabled && r.isVisible);
    if (vis == 0 && ult != "INVISIVEL") { log.AppendLine($"  !! bike sem renderer visível em {bike.transform.position:F2}"); ult = "INVISIVEL"; }
  }
  static void Zerar() { dotMin = 2f; distMax = 0f; pitchMax = -99f; yMax = -99f; dyMax = 0f; }
  static void Tick() {
    if (!EditorApplication.isPlaying) { Fim(); return; }
    double t = EditorApplication.timeSinceStartup - t0;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return;
    var ped = j.GetComponent<PipaVerse.Pedalar>(); if (ped == null) return;
    if (fase == 0 && t > espera + 3) {
      var b = Object.FindObjectsByType<PipaVerse.Bicicleta>(FindObjectsSortMode.None).Where(x => !x.Montada).OrderBy(x => (x.transform.position - j.transform.position).sqrMagnitude).FirstOrDefault();
      if (b == null) { log.AppendLine("sem BMX"); Fim(); return; }
      b.Estacionar(new Vector3(6.0f, 0.05f, 64.65f), PipaVerse.Tri.YawDe(Vector3.left));   // rua reta da Vila, virada para −x
      j.Teleportar(b.transform.position - b.transform.forward * 0.3f + Vector3.forward * 0.5f); j.facing = PipaVerse.Tri.YawDe(Vector3.left);
      log.AppendLine($"{t:0.0}s BMX {b.name} em {b.transform.position:F2}"); fase = 1; tFase = t;
    }
    if (fase == 1 && t > tFase + 0.5) { bool ok = ped.AlternarMontar(true); log.AppendLine($"{t:0.0}s montar -> {ok}"); fase = ok ? 2 : 99; tFase = t; }
    if (fase == 2 && t > tFase + 2.5) { PipaVerse.Pedalar.FrenteTeste = 1f; log.AppendLine($"{t:0.0}s pedalando"); fase = 3; tFase = t; }
    // ---- 1) bunny hop reto: direção, visibilidade, distância
    if (fase == 3 && t > tFase + 2.0) { PipaVerse.Pedalar.PularTeste = true; Zerar(); yBase = j.transform.position.y; log.AppendLine($"{t:0.0}s ESPAÇO reto (v={F<float>(ped,"v"):0.00})"); fase = 4; tFase = t; }
    if (fase == 4) { Medir(ped, j); yMax = Mathf.Max(yMax, j.transform.position.y - yBase);
      if (t > tFase + 1.6) { log.AppendLine($"RESUMO pulo reto: altura {yMax:0.000} (0,305) | direção bike·frente mín {dotMin:0.000} (1 = alinhada; bug dava −1) | dist bike–jogador máx {distMax:0.00} m | inclinação máx {pitchMax:0.0}° | pulando={ped.Pulando}"); fase = 5; tFase = t; } }
    // ---- 2) pulo lateral: D segurado no Espaço
    if (fase == 5 && t > tFase + 0.5) { PipaVerse.Pedalar.LadoTeste = 1f; fase = 6; tFase = t; }
    if (fase == 6 && t > tFase + 0.15) { PipaVerse.Pedalar.PularTeste = true; Zerar(); pLado0 = j.transform.position; yBase = pLado0.y; log.AppendLine($"{t:0.0}s ESPAÇO com D (pulo lateral) v={F<float>(ped,"v"):0.00}"); fase = 7; tFase = t; }
    if (fase == 7) { Medir(ped, j); yMax = Mathf.Max(yMax, j.transform.position.y - yBase); if (t > tFase + 0.3) PipaVerse.Pedalar.LadoTeste = 0f;
      if (t > tFase + 1.6) { var d = j.transform.position - pLado0; float yaw = F<float>(ped, "yaw"); float lado = Vector3.Dot(d, PipaVerse.Tri.Rot(yaw) * Vector3.right); log.AppendLine($"RESUMO pulo lateral: deslocou {lado:0.00} m para a direita (esperado ~0,5) | altura {yMax:0.000} | direção mín {dotMin:0.000} | dist máx {distMax:0.00}"); PipaVerse.Pedalar.LadoTeste = null; fase = 8; tFase = t; } }
    // ---- 3) empinar: C segurado 1,2 s
    if (fase == 8 && t > tFase + 0.5) { PipaVerse.Pedalar.EmpinarTeste = true; Zerar(); log.AppendLine($"{t:0.0}s C segurado (empinar) v={F<float>(ped,"v"):0.00}"); fase = 9; tFase = t; }
    if (fase == 9) { Medir(ped, j); if (t > tFase + 1.2) { log.AppendLine($"RESUMO empinar: inclinação máx {pitchMax:0.0}° (clipe q15 ≈ 19°) | Empinando={ped.Empinando:0.00} | direção mín {dotMin:0.000} | dist máx {distMax:0.00}"); PipaVerse.Pedalar.EmpinarTeste = false; fase = 10; tFase = t; } }
    if (fase == 10 && t > tFase + 0.6) { log.AppendLine($"  soltou C: Empinando={ped.Empinando:0.00} pitch bike={Mathf.Asin(Mathf.Clamp(F<PipaVerse.Bicicleta>(ped,"bike").transform.forward.y,-1f,1f))*Mathf.Rad2Deg:0.0}°"); fase = 11; tFase = t; }
    // ---- 4) meio-fio de 15 cm: caixa temporária 7 m à frente, na rua
    if (fase == 11 && t > tFase + 0.3) {
      float yaw = F<float>(ped, "yaw"); var f = PipaVerse.Tri.Frente(yaw);
      caixa = GameObject.CreatePrimitive(PrimitiveType.Cube); caixa.name = "_meio_fio_teste"; Object.DestroyImmediate(caixa.GetComponent<Renderer>());
      var pc = j.transform.position + f * 7f; pc.y = j.transform.position.y + 0.075f;
      caixa.transform.SetPositionAndRotation(pc + f * 2f, PipaVerse.Tri.Rot(yaw)); caixa.transform.localScale = new Vector3(6f, 0.15f, 4f);
      Zerar(); zBase = j.transform.position.y; log.AppendLine($"{t:0.0}s meio-fio de 15 cm colocado 7 m à frente (v={F<float>(ped,"v"):0.00}); seguindo"); fase = 12; tFase = t; tLog = t; ult = "";
    }
    if (fase == 12) {
      Medir(ped, j); float y = j.transform.position.y - zBase; float dy = y - yMax; if (yMax > -50f) dyMax = Mathf.Max(dyMax, dy); yMax = Mathf.Max(yMax, y);
      string est = $"pulando={ped.Pulando} meioFio={ped.PuloMeioFio}"; if (est != ult) { log.AppendLine($"  {t - tFase:0.00}s {est} y={y:0.000} v={F<float>(ped,"v"):0.00}"); ult = est; }
      if (t > tFase + 3.5) { log.AppendLine($"RESUMO meio-fio: y final {y:0.000} (esperado ~0,15) | maior subida num quadro {dyMax:0.000} m (CC 'teleportando' daria 0,15 de uma vez) | direção mín {dotMin:0.000} | dist máx {distMax:0.00}"); PipaVerse.Pedalar.FrenteTeste = null; fase = 13; tFase = t; }
    }
    if (fase == 13 && t > tFase + 0.5) { Fim(); return; }
    if (fase == 99) Fim();
  }
  static T F<T>(object o, string n) { var f = o.GetType().GetField(n, BF); return f != null ? (T)f.GetValue(o) : default; }
  static void Fim() { EditorApplication.update -= Tick; PipaVerse.Pedalar.FrenteTeste = null; PipaVerse.Pedalar.LadoTeste = null; PipaVerse.Pedalar.EmpinarTeste = null; if (caixa != null) Object.Destroy(caixa); System.IO.File.WriteAllText(pasta + "bmx_manobras_log.txt", log.ToString()); }
}
