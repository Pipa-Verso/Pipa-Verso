// 22/11/2026 (T32, Eduardo: "não dá pra andar direito na rampa da pista nem de skate e nem de bike ... subir a rampa e descer na
// mesma rampa"). Teste em Play (cidade por setores). ARG = "nome veiculo rampa modo valor"
//   veiculo = skate | bike; rampa = leste | sul (quarters da pista da Praça, Bairro_Praca/Pista_skate)
//   modo = vel  → começa a 'dist' m do pé da rampa já com 'valor' m/s, sem tecla (só a física da rampa)
//   modo = W | WS → começa parado a 'valor' m do pé e segura W (WS = W + Shift) com teclas de verdade (Input System)
// Mede a cada quadro: distância ao pé, altura da origem acima do chão plano, velocidade, modo rampa, ar, e a folga de CADA roda até a
// malha (leque de raios no plano da roda a partir do centro; dentro de um colisor = negativo). Fotos de lado a cada 0,2 s na rampa.
using UnityEngine; using UnityEditor; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel; using System.Linq; using System.Reflection; using System.Collections.Generic;
public static class Script {
  const string ARG = "@ARG@";
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t32_rampa/medidas/";
  const string FOTOS = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-22/t32_rampa/";
  static string nome, veic, rampa, modo; static float valor; static int fase; static double t0, tFase, tFoto, tRampa = -1, tSaiu = -1;
  static System.Text.StringBuilder log = new System.Text.StringBuilder(), csv = new System.Text.StringBuilder();
  static Key[] teclas = new Key[0]; static PipaVerse.Jogador j; static PipaVerse.Skate sk; static PipaVerse.Pedalar pd; static PipaVerse.Skateboard board; static PipaVerse.Bicicleta bike;
  static Vector3 pe, dir, inicio; static float yChao, hMax, vEntrada = -1, vMaxDesc, gapMin = 9, gapMax = -9, distMax = -9; static int nGap, nGapRuim, fotoN; static bool estevePe, voltou;
  static List<float> vSobe = new List<float>(), vDesce = new List<float>();
  static void L(string s) { log.AppendLine(s); }
  static readonly BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Instance;
  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    var a = ARG.Split(' '); nome = a[0]; veic = a[1]; rampa = a[2]; modo = a[3]; valor = float.Parse(a[4], System.Globalization.CultureInfo.InvariantCulture);
    System.IO.Directory.CreateDirectory(DIR); System.IO.Directory.CreateDirectory(FOTOS);
    log.Clear(); csv.Clear(); csv.AppendLine("t;dist_pe;altura;v;v3d;naRampa;vert;noAr;gap_min_mm;gap_max_mm;rodas_medidas");
    fase = 0; hMax = 0; vEntrada = -1; vMaxDesc = 0; gapMin = 9; gapMax = -9; nGap = 0; nGapRuim = 0; fotoN = 0; estevePe = false; voltou = false; distMax = -9; tRampa = -1; tSaiu = -1; vSobe.Clear(); vDesce.Clear();
    Application.runInBackground = true; EditorApplication.isPaused = false;
    j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return "sem Jogador";
    sk = j.GetComponent<PipaVerse.Skate>(); pd = j.GetComponent<PipaVerse.Pedalar>();
    if (sk != null && sk.Ativo) sk.Desmontar(); if (pd != null && pd.Ativo) pd.Desmontar();
    // vai para perto da pista da Praça e espera os setores carregarem
    j.Teleportar(new Vector3(670f, 1.0f, 95f));
    t0 = EditorApplication.timeSinceStartup; fase = 1; tFase = 0;
    EditorApplication.update -= Tick; EditorApplication.update += Tick;
    InputSystem.onBeforeUpdate -= B; InputSystem.onBeforeUpdate += B;
    return "teste iniciado " + ARG;
  }
  static Transform Achar(string n) {
    foreach (var t in Resources.FindObjectsOfTypeAll<Transform>()) if (t.name == n && t.gameObject.scene.IsValid() && t.gameObject.activeInHierarchy) return t;
    return null;
  }
  static bool ChaoV(Vector3 q, out RaycastHit hh) {
    hh = default; float melhor = -1e9f; bool ok = false;
    foreach (var h in Physics.RaycastAll(q + Vector3.up * 5f, Vector3.down, 12f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) {
      if (h.collider.GetComponentInParent<PipaVerse.Jogador>() || h.collider.GetComponentInParent<PipaVerse.Skateboard>() || h.collider.GetComponentInParent<PipaVerse.Bicicleta>()) continue;
      if (h.point.y > melhor) { melhor = h.point.y; hh = h; ok = true; } }
    return ok;
  }
  static bool Geometria() {
    var t = Achar(rampa == "sul" ? "Skate_quarter_sul" : "Skate_quarter_leste"); if (t == null) { L("rampa não achada (setor não carregado?)"); return false; }
    var cols = t.GetComponentsInChildren<Collider>(); var rend = t.GetComponentInChildren<Renderer>();
    L($"rampa {t.name} caminho={Caminho(t)} renderer={(rend ? rend.GetType().Name : "-")} bounds={(rend ? rend.bounds.ToString("F2") : "-")}");
    foreach (var c in cols) { var mc = c as MeshCollider; L($"  colisor {c.GetType().Name} em '{c.name}' ativo={c.enabled && c.gameObject.activeInHierarchy} trigger={c.isTrigger} camada={LayerMask.LayerToName(c.gameObject.layer)} {(mc ? $"malha={(mc.sharedMesh ? mc.sharedMesh.name + " tri=" + mc.sharedMesh.triangles.Length / 3 : "NENHUMA")} convexo={mc.convex}" : "")} bounds={c.bounds.ToString("F2")}"); }
    // outros colisores que cobrem a rampa (setor com colisor separado)
    var b = rend ? rend.bounds : cols[0].bounds;
    foreach (var c in Physics.OverlapBox(b.center, b.extents * 0.98f, Quaternion.identity, ~0, QueryTriggerInteraction.Collide)) if (!cols.Contains(c)) { var mc = c as MeshCollider; L($"  colisor vizinho {c.GetType().Name} '{Caminho(c.transform)}' trigger={c.isTrigger} {(mc && mc.sharedMesh ? "malha=" + mc.sharedMesh.name + " tri=" + mc.sharedMesh.triangles.Length / 3 : "")} bounds={c.bounds.ToString("F2")}"); }
    // eixo curto = sentido de subida; o lado baixo = pé
    bool curtoX = b.size.x < b.size.z; var eixo = curtoX ? Vector3.right : Vector3.forward;
    var c0 = b.center; float meia = (curtoX ? b.size.x : b.size.z) * 0.5f;
    ChaoV(c0 - eixo * (meia + 2f), out var hA); ChaoV(c0 + eixo * (meia + 2f), out var hB);
    // perfil ao longo do eixo
    var perfil = new System.Text.StringBuilder(); float hNeg = 0, hPos = 0;
    for (float s = -meia - 0.5f; s <= meia + 0.51f; s += 0.25f) { if (ChaoV(c0 + eixo * s, out var h)) { perfil.Append($"{s:0.00}:{h.point.y:0.00}/{Mathf.Acos(Mathf.Clamp(h.normal.y, -1, 1)) * Mathf.Rad2Deg:0}° "); if (s < -meia * 0.5f) hNeg = Mathf.Max(hNeg, h.point.y); if (s > meia * 0.5f) hPos = Mathf.Max(hPos, h.point.y); } }
    dir = hPos > hNeg ? eixo : -eixo; yChao = Mathf.Min(hA.point.y, hB.point.y);
    // pé = primeiro ponto (vindo de fora) em que o chão sobe 2 cm
    pe = c0 - dir * (meia + 0.5f);
    for (float s = 0f; s < meia * 2f + 1f; s += 0.02f) { if (ChaoV(c0 - dir * (meia + 0.5f) + dir * s, out var h) && h.point.y > yChao + 0.02f) { pe = c0 - dir * (meia + 0.5f) + dir * s; break; } }
    pe.y = yChao;
    L($"perfil (m ao longo do eixo: altura/inclinação): {perfil}");
    L($"chão plano y={yChao:0.000}; pé da rampa {pe:F2}; subida para {dir:F0}; altura da rampa {Mathf.Max(hPos, hNeg) - yChao:0.00} m");
    return true;
  }
  static string Caminho(Transform t) { var s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }
  static void B() {
    if (!Application.isPlaying) { InputSystem.onBeforeUpdate -= B; return; }
    if (InputState.currentUpdateType != InputUpdateType.Dynamic) return;
    var kb = Keyboard.current; if (kb == null) return;
    InputState.Change(kb, new KeyboardState(teclas), InputUpdateType.Dynamic);
    if (fase >= 9) InputSystem.onBeforeUpdate -= B;
  }
  static void Camera(Vector3 olhar) {
    Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var f = typeof(PipaVerse.Jogo).GetField("rig", BF);
    var rig = f?.GetValue(jogo) as PipaVerse.CameraRig; if (rig == null) { L("  (sem CameraRig)"); return; }
    rig.yaw = Mathf.Atan2(olhar.x, -olhar.z);
  }
  static float V() => veic == "skate" ? sk.Velocidade : (float)typeof(PipaVerse.Pedalar).GetField("v", BF).GetValue(pd);
  static string Prop(object o, string n) { var p = o.GetType().GetProperty(n); return p == null ? "-" : ((bool)p.GetValue(o) ? "1" : "0"); }
  // folga de cada roda: leque de raios no plano (frente, cima) do veículo a partir do centro da roda
  static void Folgas(out float mn, out float mx, out int n) {
    mn = 9; mx = -9; n = 0; Transform vt; List<Renderer> rodas; float R;
    if (veic == "skate") { vt = board.transform; rodas = board.GetComponentsInChildren<Renderer>().Where(r => r is MeshRenderer && r.name.StartsWith("Wheels")).ToList(); R = board.RaioRoda; }
    else { vt = bike.transform; rodas = bike.GetComponentsInChildren<Renderer>().Where(r => r.name.Contains("Wheel")).ToList(); R = PipaVerse.Bicicleta.RAIO_RODA; }
    foreach (var r in rodas) {
      var c = r.bounds.center; float best = 9f;
      bool dentro = Physics.OverlapSphere(c, R * 0.5f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore).Any(k => !k.GetComponentInParent<PipaVerse.Jogador>() && !k.GetComponentInParent<PipaVerse.Skateboard>() && !k.GetComponentInParent<PipaVerse.Bicicleta>());
      for (int k = -16; k <= 16; k++) {
        float th = k * 5f * Mathf.Deg2Rad; var d = (-vt.up * Mathf.Cos(th) + vt.forward * Mathf.Sin(th)).normalized;
        foreach (var h in Physics.RaycastAll(c, d, R + 0.3f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) {
          if (h.collider.GetComponentInParent<PipaVerse.Jogador>() || h.collider.GetComponentInParent<PipaVerse.Skateboard>() || h.collider.GetComponentInParent<PipaVerse.Bicicleta>()) continue;
          best = Mathf.Min(best, h.distance); }
      }
      float gap = dentro ? -R : best < 9f ? best - R : float.NaN;
      if (float.IsNaN(gap)) continue;
      mn = Mathf.Min(mn, gap); mx = Mathf.Max(mx, gap); n++;
    }
  }
  static void Tick() {
    if (!EditorApplication.isPlaying) { Fim("saiu do Play"); return; }
    double t = EditorApplication.timeSinceStartup - t0;
    if (fase == 1 && t > 8.0) {
      if (!Geometria()) { if (t > 30) { Fim("sem rampa"); } return; }
      inicio = pe - dir * (modo == "vel" ? 3.0f : valor); inicio.y = yChao;
      if (ChaoV(inicio, out var hi)) inicio.y = hi.point.y;
      float yawV = PipaVerse.Tri.YawDe(dir);
      if (veic == "skate") {
        board = PipaVerse.Skateboard.Todos.Where(x => !x.Montado).OrderBy(x => (x.transform.position - j.transform.position).sqrMagnitude).FirstOrDefault();
        if (board == null) { Fim("sem skate"); return; }
        board.Estacionar(inicio + Vector3.up * 0.05f, yawV);
        // bikes dos testes anteriores paradas no caminho: para o lado (8 m)
        foreach (var bk in Object.FindObjectsByType<PipaVerse.Bicicleta>(FindObjectsSortMode.None)) if (!bk.Montada && Vector3.Distance(bk.transform.position, inicio) < 16f) bk.Estacionar(bk.transform.position + Vector3.Cross(Vector3.up, dir) * 8f, yawV);
        j.Teleportar(inicio + Vector3.Cross(Vector3.up, dir) * 0.6f); j.facing = yawV;
      } else {
        bike = Object.FindObjectsByType<PipaVerse.Bicicleta>(FindObjectsSortMode.None).Where(x => !x.Montada).OrderBy(x => (x.transform.position - j.transform.position).sqrMagnitude).FirstOrDefault();
        if (bike == null) { Fim("sem bike"); return; }
        bike.Estacionar(inicio, yawV);
        j.Teleportar(inicio - Vector3.Cross(Vector3.up, dir) * 0.3f); j.facing = yawV;
      }
      L($"{t:0.0}s veículo em {inicio:F2} rumo {dir:F2}");
      fase = 2; tFase = t;
    }
    if (fase == 2 && t > tFase + 2.0) {
      bool ok = veic == "skate" ? sk.AlternarMontar(true) : pd.AlternarMontar(true);
      L($"{t:0.0}s subir -> {ok}"); if (!ok) { Fim("não subiu"); return; }
      if (veic == "bike") bike = pd.Bike;
      Camera(Vector3.Cross(Vector3.up, dir)); fase = 3; tFase = t;
    }
    if (fase == 3 && t > tFase + 1.5) {
      if (veic == "skate") { var f = typeof(PipaVerse.Skate).GetField("yaw", BF); f.SetValue(sk, PipaVerse.Tri.YawDe(dir)); }
      else { var f = typeof(PipaVerse.Pedalar).GetField("yaw", BF); f.SetValue(pd, PipaVerse.Tri.YawDe(dir)); }
      if (modo == "vel") { typeof(PipaVerse.Skate).GetField("v", BF); (veic == "skate" ? typeof(PipaVerse.Skate).GetField("v", BF) : typeof(PipaVerse.Pedalar).GetField("v", BF)).SetValue(veic == "skate" ? (object)sk : pd, valor); }
      else teclas = modo == "WS" ? new[] { Key.W, Key.LeftShift } : new[] { Key.W };
      L($"{t:0.0}s partida: modo {modo} {valor}"); fase = 4; tFase = t; tFoto = t;
    }
    if (fase == 4) {
      if (Cursor.lockState != CursorLockMode.Locked) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
      var p = j.transform.position; float dist = Vector3.Dot(p - pe, dir); float h = p.y - yChao; float v = V();
      string naR = Prop(veic == "skate" ? (object)sk : pd, "NaRampa"), vert = Prop(veic == "skate" ? (object)sk : pd, "NoVert");
      bool noAr = veic == "skate" ? sk.NoAr : pd.Pulando;
      if (dist > -0.3f) estevePe = true;
      // soltou a tecla quando chega ao pé (a subida e a descida são só a física da rampa)
      if (teclas.Length > 0 && dist > -0.5f) { teclas = new Key[0]; L($"{t:0.0}s soltou as teclas a {dist:0.00} m do pé, v={v:0.00}"); }
      float mn = float.NaN, mx = float.NaN; int nr = 0;
      if (dist > -1.0f) { Folgas(out mn, out mx, out nr); if (nr == 0) { mn = mx = float.NaN; } }
      bool contato = dist > 0.05f && vert != "1" && !noAr && h > 0.03f;
      if (contato && nr > 0) { gapMin = Mathf.Min(gapMin, mn); gapMax = Mathf.Max(gapMax, mx); nGap++; if (mn < -0.005f || mx > 0.02f) nGapRuim++; }
      if (dist > 0f && tRampa < 0) { tRampa = t; vEntrada = v; L($"{t:0.0}s chegou ao pé: v={v:0.00} m/s"); }
      if (dist > distMax) distMax = dist;
      hMax = Mathf.Max(hMax, h);
      if (tRampa > 0 && !voltou) { if (dist >= distMax - 0.001f) vSobe.Add(v); else { vDesce.Add(v); vMaxDesc = Mathf.Max(vMaxDesc, v); } }
      if (tRampa > 0 && !voltou && dist < -0.3f) { voltou = true; tSaiu = t; L($"{t:0.0}s voltou da rampa (de volta no chão a 0,3 m do pé): v={v:0.00} m/s"); }
      csv.AppendLine(string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:0.000};{1:0.000};{2:0.000};{3:0.000};{4:0.000};{5};{6};{7};{8:0.0};{9:0.0};{10}", t, dist, h, v, 0f, naR, vert, noAr ? 1 : 0, mn * 1000f, mx * 1000f, nr));
      if (tRampa > 0 && !voltou && t >= tFoto && fotoN < 14) { fotoN++; ScreenCapture.CaptureScreenshot($"{FOTOS}{nome}_{fotoN:00}.png"); tFoto = t + 0.2; }
      if ((voltou && t > tSaiu + 1.0) || t > tFase + 14) { teclas = new Key[0]; fase = 9; tFase = t; }
    }
    if (fase == 9 && t > tFase + 0.5) Fim("ok");
  }
  static void Fim(string porque) {
    EditorApplication.update -= Tick; teclas = new Key[0];
    float vs = vSobe.Count > 0 ? vSobe.Last() : float.NaN;
    L($"RESUMO {nome}: veiculo={veic} rampa={rampa} modo={modo} {valor} | chegou ao pé a {vEntrada:0.00} m/s | subiu até {distMax:0.00} m além do pé e {hMax:0.000} m de altura (origem) | velocidade ao parar de subir {vs:0.00} m/s | desceu e voltou ao chão: {(voltou ? "SIM" : "NÃO")} com {(vDesce.Count > 0 ? vDesce.Last() : float.NaN):0.00} m/s (máx. na descida {vMaxDesc:0.00}) | folga rodas×malha na rampa: {gapMin * 1000f:0.0}…{gapMax * 1000f:0.0} mm em {nGap} quadros, fora de −5…+20 mm: {nGapRuim}");
    L("fim: " + porque);
    System.IO.File.WriteAllText(DIR + nome + "_log.txt", log.ToString());
    System.IO.File.WriteAllText(DIR + nome + "_quadros.csv", csv.ToString());
  }
}
