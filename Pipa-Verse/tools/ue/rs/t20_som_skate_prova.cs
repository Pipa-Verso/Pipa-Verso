// 19/11/2026 (T20, Eduardo: "O skate não faz barulho dele andando, quando eu pulo ele não faz barulho do pulo"). Prova em Play,
// na cidade por setores, com TECLAS DE VERDADE (Input System, como o t19_teste_shift): acha uma reta plana e livre, sobe no
// skate e grava a SAÍDA do AudioListener (AudioListener.GetOutputData, amostras novas pelo dspTime) enquanto:
//   P parado 3 s (montado, sem tecla)        → fundo da cidade
//   D W 1,0 s e solta, desliza devagar 3,5 s → rolagem devagar (+ remadas)
//   R W+Shift 7 s e solta, desliza 2 s       → rolagem rápida (+ remadas fortes)
//   O Espaço (ollie) 3× com 1,6 s entre eles → pop e aterrissagem
// Log a cada 0,1 s: v, RMS 100 ms (dBFS), volume/tom do laço; eventos (remada/pop/pouso) com o pico e o maior RMS 50 ms nos
// 250 ms seguintes. ARG = rótulo (ex.: "depois"). ARG "sem" = mesmo roteiro com o SomSkate MUDO (a referência "antes").
// Saída: production/qa/evidence/pedidos_2026-11-19/t20_<rotulo>.wav, t20_<rotulo>_resumo.txt, t20_<rotulo>.csv, fotos t20_<rotulo>_*.png
using UnityEngine; using UnityEditor; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel; using System.Linq;
using System.Collections.Generic; using System.Text; using PipaVerse; using PipaVerse.Audio;
public static class Script {
  const string ARG = "@ARG@";
  const string EVID = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-19/";
  const float L_MIN = 140f;
  static string nome; static int fase; static double t0, tFase, tLog; static StringBuilder log = new StringBuilder(), csv = new StringBuilder();
  static Key[] teclas = new Key[0]; static Skate sk; static Jogador j; static bool mudo, solo; static readonly List<AudioSource> calados = new List<AudioSource>(); static int ollies;
  static readonly List<float> gl = new List<float>(), gr = new List<float>();
  static readonly float[] bl = new float[8192], br = new float[8192];
  static long ultimo; static int sr, lacunas, popsAnt, pousosAnt, remAnt;
  static readonly List<(string tipo, int amostra, float info)> eventos = new List<(string, int, float)>();
  static readonly List<(string fase, float v, int a0, int a1, bool rem)> janelas = new List<(string, float, int, int, bool)>();
  static int aJan; static string faseNome = "-";
  static void L(string s) { log.AppendLine(s); }

  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    nome = ARG; mudo = ARG == "sem"; solo = ARG == "solo"; calados.Clear();
    System.IO.Directory.CreateDirectory(EVID);
    log.Clear(); csv.Clear(); gl.Clear(); gr.Clear(); eventos.Clear(); janelas.Clear(); fase = 0; ollies = 0; lacunas = 0; popsAnt = SomSkate.Pops; pousosAnt = SomSkate.Pousos; remAnt = SomSkate.Remadas;
    csv.AppendLine("t;fase;teclas;v;rms100_db;rolar_vol;rolar_tom;noAr;remando");
    Application.runInBackground = true; EditorApplication.isPaused = false;
    j = Object.FindFirstObjectByType<Jogador>(); if (j == null) return "sem Jogador";
    sk = j.GetComponent<Skate>(); if (sk == null) return "sem Skate";
    if (SomSkate.Instancia == null) return "sem SomSkate (não compilou/subiu?)";
    foreach (var s in SomSkate.Instancia.GetComponentsInChildren<AudioSource>(true)) s.mute = mudo;
    // "solo": cala todas as outras fontes (cidade, carros, vozes) → o nível medido é SÓ o skate, como chega no ouvinte
    if (solo) foreach (var s in Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
      if (!s.transform.IsChildOf(SomSkate.Instancia.transform) && !s.mute) { s.mute = true; calados.Add(s); }
    if (sk.Ativo) sk.AlternarMontar(false);
    var p0 = j.transform.position; Vector3 melhorP = Vector3.zero, melhorD = Vector3.zero; float melhorL = 0f, melhorDist = 1e9f;
    for (int gx = -12; gx <= 12; gx++) for (int gz = -12; gz <= 12; gz++) {
      var q = p0 + new Vector3(gx * 10f, 0f, gz * 10f);
      if (!Chao(q, p0.y, out float y0)) continue; q.y = y0;
      for (int k = 0; k < 16; k++) {
        var d = Quaternion.Euler(0f, k * 22.5f, 0f) * Vector3.forward;
        float l = Livre(q, d, y0); float dist = new Vector2(gx, gz).magnitude * 10f;
        if (l >= L_MIN ? (melhorL < L_MIN || dist < melhorDist) : (melhorL < L_MIN && l > melhorL)) { melhorL = l; melhorP = q; melhorD = d; melhorDist = dist; }
      }
    }
    if (melhorL < 80f) return "sem reta livre (maior " + melhorL.ToString("0") + " m)";
    L($"T20 som do skate — rótulo '{nome}' (SomSkate {(mudo ? "MUDO = referência sem som de skate" : solo ? "SOLO = só o skate, as outras fontes caladas" : "ligado")}) {System.DateTime.Now:HH:mm:ss}");
    L($"reta: início {melhorP:F1} direção {melhorD:F2} livre {melhorL:0} m");
    var b = Object.FindObjectsByType<Skateboard>(FindObjectsSortMode.None).Where(x => !x.Montado).OrderBy(x => (x.transform.position - p0).sqrMagnitude).FirstOrDefault();
    if (b == null) return "sem skate na cena";
    b.Estacionar(melhorP + Vector3.up * 0.05f, Tri.YawDe(melhorD));
    j.Teleportar(melhorP + Vector3.Cross(Vector3.up, melhorD) * 0.6f); j.facing = Tri.YawDe(melhorD);
    sr = AudioSettings.outputSampleRate;
    t0 = EditorApplication.timeSinceStartup; tFase = 0; fase = 1;
    EditorApplication.update -= Tick; EditorApplication.update += Tick;
    InputSystem.onBeforeUpdate -= B; InputSystem.onBeforeUpdate += B;
    return "prova iniciada: " + log.ToString().Replace("\n", " | ").Replace("\"", "'");
  }
  static bool Chao(Vector3 p, float yRef, out float y) {
    y = 0f;
    if (!Physics.Raycast(p + Vector3.up * 4f, Vector3.down, out var h, 10f, ~0, QueryTriggerInteraction.Ignore)) return false;
    y = h.point.y; return Mathf.Abs(y - yRef) < 6f && h.normal.y > 0.995f;
  }
  static float Livre(Vector3 q, Vector3 d, float y0) {
    if (Physics.SphereCast(q + Vector3.up * 0.9f, 0.5f, d, out var hit, 200f, ~0, QueryTriggerInteraction.Ignore)) { if (hit.distance < 20f) return 0f; }
    float lim = hit.collider != null ? hit.distance - 5f : 200f, yAnt = y0;
    for (float s = 2f; s <= lim; s += 2f) {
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
    if (fase >= 99) InputSystem.onBeforeUpdate -= B;
  }
  static string Teclas() => teclas.Length == 0 ? "-" : string.Join("+", teclas.Select(k => k == Key.LeftShift ? "Shift" : k.ToString()));
  static void Gravar() {
    double dsp = AudioSettings.dspTime; long agora = (long)System.Math.Round(dsp * sr); long novos = agora - ultimo; ultimo = agora;
    if (novos <= 0) return;
    if (novos > bl.Length) { lacunas++; novos = bl.Length; }
    AudioListener.GetOutputData(bl, 0); AudioListener.GetOutputData(br, 1);
    for (int i = bl.Length - (int)novos; i < bl.Length; i++) { gl.Add(bl[i]); gr.Add(br[i]); }
  }
  static float Rms(int a0, int a1) { a0 = Mathf.Clamp(a0, 0, gl.Count); a1 = Mathf.Clamp(a1, 0, gl.Count); if (a1 <= a0) return 0f; double s = 0; for (int i = a0; i < a1; i++) s += gl[i] * gl[i] + gr[i] * gr[i]; return (float)System.Math.Sqrt(s / (2.0 * (a1 - a0))); }
  static float Pico(int a0, int a1) { a0 = Mathf.Clamp(a0, 0, gl.Count); a1 = Mathf.Clamp(a1, 0, gl.Count); float m = 0f; for (int i = a0; i < a1; i++) m = Mathf.Max(m, Mathf.Abs(gl[i]), Mathf.Abs(gr[i])); return m; }
  static float Db(float r) => 20f * Mathf.Log10(Mathf.Max(r, 1e-6f));
  static void Foto(string q) { ScreenCapture.CaptureScreenshot($"{EVID}t20_{nome}_{q}.png"); }

  static void Tick() {
    if (!EditorApplication.isPlaying) { Fim("saiu do Play"); return; }
    double t = EditorApplication.timeSinceStartup - t0;
    if (fase >= 2) Gravar();
    // eventos do SomSkate (contadores) → posição na gravação
    if (SomSkate.Pops > popsAnt) eventos.Add(("pop", gl.Count, sk.Velocidade));
    if (SomSkate.Pousos > pousosAnt) eventos.Add(("pouso", gl.Count, SomSkate.UltimoPousoVy));
    if (SomSkate.Remadas > remAnt) eventos.Add(("remada", gl.Count, sk.RemadaForte));
    popsAnt = SomSkate.Pops; pousosAnt = SomSkate.Pousos; remAnt = SomSkate.Remadas;
    if (fase >= 2 && t >= tLog + 0.1 && gl.Count > 0) {
      tLog = t; int a1 = gl.Count, a0 = Mathf.Max(0, a1 - sr / 10);
      var ro = SomSkate.Instancia != null ? SomSkate.Instancia.transform.Find("skate_rolar")?.GetComponent<AudioSource>() : null;
      csv.AppendLine(string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:0.00};{1};{2};{3:0.00};{4:0.0};{5:0.000};{6:0.00};{7};{8}", t, faseNome, Teclas(), sk.Velocidade, Db(Rms(a0, a1)), ro != null ? ro.volume : 0f, ro != null ? ro.pitch : 0f, sk.NoAr ? 1 : 0, sk.Remando ? 1 : 0));
      janelas.Add((faseNome, Mathf.Abs(sk.Velocidade), aJan, a1, sk.Remando || sk.NoAr)); aJan = a1;
    }
    if (fase == 1 && t > 0.8) { bool ok = sk.AlternarMontar(true); L($"{t:0.0}s subir no skate -> {ok}"); if (!ok) { Fim("não subiu"); return; } fase = 2; tFase = t; ultimo = (long)System.Math.Round(AudioSettings.dspTime * sr); aJan = 0; faseNome = "P"; }
    else if (fase == 2 && t > tFase + 3.0) { Foto("parado"); teclas = new[] { Key.W }; faseNome = "D"; fase = 3; tFase = t; L($"{t:0.0}s D: W 1,0 s"); }
    else if (fase == 3 && t > tFase + 1.0) { teclas = new Key[0]; fase = 4; tFase = t; L($"{t:0.0}s D: solta, desliza (v={sk.Velocidade:0.0})"); }
    else if (fase == 4 && t > tFase + 3.5) { Foto("devagar"); teclas = new[] { Key.W, Key.LeftShift }; faseNome = "R"; fase = 5; tFase = t; L($"{t:0.0}s R: W+Shift 7 s (v={sk.Velocidade:0.0})"); }
    else if (fase == 5 && t > tFase + 7.0) { teclas = new Key[0]; fase = 6; tFase = t; L($"{t:0.0}s R: solta, desliza (v={sk.Velocidade:0.0})"); }
    else if (fase == 6 && t > tFase + 2.0) { Foto("rapido"); faseNome = "O"; fase = 7; tFase = t; L($"{t:0.0}s O: ollies (v={sk.Velocidade:0.0})"); }
    else if (fase == 7) {
      // W+Shift entre os ollies para não parar; Espaço 0,15 s a cada 1,6 s
      double u = t - tFase; int n = (int)(u / 1.6); double r = u - n * 1.6;
      if (n >= 3) { teclas = new Key[0]; fase = 8; tFase = t; L($"{t:0.0}s fim dos ollies"); }
      else if (r < 0.15) { if (teclas.Length != 1 || teclas[0] != Key.Space) { teclas = new[] { Key.Space }; ollies++; L($"{t:0.0}s Espaço (ollie {ollies}, v={sk.Velocidade:0.0})"); } }
      else { teclas = new[] { Key.W }; if (r > 0.35 && r < 0.45 && sk.NoAr) Foto("ollie" + (n + 1)); }
    }
    else if (fase == 8 && t > tFase + 1.5) Fim("ok");
  }

  static void Fim(string porque) {
    EditorApplication.update -= Tick; teclas = new Key[0]; fase = 99;
    if (sk != null && sk.Ativo) sk.AlternarMontar(false);
    if (SomSkate.Instancia != null) foreach (var s in SomSkate.Instancia.GetComponentsInChildren<AudioSource>(true)) s.mute = false;
    foreach (var s in calados) if (s != null) s.mute = false; calados.Clear();
    L("fim: " + porque + $" | {SomSkate.Estado()} | lacunas na gravação: {lacunas} | {gl.Count / (float)Mathf.Max(sr, 1):0.0} s gravados a {sr} Hz");
    // ---- resumo por fase (sem os quadros de remada/ar, para medir só a rolagem)
    var sb = new StringBuilder();
    sb.AppendLine("Nível no AudioListener (saída final do jogo, dBFS; 0 dBFS = máximo):");
    float fundo = Rms(janelas.Where(x => x.fase == "P").Select(x => x.a0).DefaultIfEmpty(0).Min(), janelas.Where(x => x.fase == "P").Select(x => x.a1).DefaultIfEmpty(0).Max());
    sb.AppendLine($"  parado montado (fundo da cidade): RMS {Db(fundo):0.0}");
    void Faixa(string rot, System.Func<(string fase, float v, int a0, int a1, bool rem), bool> f) {
      var js = janelas.Where(f).ToList(); if (js.Count == 0) { sb.AppendLine($"  {rot}: sem janelas"); return; }
      double s = 0; int n = 0; float pk = 0f;
      foreach (var x in js) { float r = Rms(x.a0, x.a1); s += r * r * (x.a1 - x.a0); n += x.a1 - x.a0; pk = Mathf.Max(pk, Pico(x.a0, x.a1)); }
      float tot = (float)System.Math.Sqrt(s / Mathf.Max(n, 1)); float skt = Mathf.Sqrt(Mathf.Max(0f, tot * tot - fundo * fundo));
      sb.AppendLine($"  {rot}: RMS {Db(tot):0.0} (só o skate ≈ {(skt > 0 ? Db(skt).ToString("0.0") : "< fundo")}) pico {Db(pk):0.0} | {js.Count} janelas, v média {js.Average(x => x.v):0.0} m/s");
    }
    Faixa("rolando devagar (1,5–3,5 m/s, sem remada)", x => !x.rem && x.v >= 1.5f && x.v <= 3.5f);
    Faixa("rolando médio (3,5–6 m/s, sem remada)", x => !x.rem && x.v > 3.5f && x.v <= 6f);
    Faixa("rolando rápido (> 6 m/s, sem remada)", x => !x.rem && x.v > 6f);
    sb.AppendLine("Eventos (pico e maior RMS de 50 ms nos 250 ms depois do evento):");
    int w = sr / 20, d = sr / 4;
    foreach (var e in eventos) {
      float m50 = 0f; for (int a = e.amostra - sr / 20; a < e.amostra + d; a += w / 4) m50 = Mathf.Max(m50, Rms(a, a + w));
      string extra = e.tipo == "pouso" ? $" queda {e.info:0.0} m/s vol {SomSkate.UltimoPousoVol:0.00}" : e.tipo == "remada" ? $" forte {e.info:0.00}" : $" v {e.info:0.0} m/s";
      sb.AppendLine($"  {e.amostra / (float)sr,6:0.00}s {e.tipo,-6} pico {Db(Pico(e.amostra - sr / 20, e.amostra + d)):0.0} RMS50 {Db(m50):0.0}{extra}");
    }
    sb.AppendLine($"Limitador da saída: picoEntrada {Db(LimitadorSaida.PicoEntrada):0.0} dBFS, redução máx {LimitadorSaida.ReducaoMaxDb:0.0} dB");
    L(sb.ToString());
    SalvarWav($"{EVID}t20_{nome}.wav");
    System.IO.File.WriteAllText($"{EVID}t20_{nome}_resumo.txt", log.ToString());
    System.IO.File.WriteAllText($"{EVID}t20_{nome}.csv", csv.ToString());
  }
  static void SalvarWav(string arq) {
    int n = gl.Count;
    using (var f = new System.IO.BinaryWriter(System.IO.File.Create(arq))) {
      f.Write(Encoding.ASCII.GetBytes("RIFF")); f.Write(36 + n * 4); f.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
      f.Write(16); f.Write((short)1); f.Write((short)2); f.Write(sr); f.Write(sr * 4); f.Write((short)4); f.Write((short)16);
      f.Write(Encoding.ASCII.GetBytes("data")); f.Write(n * 4);
      for (int i = 0; i < n; i++) { f.Write((short)Mathf.Clamp(gl[i] * 32767f, -32768f, 32767f)); f.Write((short)Mathf.Clamp(gr[i] * 32767f, -32768f, 32767f)); }
    }
  }
}
