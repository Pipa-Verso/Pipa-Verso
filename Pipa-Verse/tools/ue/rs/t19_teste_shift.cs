// 19/11/2026 (T19, Eduardo: "de skate, apertar ou soltar o Shift não muda a velocidade"). Teste em Play com TECLAS DE VERDADE
// (Input System, como o t2p_entrada): acha uma reta plana e livre perto do jogador, estaciona o skate, sobe e:
//   fase A: W sozinho  (tA s)  → remada normal
//   fase B: W + Shift  (tB s)  → remada forte
//   fase C: W sozinho  (tC s)  → volta ao normal e desacelera aos poucos
// Mede a cada 0,1 s: velocidade do Skate (m/s), velocidade pelo deslocamento real, remadas (pé no chão) e o maior passo por quadro
// (teleporte). Fotos da remada em cada fase. ARG = "nome modo" com modo = novo | antigo (antigo = shiftRitmo/Forca/Teto = 1, sem
// desaceleração extra = o comportamento de antes desta correção).
using UnityEngine; using UnityEditor; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel; using System.Linq; using System.Reflection;
public static class Script {
  const string ARG = "@ARG@";
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-19/t19_shift_skate/medidas/";
  const string FOTOS = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-19/";
  const float tA = 5f, tB = 7f, tC = 7f, L_MIN = 200f;
  static string nome; static int fase; static double t0, tFase, tLog, tFoto; static System.Text.StringBuilder log = new System.Text.StringBuilder(), csv = new System.Text.StringBuilder();
  static Key[] teclas = new Key[0]; static Vector3 pAnt, pLog; static float passoMax; static bool remAnt; static int[] remadas = new int[4], ciclos = new int[4]; static float qAnt = -1f; static int fotoN;
  static PipaVerse.Skate sk; static PipaVerse.Jogador j;
  static void L(string s) { log.AppendLine(s); }
  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    var a = ARG.Split(' '); nome = a[0]; bool antigo = a.Length > 1 && a[1] == "antigo";
    System.IO.Directory.CreateDirectory(DIR); System.IO.Directory.CreateDirectory(FOTOS);
    log.Clear(); csv.Clear(); csv.AppendLine("t;fase;teclas;v_skate;v_real;remando;forte;anim;noAr;dt_jogo;ciclos"); fase = 0; remadas = new int[4]; ciclos = new int[4]; qAnt = -1f; passoMax = 0; fotoN = 0;
    Application.runInBackground = true; EditorApplication.isPaused = false;
    j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return "sem Jogador";
    sk = j.GetComponent<PipaVerse.Skate>(); if (sk == null) return "sem Skate";
    if (sk.Ativo) sk.AlternarMontar(false);
    if (antigo) { sk.shiftRitmo = 1f; sk.shiftForca = 1f; sk.shiftTeto = 1f; sk.shiftDesacel = 0f; }
    else { sk.shiftRitmo = 1.4f; sk.shiftForca = 1.5f; sk.shiftTeto = 1.5f; sk.shiftDesacel = 0.8f; }
    L($"modo={(antigo ? "ANTIGO (Shift = W)" : "NOVO")} shiftRitmo={sk.shiftRitmo} shiftForca={sk.shiftForca} shiftTeto={sk.shiftTeto} shiftDesacel={sk.shiftDesacel} transicao={sk.shiftTransicao}");
    // ---- reta plana e livre: pontos até 120 m do jogador, 16 direções
    var p0 = j.transform.position; Vector3 melhorP = Vector3.zero, melhorD = Vector3.zero; float melhorL = 0f, melhorDist = 1e9f;
    for (int gx = -15; gx <= 15; gx++) for (int gz = -15; gz <= 15; gz++) {
      var q = p0 + new Vector3(gx * 10f, 0f, gz * 10f);
      if (!Chao(q, p0.y, out float y0)) continue; q.y = y0;
      for (int k = 0; k < 16; k++) {
        var d = Quaternion.Euler(0f, k * 22.5f, 0f) * Vector3.forward;
        float l = Livre(q, d, y0);
        float dist = new Vector2(gx, gz).magnitude * 10f;
        if (l > melhorL + 1f || (l >= melhorL - 1f && dist < melhorDist)) { melhorL = l; melhorP = q; melhorD = d; melhorDist = dist; }
      }
    }
    if (a.Length >= 6) { var ci = System.Globalization.CultureInfo.InvariantCulture; melhorP = new Vector3(float.Parse(a[2], ci), 0f, float.Parse(a[3], ci)); melhorD = new Vector3(float.Parse(a[4], ci), 0f, float.Parse(a[5], ci)).normalized; Physics.Raycast(melhorP + Vector3.up * 4f, Vector3.down, out var hh, 10f, ~0, QueryTriggerInteraction.Ignore); melhorP.y = hh.point.y; melhorL = 154f; melhorDist = 0f; }
    if (melhorL < 60f) return "sem reta livre (maior " + melhorL.ToString("0") + " m)";
    L($"reta: início {melhorP:F1} direção {melhorD:F2} livre {melhorL:0} m (a {melhorDist:0} m do jogador)");
    var todos = Object.FindObjectsByType<PipaVerse.Skateboard>(FindObjectsSortMode.None);
    var b = todos.Where(x => !x.Montado).OrderBy(x => (x.transform.position - p0).sqrMagnitude).FirstOrDefault();
    if (b == null) return "sem skate na cena";
    b.Estacionar(melhorP + Vector3.up * 0.05f, PipaVerse.Tri.YawDe(melhorD));
    j.Teleportar(melhorP + Vector3.Cross(Vector3.up, melhorD) * 0.6f); j.facing = PipaVerse.Tri.YawDe(melhorD);
    t0 = EditorApplication.timeSinceStartup; tFase = 0; fase = 1;
    EditorApplication.update -= Tick; EditorApplication.update += Tick;
    InputSystem.onBeforeUpdate -= B; InputSystem.onBeforeUpdate += B;
    return "teste iniciado: " + log.ToString().Replace("\n", " | ").Replace("\"", "'");
  }
  static bool Chao(Vector3 p, float yRef, out float y) {
    y = 0f;
    if (!Physics.Raycast(p + Vector3.up * 4f, Vector3.down, out var h, 10f, ~0, QueryTriggerInteraction.Ignore)) return false;
    y = h.point.y; return Mathf.Abs(y - yRef) < 6f && h.normal.y > 0.995f;
  }
  static float Livre(Vector3 q, Vector3 d, float y0) {
    if (Physics.SphereCast(q + Vector3.up * 0.9f, 0.7f, d, out var hit, 300f, ~0, QueryTriggerInteraction.Ignore)) { if (hit.distance < 20f) return 0f; }
    float lim = hit.collider != null ? hit.distance - 5f : 300f, yAnt = y0;
    for (float s = 2f; s <= lim; s += 2f) {
      // também os lados do skate (±0,3 m): o meio-fio não pode estar embaixo de uma roda
      foreach (float lado in new[] { 0f, -0.35f, 0.35f }) {
        var pp = q + d * s + Vector3.Cross(Vector3.up, d) * lado;
        if (!Physics.Raycast(pp + Vector3.up * 2f, Vector3.down, out var h, 4f, ~0, QueryTriggerInteraction.Ignore)) return s - 2f;
        if (h.normal.y < 0.995f || Mathf.Abs(h.point.y - yAnt) > 0.04f && lado == 0f || Mathf.Abs(h.point.y - y0) > 0.6f) return s - 2f;
        if (lado == 0f) yAnt = h.point.y;
      }
    }
    return lim;
  }
  static void B() {
    if (!Application.isPlaying) { InputSystem.onBeforeUpdate -= B; return; }
    if (InputState.currentUpdateType != InputUpdateType.Dynamic) return;
    var kb = Keyboard.current; if (kb == null) return;
    InputState.Change(kb, new KeyboardState(teclas), InputUpdateType.Dynamic);
    if (fase >= 9) InputSystem.onBeforeUpdate -= B;   // já soltou tudo (teclas vazias) no buffer do jogo
  }
  static void Camera() {
    Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var f = typeof(PipaVerse.Jogo).GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance);
    var rig = f?.GetValue(jogo) as PipaVerse.CameraRig; if (rig == null) { L("  (sem CameraRig)"); return; }
    var d = PipaVerse.Tri.Frente(sk == null ? 0f : (float)typeof(PipaVerse.Skate).GetField("yaw", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(sk));
    rig.yaw = Mathf.Atan2(d.x, -d.z); L($"  câmera atrás do skate (yaw {rig.yaw:0.00})");
  }
  static string Teclas() => teclas.Length == 0 ? "-" : string.Join("+", teclas.Select(k => k == Key.LeftShift ? "Shift" : k.ToString()));
  static void Tick() {
    if (!EditorApplication.isPlaying) { Fim("saiu do Play"); return; }
    double t = EditorApplication.timeSinceStartup - t0;
    if (fase == 1 && t > 3.0) { bool ok = sk.AlternarMontar(true); L($"{t:0.0}s subir no skate -> {ok} frente={sk.frente} pos={j.transform.position:F2}"); if (!ok) { Fim("não subiu"); return; } fase = 2; tFase = t; Camera(); }
    if (fase == 2 && t > tFase + 1.0) { teclas = new[] { Key.W }; fase = 3; tFase = t; tLog = t; pAnt = pLog = j.transform.position; tFoto = t + 3.5; L($"{t:0.0}s FASE A: W sozinho"); }
    if (fase >= 3 && fase <= 5) {
      if (Cursor.lockState != CursorLockMode.Locked) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
      var p = j.transform.position; float passo = Vector3.Distance(new Vector3(p.x, 0, p.z), new Vector3(pAnt.x, 0, pAnt.z)); pAnt = p;
      passoMax = Mathf.Max(passoMax, passo);
      bool rem = sk.Remando; if (rem && !remAnt) remadas[fase - 3]++; remAnt = rem;
      { var bf = BindingFlags.NonPublic | BindingFlags.Instance; string an = typeof(PipaVerse.Skate).GetField("anim", bf).GetValue(sk).ToString();
        float ta = (float)typeof(PipaVerse.Skate).GetField("tAnim", bf).GetValue(sk); var cr = typeof(PipaVerse.Skate).GetField("cRemar", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
        int n = (int)cr.GetType().GetField("n").GetValue(cr); float q = an == "Remar" ? Mathf.Repeat(ta * 30f, n - 1) : -1f;
        if (q >= 0f && qAnt >= 0f && q < qAnt - 5f) ciclos[fase - 3]++; qAnt = q; }
      if (t >= tLog + 0.1) {
        float vReal = Vector3.Distance(new Vector3(p.x, 0, p.z), new Vector3(pLog.x, 0, pLog.z)) / (float)(t - tLog); pLog = p; tLog = t;
        string anim = typeof(PipaVerse.Skate).GetField("anim", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(sk)?.ToString();
        csv.AppendLine(string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:0.00};{1};{2};{3:0.000};{4:0.000};{5};{6:0.00};{7};{8};{9:0.000};{10}", t, "ABC"[fase - 3], Teclas(), sk.Velocidade, vReal, rem ? 1 : 0, sk.RemadaForte, anim, sk.NoAr ? 1 : 0, Time.deltaTime, ciclos[fase - 3]));
      }
      if (t >= tFoto && sk.Remando && fotoN < 9) { fotoN++; ScreenCapture.CaptureScreenshot($"{FOTOS}t19_{nome}_{"ABC"[fase - 3]}{fotoN}.png"); tFoto = t + 0.9; L($"  foto t19_{nome}_{"ABC"[fase - 3]}{fotoN}.png v={sk.Velocidade:0.00}"); }
      if (fase == 3 && t > tFase + tA) { L($"{t:0.0}s fim A: v={sk.Velocidade:0.00} remadas={remadas[0]} ({remadas[0] / tA:0.00}/s) ciclos completos da remada={ciclos[0]} ({ciclos[0] / tA:0.00}/s)"); teclas = new[] { Key.W, Key.LeftShift }; fase = 4; tFase = t; tFoto = t + 2.5; L($"{t:0.0}s FASE B: W + Shift"); }
      else if (fase == 4 && t > tFase + tB) { L($"{t:0.0}s fim B: v={sk.Velocidade:0.00} remadas={remadas[1]} ({remadas[1] / tB:0.00}/s) ciclos completos da remada={ciclos[1]} ({ciclos[1] / tB:0.00}/s)"); teclas = new[] { Key.W }; fase = 5; tFase = t; tFoto = t + 4.0; L($"{t:0.0}s FASE C: soltou o Shift (W seguro)"); }
      else if (fase == 5 && t > tFase + tC) { L($"{t:0.0}s fim C: v={sk.Velocidade:0.00} remadas={remadas[2]} ({remadas[2] / tC:0.00}/s) ciclos completos da remada={ciclos[2]} ({ciclos[2] / tC:0.00}/s)"); teclas = new Key[0]; fase = 9; tFase = t; L($"maior passo num quadro: {passoMax:0.000} m (teleporte = salto bem maior que v·dt)"); }
    }
    if (fase == 9 && t > tFase + 0.6) Fim("ok");
  }
  static void Fim(string porque) {
    EditorApplication.update -= Tick; teclas = new Key[0];
    L("fim: " + porque);
    System.IO.File.WriteAllText(DIR + nome + "_log.txt", log.ToString());
    System.IO.File.WriteAllText(DIR + nome + "_vel.csv", csv.ToString());
  }
}
