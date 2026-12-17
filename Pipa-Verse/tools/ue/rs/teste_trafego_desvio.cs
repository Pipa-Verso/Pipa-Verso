// [09/10/2026] Teste em Play do trânsito novo (desviar do que está parado, nunca entrar em outro carro, frear para gente).
// 1) 0–70 s: mede a cada quadro a penetração de cada carro em movimento nos carros parados (ModelosCenario/carro_*) e entre si;
//    conta os carros que contornaram (|desvio| > 1 m ao lado de um parado). Jogador na calçada ao lado do parado mais
//    movimentado; fotos (tela do Windows) quando um carro contorna perto.
// 2) 70 s: jogador parado no meio da faixa 40 m à frente de um carro andando: distância em que parou, freada máxima, fotos.
// Log: tools/ue/fotos_trafego/desvio_log.txt
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection; using System.Collections.Generic; using System.Text;
public static class Script {
  const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Instance;
  static string pasta = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_trafego/";
  static StringBuilder log = new StringBuilder(); static double t0, pausado, soltarEm = -1, espera; static int fase, fotos;
  class Parado { public Transform t; public Vector2 c, f; public float w, l; public float maxPen; public int contornos; public HashSet<int> vistos = new HashSet<int>(); }
  static List<Parado> parados; static float maxPenCarros; static string parPen = ""; static PipaVerse.Motorista alvoCarro; static float vAntes, gapMin, aMax, vAnt; static double tPed; static Vector3 posJog; static Parado foco; static int contTot;
  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    System.IO.Directory.CreateDirectory(pasta); log.Clear(); fase = 0; fotos = 0; pausado = 0; soltarEm = -1; parados = null; maxPenCarros = 0; parPen = ""; alvoCarro = null; contTot = 0;
    t0 = EditorApplication.timeSinceStartup; Application.runInBackground = true; espera = 3;
    var demo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    try { if (demo != null && Time.timeScale == 0f) { demo.GetType().GetMethod("ContinuarExplorando", BF)?.Invoke(demo, null); espera = 16; } } catch { }
    EditorApplication.update -= Tick; EditorApplication.update += Tick;
    return "teste iniciado";
  }
  static T F<T>(object o, string n) { var f = o.GetType().GetField(n, BF | BindingFlags.Public); return f != null ? (T)f.GetValue(o) : default; }
  static void Foto(string n) {
    Time.timeScale = 0f; soltarEm = EditorApplication.timeSinceStartup + 1.2;
    var ps = new System.Diagnostics.ProcessStartInfo("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -File \"D:/Pipa Verse/Pipa-Verse/tools/ue/foto_tela.ps1\" \"" + pasta + n + ".png\"") { CreateNoWindow = true, UseShellExecute = false };
    System.Diagnostics.Process.Start(ps); log.AppendLine("   foto " + n); fotos++; }
  static void Camera(PipaVerse.Jogador j, Vector3 alvo, float dist) {
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var rig = jogo.GetType().GetField("rig", BF | BindingFlags.Public)?.GetValue(jogo) as PipaVerse.CameraRig;
    var d = alvo - j.transform.position; d.y = 0;
    if (rig != null && d.sqrMagnitude > 0.01f) { var dn = d.normalized; var f = new Vector3(-dn.z, 0, dn.x); rig.yaw = Mathf.Atan2(f.x, -f.z); rig.distancia = dist; rig.pitch = -0.3f; }
  }
  static float Sobrepoe(Vector2 ca, Vector2 fa, float wa, float la, Vector2 cb, Vector2 fb, float wb, float lb) {
    var ra = new Vector2(fa.y, -fa.x); var rb = new Vector2(fb.y, -fb.x); var d = cb - ca;
    float E(Vector2 u) => wa * Mathf.Abs(Vector2.Dot(ra, u)) + la * Mathf.Abs(Vector2.Dot(fa, u)) + wb * Mathf.Abs(Vector2.Dot(rb, u)) + lb * Mathf.Abs(Vector2.Dot(fb, u)) - Mathf.Abs(Vector2.Dot(d, u));
    return Mathf.Min(Mathf.Min(E(fa), E(ra)), Mathf.Min(E(fb), E(rb))); }
  static void Medir(PipaVerse.Motorista m, out Vector2 c, out Vector2 f, out float w, out float l) {
    c = new Vector2(m.pos.x, m.pos.z); f = new Vector2(m.frenteV.x, m.frenteV.z).normalized; w = F<float>(m, "meiaLargura"); l = F<float>(m, "meioComprimento"); }
  static void Tick() {
    if (!EditorApplication.isPlaying) { Fim(); return; }
    if (soltarEm > 0) { if (EditorApplication.timeSinceStartup < soltarEm) return; Time.timeScale = 1f; soltarEm = -1; pausado += 1.2; }
    double t = EditorApplication.timeSinceStartup - t0 - pausado;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var tr = PipaVerse.TrafegoCidade.Instancia;
    if (j == null || tr == null || tr.Motoristas.Count == 0 || t < espera) return;
    var ms = tr.Motoristas.Where(x => x != null).ToList();
    if (parados == null) {
      parados = new List<Parado>();
      var mc = GameObject.Find("ModelosCenario");
      foreach (Transform c in mc.transform) { if (!c.name.StartsWith("carro_")) continue;
        // caixa no referencial do carro: cantos dos bounds locais das malhas
        Vector3 mn = Vector3.one * 1e9f, mx = -Vector3.one * 1e9f;
        foreach (var mf in c.GetComponentsInChildren<MeshFilter>()) { if (mf.sharedMesh == null) continue; var b = mf.sharedMesh.bounds;
          for (int k = 0; k < 8; k++) { var p = new Vector3((k & 1) == 0 ? b.min.x : b.max.x, (k & 2) == 0 ? b.min.y : b.max.y, (k & 4) == 0 ? b.min.z : b.max.z);
            var lp = c.InverseTransformPoint(mf.transform.TransformPoint(p)); mn = Vector3.Min(mn, lp); mx = Vector3.Max(mx, lp); } }
        var cen = c.TransformPoint((mn + mx) / 2f); var ext = (mx - mn) / 2f;
        // eixo longo = frente
        bool zLongo = ext.z >= ext.x; var fw = zLongo ? c.forward : c.right;
        parados.Add(new Parado { t = c, c = new Vector2(cen.x, cen.z), f = new Vector2(fw.x, fw.z).normalized, w = zLongo ? ext.x : ext.z, l = zLongo ? ext.z : ext.x });
        log.AppendLine($"parado {c.name} centro {cen} meia larg {(zLongo ? ext.x : ext.z):0.00} meio comp {(zLongo ? ext.z : ext.x):0.00} colisores {c.GetComponentsInChildren<Collider>().Length}");
      }
      log.AppendLine($"{ms.Count} carros andando");
    }
    // ---- medição contínua
    foreach (var m in ms) {
      Medir(m, out var c, out var f, out var w, out var l);
      foreach (var p in parados) {
        if ((c - p.c).sqrMagnitude > 30f * 30f) continue;
        float pen = Sobrepoe(c, f, w, l, p.c, p.f, p.w, p.l);
        if (pen > p.maxPen) { p.maxPen = pen; log.AppendLine($"{t:0.0}s PENETRAÇÃO {m.name} em {p.t.name}: {pen:0.00} m (v {m.v:0.0}, desvio {m.desvio:0.00})"); }
        if (Mathf.Abs(m.desvio) > 1f && (c - p.c).sqrMagnitude < 9f * 9f && p.vistos.Add(m.GetInstanceID())) { p.contornos++; contTot++; log.AppendLine($"{t:0.0}s {m.name} contornou {p.t.name} (desvio {m.desvio:0.00} m, v {m.v * 3.6f:0} km/h)");
          if (fase == 1 && p == foco && fotos < 4) Foto($"contorno_{fotos:00}"); }
      }
    }
    for (int a = 0; a < ms.Count; a++) { Medir(ms[a], out var ca, out var fa, out var wa, out var la);
      for (int b = a + 1; b < ms.Count; b++) { if ((ms[a].pos - ms[b].pos).sqrMagnitude > 64f) continue; Medir(ms[b], out var cb, out var fb, out var wb, out var lb);
        float pen = Sobrepoe(ca, fa, wa, la, cb, fb, wb, lb); if (pen > maxPenCarros + 0.05f) { maxPenCarros = pen; parPen = $"{ms[a].name} x {ms[b].name} {pen:0.00} m em {ms[a].pos}"; log.AppendLine($"{t:0.0}s carro DENTRO de carro: {parPen}"); } } }
    // ---- fase 0: jogador na calçada ao lado do parado mais perto de uma faixa movimentada (o primeiro com carro a < 60 m)
    if (fase == 0) {
      foco = parados.OrderBy(p => ms.Min(m => (new Vector2(m.pos.x, m.pos.z) - p.c).sqrMagnitude)).First();
      var pc = new Vector3(foco.c.x, 0, foco.c.y); var lado = new Vector3(-foco.f.y, 0, foco.f.x);
      // procura o meio-fio: lado com chão mais alto (calçada) até 12 m
      Vector3 melhor = pc + lado * 6f;
      foreach (var sgn in new[] { 1f, -1f }) for (float x = 3; x < 14; x += 0.5f) { var q = pc + lado * sgn * x; if (Physics.Raycast(q + Vector3.up * 5, Vector3.down, out var h, 10, PipaVerse.Tri.MascaraCenario) && h.point.y > 0.1f) { melhor = h.point + lado * sgn * 0.8f; goto achou; } }
      achou:
      j.Teleportar(melhor); posJog = melhor; log.AppendLine($"{t:0.0}s jogador ao lado de {foco.t.name} em {melhor}"); fase = 1;
    }
    if (fase == 1) { Camera(j, new Vector3(foco.c.x, 0, foco.c.y), 7f); if (t > 75) fase = 2; }
    // ---- fase 2: jogador parado no meio da faixa à frente de um carro andando
    if (fase == 2) {
      alvoCarro = ms.Where(m => m.v > 7f && m.desvio == 0f && (m.pos - j.transform.position).sqrMagnitude < 250f * 250f).OrderBy(m => (m.pos - j.transform.position).sqrMagnitude).FirstOrDefault();
      if (alvoCarro == null) { if (t > 110) { log.AppendLine("nenhum carro rápido perto para o teste do pedestre"); Fim(); } return; }
      var ponto = (Vector3)alvoCarro.GetType().GetMethod("Ponto", BF).Invoke(alvoCarro, new object[] { alvoCarro.s + 40f });
      j.Teleportar(ponto + Vector3.up * 0.1f); j.facing = PipaVerse.Tri.YawDe(-alvoCarro.frenteV);
      vAntes = alvoCarro.v; gapMin = 999; aMax = 0; vAnt = alvoCarro.v; tPed = t; fase = 3;
      log.AppendLine($"{t:0.0}s PEDESTRE: jogador no meio da faixa 40 m à frente de {alvoCarro.name} a {vAntes * 3.6f:0} km/h");
    }
    if (fase == 3) {
      var d = j.transform.position - alvoCarro.pos; d.y = 0; float gap = Vector3.Dot(d, alvoCarro.frenteV) - F<float>(alvoCarro, "meioComprimento");
      gapMin = Mathf.Min(gapMin, gap); float dtq = Time.deltaTime; if (dtq > 0) aMax = Mathf.Max(aMax, (vAnt - alvoCarro.v) / dtq); vAnt = alvoCarro.v;
      Camera(j, alvoCarro.pos, 6f);
      double u = t - tPed;
      if (fotos < 8 && ((u > 1.0 && u < 1.1) || (alvoCarro.v < 0.1f && !log.ToString().Contains("PAROU")))) { if (alvoCarro.v < 0.1f) log.AppendLine($"{t:0.0}s PAROU a {gap:0.00} m do jogador (freada máx {aMax:0.0} m/s², {u:0.0} s depois)"); Foto($"pedestre_{fotos:00}"); }
      if (u > 12) { log.AppendLine($"pedestre: v inicial {vAntes * 3.6f:0} km/h, menor distância {gapMin:0.00} m, freada máx {aMax:0.0} m/s², v final {alvoCarro.v:0.0}, desvio final {alvoCarro.desvio:0.00}"); Fim(); }
    }
  }
  static void Fim() {
    Time.timeScale = 1f; EditorApplication.update -= Tick;
    log.AppendLine("--- RESUMO");
    if (parados != null) foreach (var p in parados) log.AppendLine($"{p.t.name}: penetração máx {p.maxPen:0.00} m, contornos {p.contornos}");
    log.AppendLine($"carro dentro de carro (máx) {maxPenCarros:0.00} m {parPen}; contornos {contTot}");
    System.IO.File.WriteAllText(pasta + "desvio_log.txt", log.ToString());
  }
}
