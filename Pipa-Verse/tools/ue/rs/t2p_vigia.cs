// 18/11/2026 (pedido T2, pipa: carregando / linhas grossas / jogabilidade travada): grava, a cada quadro por N s, o estado da pipa do
// jogador, a pose, o F/mouse de verdade (Input System), o tempo do quadro e os ms dos marcadores da pipa (ProfilerRecorder).
// ARG = "N nome" (grava em tools/pedidos_2026-11-18/t2_pipa_jogabilidade/medidas/<nome>.txt) | "ler nome".
using UnityEngine; using UnityEditor; using System.Reflection; using System.Text; using Unity.Profiling; using System.Collections.Generic;
public static class Script {
  const string ARG = "@ARG@"; const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  const string D = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-18/t2_pipa_jogabilidade/medidas/";
  static double fim, t0; static string arq; static StringBuilder log = new StringBuilder();
  static readonly string[] MARC = { "PV.PipaJogador", "PV.PosePipa", "PV.EmpinadoresFixo", "PV.Missao.Pipas", "PV.Missao.Combate", "PV.Camera", "PV.PassosFixos", "PV.Atalhos", "PV.JogadorAnimar", "PV.DemoQuadro", "PV.Hud", "Shader.CreateGPUProgram", "Loading.ReadObject", "GC.Collect", "Loading.AwakeFromLoad", "Shader.Parse" };
  static double[] maxi;
  static List<ProfilerRecorder> rec = new List<ProfilerRecorder>(); static double[] soma; static int quadros; static float somaDt, piorDt; static int lento;
  static double tF = -1, tVis = -1, tAlto = -1; static bool fAntes;
  // tranco: velocidade VISTA da pipa (malha) quadro a quadro; com passos fixos sem suavizar ela alterna 1 e 2 passos por quadro
  static Vector3 visAnt, fisAnt; static bool temVisAnt; static List<float> velVis = new List<float>(), velFis = new List<float>();
  public static string Run() {
    var a = ARG.Split(' ');
    if (a[0] == "ler") return System.IO.File.Exists(D + a[1] + ".txt") ? System.IO.File.ReadAllText(D + a[1] + ".txt") : "sem log";
    System.IO.Directory.CreateDirectory(D); arq = D + a[1] + ".txt";
    foreach (var r in rec) r.Dispose(); rec.Clear();
    foreach (var m in MARC) rec.Add(ProfilerRecorder.StartNew(m.StartsWith("Loading") ? ProfilerCategory.Loading : m.StartsWith("Shader") ? ProfilerCategory.Render : m.StartsWith("GC") ? ProfilerCategory.Memory : ProfilerCategory.Scripts, m, 1));
    soma = new double[MARC.Length]; maxi = new double[MARC.Length]; temVisAnt = false; velVis.Clear(); velFis.Clear(); quadros = 0; somaDt = 0; piorDt = 0; lento = 0; tF = tVis = tAlto = -1; fAntes = false;
    log.Clear(); t0 = EditorApplication.timeSinceStartup; fim = t0 + float.Parse(a[0], System.Globalization.CultureInfo.InvariantCulture);
    log.AppendLine($"{System.DateTime.Now:dd/MM HH:mm:ss} vigia {a[0]} s | tela {Screen.width}x{Screen.height}");
    EditorApplication.update -= Q; EditorApplication.update += Q;
    apertarF = a.Length > 2 && a[2] == "F";
    if (apertarF) { UnityEngine.InputSystem.InputSystem.onBeforeUpdate -= B; UnityEngine.InputSystem.InputSystem.onBeforeUpdate += B; }
    return "vigiando " + ARG;
  }
  static int ultQuadro = -1; static string ult = ""; static bool apertarF;
  // aperta o F de verdade (Input System, no passo do jogo) de 0,5 s a 0,65 s depois do início; tF = o 1º quadro com o F apertado
  static void B() {
    var kb = UnityEngine.InputSystem.Keyboard.current; if (kb == null) return;
    double t = EditorApplication.timeSinceStartup - t0;
    if (!Application.isPlaying) { UnityEngine.InputSystem.InputSystem.onBeforeUpdate -= B; return; }
    if (t > 0.65) { if (UnityEngine.InputSystem.LowLevel.InputState.currentUpdateType != UnityEngine.InputSystem.LowLevel.InputUpdateType.Dynamic) return; UnityEngine.InputSystem.InputSystem.onBeforeUpdate -= B; UnityEngine.InputSystem.LowLevel.InputState.Change(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState(), UnityEngine.InputSystem.LowLevel.InputUpdateType.Dynamic); return; }
    if (t < 0.5 || UnityEngine.InputSystem.LowLevel.InputState.currentUpdateType != UnityEngine.InputSystem.LowLevel.InputUpdateType.Dynamic) return;
    if (tF < 0) tF = t;
    UnityEngine.InputSystem.LowLevel.InputState.Change(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.F), UnityEngine.InputSystem.LowLevel.InputUpdateType.Dynamic);
  }
  static void Q() {
    bool acabou = !Application.isPlaying || EditorApplication.timeSinceStartup >= fim;
    if (acabou) { EditorApplication.update -= Q; Fechar(); return; }
    if (Time.frameCount == ultQuadro) return; ultQuadro = Time.frameCount;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return;
    var t = typeof(PipaVerse.Jogo);
    var pj = (PipaVerse.Pipa)t.GetField("pipa", F).GetValue(j); var jog = (PipaVerse.Jogador)t.GetField("jogador", F).GetValue(j);
    bool emp = (bool)t.GetField("empinando", F).GetValue(j);
    var km = (Transform)typeof(PipaVerse.Pipa).GetField("kiteMesh", F).GetValue(pj);
    bool vis = false; if (km != null && km.gameObject.activeInHierarchy) foreach (var r in km.GetComponentsInChildren<Renderer>()) if (r.enabled && r.isVisible) { vis = true; break; }
    var kb = UnityEngine.InputSystem.Keyboard.current; bool f = kb != null && kb.fKey.isPressed;
    double agora = EditorApplication.timeSinceStartup - t0;
    if (f && !fAntes && tF < 0) tF = agora; fAntes = f;
    var mao = jog.PosicaoMao(); float alt = pj.position.y - mao.y;
    if (tF >= 0 && tVis < 0 && vis && pj.Active) tVis = agora;
    if (tF >= 0 && tAlto < 0 && pj.Active && alt > 10f) tAlto = agora;
    float dt = Time.unscaledDeltaTime;
    if (km != null && pj.Active) { var pv = km.position; if (temVisAnt && dt > 0f) { velVis.Add((pv - visAnt).magnitude / Time.deltaTime); velFis.Add((pj.position - fisAnt).magnitude / Time.deltaTime); } visAnt = pv; fisAnt = pj.position; temVisAnt = true; } else temVisAnt = false; somaDt += dt; piorDt = Mathf.Max(piorDt, dt); if (dt > 0.05f) lento++; quadros++;
    for (int i = 0; i < rec.Count; i++) { double v = rec[i].Valid ? rec[i].LastValue : 0; soma[i] += v; if (v > maxi[i]) maxi[i] = v; }
    if (dt > 0.5f) log.AppendLine($"   QUADRO LONGO {1000f * dt:F0} ms em q{Time.frameCount}");
    string s = $"F={(f ? 1 : 0)} emp={emp} pipa={pj.state} vis={vis} chao={jog.grounded} pose={jog.PoseClipe ?? "-"} linha={pj.lineLength:F1}";
    if (s != ult) { log.AppendLine($"{agora,6:F2}s q{Time.frameCount} {s} alt={alt:F1} m"); ult = s; }
  }
  static void Fechar() {
    var sb = new StringBuilder(log.ToString());
    sb.AppendLine($"--- {quadros} quadros: fps médio {(quadros > 0 ? quadros / somaDt : 0):F1}, quadro médio {(quadros > 0 ? 1000f * somaDt / quadros : 0):F1} ms, pior {1000f * piorDt:F0} ms, >50 ms: {lento}");
    for (int i = 0; i < MARC.Length; i++) sb.AppendLine($"    {MARC[i],-24} {(quadros > 0 ? soma[i] / quadros / 1e6 : 0):F3} ms/quadro (máx {maxi[i] / 1e6:F1} ms)");
    string Tranco(List<float> L, string nome) {
      float m = 0; foreach (var v in L) m += v; m /= L.Count; float s2 = 0, saltos = 0;
      foreach (var v in L) s2 += (v - m) * (v - m);
      for (int i = 1; i < L.Count; i++) saltos += Mathf.Abs(L[i] - L[i - 1]);
      return $"{nome}: velocidade média {m:F2} m/s, desvio {Mathf.Sqrt(s2 / L.Count):F2} (tranco {(m > 0.01f ? Mathf.Sqrt(s2 / L.Count) / m : 0):P0}), salto médio quadro a quadro {saltos / (L.Count - 1):F2} m/s ({(m > 0.01f ? saltos / (L.Count - 1) / m : 0):P0} da velocidade), {L.Count} quadros";
    }
    if (velFis.Count > 10) { sb.AppendLine(Tranco(velFis, "pipa nos passos fixos (como era mostrada antes)")); sb.AppendLine(Tranco(velVis, "pipa MOSTRADA agora")); }
    if (false) {
      float m = 0; foreach (var v in velVis) m += v; m /= velVis.Count; float s2 = 0; float saltos = 0;
      foreach (var v in velVis) s2 += (v - m) * (v - m);
      for (int i = 1; i < velVis.Count; i++) saltos += Mathf.Abs(velVis[i] - velVis[i - 1]);
      sb.AppendLine($"pipa vista: velocidade média {m:F2} m/s, desvio {Mathf.Sqrt(s2 / velVis.Count):F2} m/s (tranco = desvio/média {(m > 0.01f ? Mathf.Sqrt(s2 / velVis.Count) / m : 0):P0}), salto médio quadro a quadro {saltos / (velVis.Count - 1):F2} m/s, {velVis.Count} quadros");
    }
    sb.AppendLine(tF < 0 ? "F não apertado" : $"F apertado em {tF:F2}s; pipa à vista {(tVis < 0 ? "NUNCA" : $"{1000 * (tVis - tF):F0} ms")}; pipa 10 m acima da mão {(tAlto < 0 ? "NUNCA" : $"{(tAlto - tF):F2} s")}");
    System.IO.File.WriteAllText(arq, sb.ToString());
    foreach (var r in rec) r.Dispose(); rec.Clear();
  }
}
