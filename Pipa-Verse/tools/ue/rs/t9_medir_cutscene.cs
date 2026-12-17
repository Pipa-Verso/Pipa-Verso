// 18/11/2026 (T9, música da Cutscene 1): em Play, já na cidade (db_entrar_cidade), mede o som no ouvinte (AudioListener.GetOutputData)
// 1) ANTES: 6 s só com os sons do jogo (é o que tocava por baixo da cutscene antes da mudança: nada abaixava o jogo);
// 2) toca a Cutscene 1 (Jogo.JogoNovoComCutscene, sem Prólogo depois) e mede a cada quadro: total no ouvinte, música, som do vídeo;
//    aos 9 s e aos 25 s silencia música+vídeo por 1,5 s para medir só o que sobra do jogo; fotos aos 3, 12, 22 e 33 s;
// 3) DEPOIS: 6 s após a música sair, o jogo voltou.
// Chamar de novo devolve o andamento; o resultado final vai para production/qa/evidence/pedidos_2026-11-18b/t9_medicao.txt
using System.Collections.Generic; using System.Linq; using System.Reflection; using System.Text; using UnityEditor; using UnityEngine;
public static class Script {
  static string fase = "parado"; static double t0; static readonly List<string> log = new List<string>();
  static readonly Dictionary<string, List<float>> amostras = new Dictionary<string, List<float>>();
  static readonly float[] buf = new float[2048]; static bool mudo; static int foto; static double fimMusica = -1;
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-18b/";
  static float Db(float rms) => 20f * Mathf.Log10(Mathf.Max(rms, 1e-6f));
  static float RmsOuvinte() { float s = 0; for (int c = 0; c < 2; c++) { AudioListener.GetOutputData(buf, c); for (int i = 0; i < buf.Length; i++) s += buf[i] * buf[i]; } return Mathf.Sqrt(s / (2 * buf.Length)); }
  static float RmsFonte(AudioSource a) { if (a == null || !a.isPlaying) return 0f; float s = 0; for (int c = 0; c < 2; c++) { a.GetOutputData(buf, c); for (int i = 0; i < buf.Length; i++) s += buf[i] * buf[i]; } return Mathf.Sqrt(s / (2 * buf.Length)); }
  static void Add(string k, float v) { if (!amostras.TryGetValue(k, out var l)) amostras[k] = l = new List<float>(); l.Add(v); }
  static string Media(string k) { if (!amostras.TryGetValue(k, out var l) || l.Count == 0) return "-"; float m = Mathf.Sqrt(l.Select(x => x * x).Average()); return $"{Db(m):F1} dBFS (rms {m:F4}, {l.Count} amostras)"; }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    // cada chamada do rs.sh compila um assembly novo (estáticos zerados): a medição ativa fica marcada no SessionState
    if (SessionState.GetBool("t9_ativo", false)) return System.IO.File.Exists(PASTA + "t9_andamento.txt") ? System.IO.File.ReadAllText(PASTA + "t9_andamento.txt") : "medindo";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo (rode db_entrar_cidade antes)";
    PipaVerse.Demo.EstadoDemo.SemGravar = true;
    System.IO.Directory.CreateDirectory(PASTA);
    log.Clear(); amostras.Clear(); fase = "antes"; t0 = EditorApplication.timeSinceStartup; foto = 0; fimMusica = -1;
    log.Add($"audioMasterMute={EditorUtility.audioMasterMute} AudioListener.volume={AudioListener.volume:F2}");
    SessionState.SetBool("t9_ativo", true);
    EditorApplication.update += Passo;
    return "medindo (antes: 6 s de sons do jogo)";
  }
  static void Passo() {
    if (!Application.isPlaying) { EditorApplication.update -= Passo; fase = "parado"; SessionState.SetBool("t9_ativo", false); return; }
    if (log.Count > 0 && (int)(EditorApplication.timeSinceStartup * 2) % 4 == 0) try { System.IO.File.WriteAllText(PASTA + "t9_andamento.txt", $"fase={fase} | " + string.Join(" | ", log.Skip(System.Math.Max(0, log.Count - 4)))); } catch { }
    double t = EditorApplication.timeSinceStartup - t0;
    float ouv = RmsOuvinte();
    if (fase == "antes") {
      if (t > 1.0) Add("antes_jogo", ouv);
      if (t >= 7.0) {
        var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
        var m = typeof(PipaVerse.Jogo).GetMethod("JogoNovoComCutscene", BindingFlags.Instance | BindingFlags.NonPublic);
        System.Action nada = () => { };
        m.Invoke(j, new object[] { nada });
        log.Add($"[{t:F1}] cutscene 1 iniciada"); fase = "cutscene"; t0 = EditorApplication.timeSinceStartup; return;
      }
      return;
    }
    var cut = GameObject.Find("Cutscene1");
    var mus = GameObject.Find("MusicaCutscene");
    var aMus = mus != null ? mus.GetComponent<AudioSource>() : null;
    var aVid = cut != null ? cut.GetComponent<AudioSource>() : null;
    if (fase == "cutscene") {
      if (cut == null && t > 3) { fase = "depois"; log.Add($"[{t:F1}] cutscene acabou"); t0 = EditorApplication.timeSinceStartup; return; }
      bool janelaMudo = (t >= 9 && t < 10.5) || (t >= 25 && t < 26.5);
      if (janelaMudo != mudo) { mudo = janelaMudo; if (aMus) aMus.mute = mudo; if (aVid) aVid.mute = mudo; log.Add($"[{t:F1}] música+vídeo mute={mudo}"); }
      float rm = RmsFonte(aMus), rv = RmsFonte(aVid);
      if (mudo && t - (t >= 25 ? 25 : 9) > 0.3) Add("durante_jogo_sozinho", ouv);
      else if (!mudo && t > 3 && t < 38) { Add("durante_total", ouv); Add("durante_musica", rm); Add("durante_video", rv); }
      if ((int)(t * 2) % 4 == 0 && log.Count < 200 && (int)(t * 10) % 20 == 0) log.Add($"[{t:F1}] ouvinte {Db(ouv):F1} música {Db(rm):F1} vídeo {Db(rv):F1} listenerVol {AudioListener.volume:F3}");
      double[] fotos = { 3, 12, 22, 33 };
      if (foto < fotos.Length && t >= fotos[foto]) { ScreenCapture.CaptureScreenshot(PASTA + $"t9_cutscene_{(int)fotos[foto]:00}s.png"); log.Add($"[{t:F1}] foto {fotos[foto]}s"); foto++; }
      return;
    }
    if (fase == "depois") {
      if (mus != null) { if (t > 20) { log.Add("música não saiu em 20 s!"); Fim(); } return; }
      if (fimMusica < 0) { fimMusica = t; log.Add($"[{t:F1}] música saiu, listenerVol {AudioListener.volume:F3}"); }
      if (t - fimMusica > 1.0) Add("depois_jogo", ouv);
      if (t - fimMusica > 7.0) { ScreenCapture.CaptureScreenshot(PASTA + "t9_depois.png"); Fim(); }
    }
  }
  static void Fim() {
    EditorApplication.update -= Passo; fase = "parado"; SessionState.SetBool("t9_ativo", false);
    var sb = new StringBuilder();
    sb.AppendLine("T9 — níveis no AudioListener (dBFS, RMS da saída final do jogo)");
    sb.AppendLine("ANTES (sons do jogo sozinhos = o que tocava por baixo da cutscene antigamente): " + Media("antes_jogo"));
    sb.AppendLine("DURANTE — total no ouvinte: " + Media("durante_total"));
    sb.AppendLine("DURANTE — música (fonte): " + Media("durante_musica"));
    sb.AppendLine("DURANTE — som do próprio vídeo (fonte): " + Media("durante_video"));
    sb.AppendLine("DURANTE — sons do jogo sozinhos (música e vídeo silenciados 1,5 s): " + Media("durante_jogo_sozinho"));
    sb.AppendLine("DEPOIS (jogo voltou): " + Media("depois_jogo") + $"  AudioListener.volume={AudioListener.volume:F3}");
    sb.AppendLine(); sb.AppendLine(string.Join("\n", log));
    System.IO.File.WriteAllText(PASTA + "t9_medicao.txt", sb.ToString());
    log.Add("FIM: " + PASTA + "t9_medicao.txt");
  }
}
