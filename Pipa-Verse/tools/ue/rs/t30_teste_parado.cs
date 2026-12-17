// 22/11/2026 (T30, Eduardo: "tô em cima do skate parado e ele tá andando sozinho sem comando nenhum"). Teste em Play com TECLAS
// DE VERDADE (Input System). ARG = "nome lugar" com lugar = plano (reta do T19, 109.8/196.2) | inclinado (chão de 1–4° perto) |
// "x z dx dz". Fases:
//   P: em cima do skate, SEM TECLA, 20 s           → posição e velocidade a cada 0,5 s (deslocamento tem que ser ~0)
//   R: W 4 s e solta (sem tecla) 25 s               → desacelera e para de vez
//   F: W 4 s e S seguro 6 s                          → freia, para e fica parado
//   S: W + Shift 13 s                                → teto 12 m/s (T19)
using UnityEngine; using UnityEditor; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel; using System.Linq; using System.Reflection;
public static class Script {
  const string ARG = "@ARG@";
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t30_skate_sozinho/medidas/";
  const string FOTOS = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-22/t30_skate_sozinho/";
  static string nome; static int fase; static double t0, tFase, tLog; static System.Text.StringBuilder log = new System.Text.StringBuilder(), csv = new System.Text.StringBuilder();
  static Key[] teclas = new Key[0]; static Vector3 pFase, pLog; static float vMax, tParou; static bool fotoA, fotoB;
  static PipaVerse.Skate sk; static PipaVerse.Jogador j;
  static readonly BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Instance;
  static void L(string s) { log.AppendLine(s); }
  static string F(Vector3 v) => string.Format(System.Globalization.CultureInfo.InvariantCulture, "({0:0.000}, {1:0.000}, {2:0.000})", v.x, v.y, v.z);
  static float H(Vector3 a, Vector3 b) { a.y = b.y = 0f; return Vector3.Distance(a, b); }
  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    var a = ARG.Split(' '); nome = a[0]; string lugar = a.Length > 1 ? a[1] : "plano";
    System.IO.Directory.CreateDirectory(DIR); System.IO.Directory.CreateDirectory(FOTOS);
    log.Clear(); csv.Clear(); csv.AppendLine("t;fase;teclas;v_skate;v_real;desloc_fase;x;y;z;inclinacao_chao;anim;ativo"); fase = 0; vMax = 0f; tParou = -1f; fotoA = fotoB = false;
    Application.runInBackground = true; EditorApplication.isPaused = false;
    j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return "sem Jogador";
    sk = j.GetComponent<PipaVerse.Skate>(); if (sk == null) return "sem Skate";
    if (sk.Ativo) sk.AlternarMontar(false);
    sk.shiftRitmo = 1.4f; sk.shiftForca = 1.5f; sk.shiftTeto = 1.5f; sk.shiftDesacel = 0.8f;
    var ci = System.Globalization.CultureInfo.InvariantCulture;
    Vector3 P = new Vector3(109.8f, 0f, 196.2f), D = Vector3.left; var p0 = j.transform.position;
    if (lugar == "inclinado") {
      // chão inclinado 1–4° (rua com caimento), com 3 m em volta no mesmo plano (sem meio-fio)
      float melhor = 1e9f; bool achou = false;
      for (int gx = -40; gx <= 40; gx++) for (int gz = -40; gz <= 40; gz++) {
        var q = p0 + new Vector3(gx * 3f, 0f, gz * 3f);
        if (!Physics.Raycast(q + Vector3.up * 6f, Vector3.down, out var h, 14f, ~0, QueryTriggerInteraction.Ignore)) continue;
        float ang = Vector3.Angle(h.normal, Vector3.up); if (ang < 1.2f || ang > 4f) continue;
        bool ok = true;
        foreach (var o in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right }) {
          if (!Physics.Raycast(h.point + o * 1.5f + Vector3.up * 3f, Vector3.down, out var h2, 6f, ~0, QueryTriggerInteraction.Ignore) || Vector3.Angle(h2.normal, h.normal) > 0.5f) { ok = false; break; }
          if (Physics.SphereCast(h.point + Vector3.up * 1f, 0.5f, o, out _, 3f, ~0, QueryTriggerInteraction.Ignore)) { ok = false; break; }
        }
        if (!ok) continue;
        float d = new Vector2(gx, gz).magnitude; if (d < melhor) { melhor = d; P = h.point; var desce = Vector3.ProjectOnPlane(Vector3.down, h.normal); desce.y = 0f; D = Vector3.Cross(Vector3.up, desce.normalized); achou = true; }
      }
      if (!achou) return "sem chão inclinado 1–4° perto";
      L($"lugar INCLINADO em {F(P)}: o skate fica de lado para a descida (direção {F(D)})");
    }
    else if (a.Length >= 6) { P = new Vector3(float.Parse(a[2], ci), 0f, float.Parse(a[3], ci)); D = new Vector3(float.Parse(a[4], ci), 0f, float.Parse(a[5], ci)).normalized; }
    if (lugar != "inclinado") { Physics.Raycast(P + Vector3.up * 4f, Vector3.down, out var hh, 10f, ~0, QueryTriggerInteraction.Ignore); P.y = hh.point.y; L($"lugar {lugar} em {F(P)} normal {F(hh.normal)} inclinação {Vector3.Angle(hh.normal, Vector3.up):0.00}°"); }
    var todos = Object.FindObjectsByType<PipaVerse.Skateboard>(FindObjectsSortMode.None);
    var b = todos.Where(x => !x.Montado).OrderBy(x => (x.transform.position - p0).sqrMagnitude).FirstOrDefault();
    if (b == null) return "sem skate na cena";
    b.Estacionar(P + Vector3.up * 0.05f, PipaVerse.Tri.YawDe(D));
    j.Teleportar(P + Vector3.Cross(Vector3.up, D) * 0.6f); j.facing = PipaVerse.Tri.YawDe(D);
    t0 = EditorApplication.timeSinceStartup; tFase = 0; fase = 1;
    EditorApplication.update -= Tick; EditorApplication.update += Tick;
    InputSystem.onBeforeUpdate -= B; InputSystem.onBeforeUpdate += B;
    return "teste iniciado: " + log.ToString().Replace("\n", " | ").Replace("\"", "'");
  }
  static void B() {
    if (!Application.isPlaying) { InputSystem.onBeforeUpdate -= B; return; }
    if (InputState.currentUpdateType != InputUpdateType.Dynamic) return;
    var kb = Keyboard.current; if (kb == null) return;
    InputState.Change(kb, new KeyboardState(teclas), InputUpdateType.Dynamic);
    if (fase >= 99) InputSystem.onBeforeUpdate -= B;
  }
  static void Camera() {
    Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var f = typeof(PipaVerse.Jogo).GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance);
    var rig = f?.GetValue(jogo) as PipaVerse.CameraRig; if (rig == null) return;
    var d = PipaVerse.Tri.Frente((float)typeof(PipaVerse.Skate).GetField("yaw", BF).GetValue(sk));
    rig.yaw = Mathf.Atan2(d.x, -d.z);
  }
  static string Teclas() => teclas.Length == 0 ? "-" : string.Join("+", teclas.Select(k => k == Key.LeftShift ? "Shift" : k.ToString()));
  static void Inicia(int f, Key[] k, double t, string txt) { fase = f; teclas = k; tFase = t; pFase = j.transform.position; L($"{t:0.0}s (jogo {Time.time:0.0}s) {txt} pos={F(pFase)} v={sk.Velocidade:0.000}"); }
  static void Tick() {
    if (!EditorApplication.isPlaying) { Fim("saiu do Play"); return; }
    double t = EditorApplication.timeSinceStartup - t0; var p = j.transform.position;
    if (fase == 1 && t > 3.0) { bool ok = sk.AlternarMontar(true); L($"{t:0.0}s subir no skate -> {ok}"); if (!ok) { Fim("não subiu"); return; } fase = 2; tFase = t; Camera(); }
    if (fase == 2 && t > tFase + 1.5) { Inicia(10, new Key[0], t, "FASE P: em cima do skate, sem tecla, 20 s"); tLog = t; pLog = p; }
    if (fase >= 10 && fase < 99) {
      if (Cursor.lockState != CursorLockMode.Locked) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
      vMax = Mathf.Max(vMax, sk.Velocidade);
      if (t >= tLog + 0.5) {
        float vReal = H(p, pLog) / (float)(t - tLog); pLog = p; tLog = t;
        var n = (Vector3)typeof(PipaVerse.Skate).GetField("normalSolo", BF).GetValue(sk);
        string an = typeof(PipaVerse.Skate).GetField("anim", BF).GetValue(sk).ToString();
        csv.AppendLine(string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:0.0};{1};{2};{3:0.000};{4:0.000};{5:0.000};{6:0.000};{7:0.000};{8:0.000};{9:0.00};{10};{11}", t, fase, Teclas(), sk.Velocidade, vReal, H(p, pFase), p.x, p.y, p.z, Vector3.Angle(n, Vector3.up), an, sk.Ativo ? 1 : 0));
      }
      if (fase == 10 && !fotoA && t > tFase + 1) { fotoA = true; ScreenCapture.CaptureScreenshot(FOTOS + nome + "_P_inicio.png"); }
      if (fase == 10 && !fotoB && t > tFase + 19.5) { fotoB = true; ScreenCapture.CaptureScreenshot(FOTOS + nome + "_P_20s.png"); }
      if (fase == 10 && t > tFase + 20) { L($"{t:0.0}s fim P: deslocamento em 20 s = {H(p, pFase) * 1000f:0.0} mm (vertical {(p.y - pFase.y) * 1000f:0.0} mm) v={sk.Velocidade:0.000}"); Inicia(20, new[] { Key.W }, t, "FASE R: W 4 s"); }
      else if (fase == 20 && t > tFase + 4) { Inicia(21, new Key[0], t, "     soltou tudo (sem tecla) 45 s"); tParou = -1f; }
      else if (fase == 21) {
        if (tParou < 0f && Mathf.Abs(sk.Velocidade) < 0.001f) { tParou = (float)(t - tFase); L($"{t:0.0}s parou de vez (v=0) {tParou:0.0} s depois de soltar, {H(p, pFase):0.00} m rolando (tempo de jogo {Time.time:0.0}s)"); pLog = p; pFase = p; }
        if (t > tFase + 45) { L($"{t:0.0}s fim R (jogo {Time.time:0.0}s): v={sk.Velocidade:0.000}" + (tParou >= 0 ? $" — parado desde {tParou:0.0} s; depois de parar andou {H(p, pFase) * 1000f:0.0} mm" : " — NÃO PAROU")); Inicia(30, new[] { Key.W }, t, "FASE F: W 4 s"); }
      }
      else if (fase == 30 && t > tFase + 4) { Inicia(31, new[] { Key.S }, t, "     S seguro (freio) 6 s"); tParou = -1f; }
      else if (fase == 31) {
        if (tParou < 0f && Mathf.Abs(sk.Velocidade) < 0.001f) { tParou = (float)(t - tFase); L($"{t:0.0}s freou até parar em {tParou:0.00} s ({H(p, pFase):0.00} m)"); pFase = p; }
        if (t > tFase + 6) { L($"{t:0.0}s fim F: v={sk.Velocidade:0.000}" + (tParou >= 0 ? $" — com S seguro depois de parar andou {H(p, pFase) * 1000f:0.0} mm" : " — NÃO PAROU")); ScreenCapture.CaptureScreenshot(FOTOS + nome + "_F_freado.png"); Inicia(40, new[] { Key.W, Key.LeftShift }, t, "FASE S: W + Shift 13 s"); vMax = 0f; }
      }
      else if (fase == 40 && t > tFase + 13) { L($"{t:0.0}s fim S: v={sk.Velocidade:0.00} máxima={vMax:0.00} m/s"); ScreenCapture.CaptureScreenshot(FOTOS + nome + "_S_shift.png"); Inicia(41, new[] { Key.S }, t, "     S até parar"); }
      else if (fase == 41 && (Mathf.Abs(sk.Velocidade) < 0.001f || t > tFase + 8)) { L($"{t:0.0}s parado v={sk.Velocidade:0.000}"); fase = 99; teclas = new Key[0]; tFase = t; }
    }
    if (fase == 99 && t > tFase + 0.6) Fim("ok");
  }
  static void Fim(string porque) {
    EditorApplication.update -= Tick; teclas = new Key[0];
    L("fim: " + porque);
    System.IO.File.WriteAllText(DIR + nome + "_log.txt", log.ToString());
    System.IO.File.WriteAllText(DIR + nome + "_csv.csv", csv.ToString());
  }
}
