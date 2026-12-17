// [20/10/2026 T8] Teste em Play: carro do trânsito x jogador parado no meio da faixa, em 3 velocidades (25/40/58 km/h),
// jogador aparecendo a GAP m da frente do carro. Mede a cada quadro: velocidade, distância (para-choque → corpo), desvio lateral,
// motivo; se bateu (caixa do carro alcança a cápsula). Prints em tools/historia/cap2/missao/fotos/t8_@ARG@_<cen>_<n>.png
// Log: tools/agentes_20-10/T8_carros_desvio/log_@ARG@.txt
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection; using System.Collections.Generic; using System.Text;
public static class Script {
  const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;
  static string tag = "@ARG@";
  static string logArq = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T8_carros_desvio/log_" + tag + ".txt";
  static string fotos = "D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/missao/fotos/t8_" + tag + "_";
  static StringBuilder log = new StringBuilder(); static double t0, tCen; static int cen, nFoto, fase; static bool bateu;
  static readonly float[] VKMH = { 25f, 40f, 58f }; const float GAP = 20f;
  static PipaVerse.Motorista car; static float gapMin, vBate, latFim, vMin, desvMax; static float meioC, meiaL; static int quadros;
  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    log.Clear(); cen = 0; fase = 0; t0 = EditorApplication.timeSinceStartup; Application.runInBackground = true;
    EditorApplication.update -= Tick; EditorApplication.update += Tick;
    return "teste T8 iniciado (" + tag + ")";
  }
  static T F<T>(object o, string n) { var f = o.GetType().GetField(n, BF); return f != null ? (T)f.GetValue(o) : default; }
  static void Cam(PipaVerse.Jogador j, Vector3 alvo, float dist) {
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var rig = jogo?.GetType().GetField("rig", BF)?.GetValue(jogo) as PipaVerse.CameraRig;
    var d = alvo - j.transform.position; d.y = 0;
    if (rig != null && d.sqrMagnitude > 0.01f) { var dn = d.normalized; var f = new Vector3(-dn.z, 0, dn.x); rig.yaw = Mathf.Atan2(f.x, -f.z) + 0.5f; rig.distancia = dist; rig.pitch = -0.25f; }
  }
  static void Foto(string n) { ScreenCapture.CaptureScreenshot(fotos + n + ".png"); log.AppendLine("   foto " + fotos + n + ".png"); }
  static void Tick() {
    if (!EditorApplication.isPlaying) { Fim("saiu do Play"); return; }
    double t = EditorApplication.timeSinceStartup - t0;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var tr = PipaVerse.TrafegoCidade.Instancia;
    if (j == null || tr == null || t < 2) return;
    if (t > 240) { Fim("tempo esgotado"); return; }
    if (fase == 0) {
      // escolhe carro: andando, sem desvio, na vista, trecho reto e longo à frente, vmax suficiente, ninguém na frente
      float vAlvo = VKMH[cen] / 3.6f; var jp = j.transform.position;
      var cands = tr.Motoristas.Where(m => m != null && m.isActiveAndEnabled && m.v > 3f && Mathf.Abs(m.desvio) < 0.05f && m.Atual != null && !m.Atual.conexao
        && m.Atual.vmax >= vAlvo - 0.3f && m.Atual.L - m.s > GAP + 45f && (m.pos - jp).sqrMagnitude < 400f * 400f).ToList();
      PipaVerse.Motorista esc = null;
      foreach (var m in cands.OrderBy(m => (m.pos - jp).sqrMagnitude)) {
        var a = m.Atual; var p0 = a.Ponto(m.s); var p1 = a.Ponto(m.s + GAP + 30f);
        // reto: o meio do trecho a menos de 0,6 m da corda
        var pm = a.Ponto(m.s + (GAP + 30f) / 2f); var cd = p1 - p0; cd.y = 0; var w = pm - p0; w.y = 0;
        if (Vector3.Cross(cd.normalized, w).magnitude > 0.6f) continue;
        bool livre = true;
        foreach (var o in tr.Motoristas) { if (o == null || o == m) continue; var d = o.pos - m.pos; d.y = 0; float fr = Vector3.Dot(d, m.frenteV); float la = Mathf.Abs(Vector3.Dot(d, m.direitaV)); if (fr > -5f && fr < GAP + 40f && la < 8f) { livre = false; break; } }
        if (!livre) continue;
        esc = m; break;
      }
      if (esc == null) { if (t - tCen > 30 && tCen > 0) { log.AppendLine($"cenário {VKMH[cen]} km/h: nenhum carro serve"); Prox(); } if (tCen == 0) tCen = t; return; }
      car = esc; meioC = F<float>(car, "meioComprimento"); meiaL = F<float>(car, "meiaLargura");
      car.v = vAlvo;
      var ponto = car.Atual.Ponto(car.s + GAP + meioC + 0.35f + 0.3f);
      j.Teleportar(ponto + Vector3.up * 0.05f); j.facing = PipaVerse.Tri.YawDe(-car.frenteV);
      gapMin = 999; vBate = -1; vMin = 999; desvMax = 0; bateu = false; nFoto = 0; quadros = 0; tCen = t; fase = 1;
      log.AppendLine($"=== CENÁRIO {cen + 1}: {car.name} a {car.v * 3.6f:0} km/h (vmax faixa {car.Atual.vmax * 3.6f:0}), jogador parado no meio da faixa, larg/2 {meiaL:0.00} comp/2 {meioC:0.00}, tReacao {F<float>(car, "tReacao"):0.00} s");
      return;
    }
    if (fase == 1) {
      double u = t - tCen; quadros++;
      if (car == null || !car.isActiveAndEnabled) { log.AppendLine("carro sumiu"); Prox(); return; }
      var d = j.transform.position - car.pos; d.y = 0;
      float fr = Vector3.Dot(d, car.frenteV), la = Vector3.Dot(d, -car.direitaV);
      float gap = fr - meioC - 0.3f;                         // para-choque → frente do corpo (raio 0,3)
      bool lado = Mathf.Abs(la) < meiaL + 0.3f;
      float gapR = lado ? gap : Mathf.Sqrt(Mathf.Max(0, gap) * Mathf.Max(0, gap) + Mathf.Pow(Mathf.Abs(la) - meiaL - 0.3f, 2));
      if (fr > -meioC) gapMin = Mathf.Min(gapMin, gapR);
      vMin = Mathf.Min(vMin, car.v); desvMax = Mathf.Max(desvMax, Mathf.Abs(car.desvio));
      if (!bateu && lado && gap <= 0.02f && fr > -meioC) { bateu = true; vBate = car.v; log.AppendLine($"   {u:0.00}s BATEU a {car.v * 3.6f:0.0} km/h (lado {la:0.00})"); Foto($"c{cen + 1}_batida"); }
      if (quadros % 3 == 0 || u < 0.1)
        log.AppendLine($"   {u:0.00}s v {car.v * 3.6f,5:0.0} km/h  dist {gap,6:0.00} m  lado {la,5:0.00}  desvio {car.desvio,5:0.00} alvo {F<float>(car, "desvioAlvo"),5:0.00}  emerg {F<bool>(car, "emergencia")}  mot {car.MotivoParada}  limGente {Mathf.Min(99f, F<float>(car, "limGente")),5:0.0} gapGente {Mathf.Min(99f, F<float>(car, "gapGente")),5:0.0} vJog {(j.GetComponent<CharacterController>()?.velocity ?? Vector3.zero).magnitude:0.00}");
      Cam(j, car.pos, 9f);
      if ((nFoto == 0 && u > 0.6) || (nFoto == 1 && u > 1.6) || (nFoto == 2 && u > 2.6)) { Foto($"c{cen + 1}_{nFoto}"); nFoto++; }
      bool passou = fr < -meioC - 1f; bool parou = car.v < 0.05f && u > 2;
      if (u > 10 || passou || (parou && u > 4) || (bateu && u > 3)) {
        string res = bateu ? $"BATEU a {vBate * 3.6f:0.0} km/h" : parou ? $"PAROU a {gapMin:0.00} m" : passou ? $"DESVIOU (passou ao lado, menor distância {gapMin:0.00} m)" : "sem desfecho";
        log.AppendLine($"--> cenário {cen + 1} ({VKMH[cen]} km/h): {res}; v mínima {vMin * 3.6f:0.0} km/h; desvio lateral máx {desvMax:0.00} m; distância mínima {gapMin:0.00} m");
        if (!bateu) Foto($"c{cen + 1}_fim");
        Prox();
      }
    }
  }
  static void Prox() { cen++; fase = 0; tCen = 0; car = null; if (cen >= VKMH.Length) Fim("ok"); else System.IO.File.WriteAllText(logArq, log.ToString()); }
  static void Fim(string m) { EditorApplication.update -= Tick; log.AppendLine("FIM: " + m); System.IO.File.WriteAllText(logArq, log.ToString()); }
}
