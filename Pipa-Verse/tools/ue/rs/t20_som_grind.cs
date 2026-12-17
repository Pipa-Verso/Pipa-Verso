// 19/11/2026 (T20): prova do som do GRIND no flatbar da pista da Vila (mesma montagem do teste_skate_grinds de 19/10: no ar 6 cm
// acima do começo do trilho, 4 m/s, grind_50_50 armado → o próprio TentarGrind encaixa). Grava a saída do AudioListener e mede a
// batida de entrada e o laço do grind. Saída: production/qa/evidence/pedidos_2026-11-19/t20_grind.wav + t20_grind_resumo.txt + foto.
using UnityEngine; using System.Collections; using System.Reflection; using System.Text; using System.Collections.Generic; using PipaVerse.Audio;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
  const string EVID = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-19/";
  static readonly List<float> gl = new List<float>(), gr = new List<float>(); static readonly float[] bl = new float[8192], br = new float[8192];
  static long ultimo; static int sr;
  static void Gravar() {
    long agora = (long)System.Math.Round(AudioSettings.dspTime * sr); long n = agora - ultimo; ultimo = agora; if (n <= 0) return; if (n > bl.Length) n = bl.Length;
    AudioListener.GetOutputData(bl, 0); AudioListener.GetOutputData(br, 1); for (int i = bl.Length - (int)n; i < bl.Length; i++) { gl.Add(bl[i]); gr.Add(br[i]); }
  }
  static float Rms(int a, int b) { a = Mathf.Clamp(a, 0, gl.Count); b = Mathf.Clamp(b, 0, gl.Count); if (b <= a) return 0; double s = 0; for (int i = a; i < b; i++) s += gl[i] * gl[i] + gr[i] * gr[i]; return (float)System.Math.Sqrt(s / (2.0 * (b - a))); }
  static float Pico(int a, int b) { a = Mathf.Clamp(a, 0, gl.Count); b = Mathf.Clamp(b, 0, gl.Count); float m = 0; for (int i = a; i < b; i++) m = Mathf.Max(m, Mathf.Abs(gl[i]), Mathf.Abs(gr[i])); return m; }
  static float Db(float r) => 20f * Mathf.Log10(Mathf.Max(r, 1e-6f));
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem Jogo";
    if (GameObject.Find("Lojas_Rodas/PF_pista_skate_vila/Grind/Grind_rail_flatbar") == null) return "sem trilho";
    jogo.StartCoroutine(Prova(jogo)); return "prova do grind iniciada";
  }
  static IEnumerator Prova(PipaVerse.Jogo jogo) {
    var rel = new StringBuilder(); rel.AppendLine($"T20 som do GRIND {System.DateTime.Now:HH:mm:ss}");
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var sk = j.GetComponent<PipaVerse.Skate>();
    var meu = (PipaVerse.Skateboard)typeof(PipaVerse.Jogo).GetField("meuSkate", F).GetValue(jogo);
    var T = typeof(PipaVerse.Skate);
    void Set(string n, object v) => T.GetField(n, F).SetValue(sk, v);
    var trilho = GameObject.Find("Lojas_Rodas/PF_pista_skate_vila/Grind/Grind_rail_flatbar").transform;
    var bc = trilho.GetComponent<BoxCollider>(); var c0 = trilho.TransformPoint(bc.center); var meio = trilho.forward * (bc.size.z * trilho.lossyScale.z * 0.5f);
    Vector3 A = c0 - meio, B = c0 + meio, dir = (B - A).normalized, lado = Vector3.Cross(Vector3.up, dir).normalized;
    var vagaAntes = PipaVerse.Skate.ManobraNaVaga; PipaVerse.Skate.ManobraNaVaga = i => "grind_50_50";
    int g0 = SomSkate.Grinds;
    if (sk.Ativo) sk.Desmontar(); yield return null;
    var p = A - lado * 0.8f; meu.Estacionar(p, PipaVerse.Tri.YawDe(dir)); j.Teleportar(p + lado * 0.6f); yield return new WaitForSeconds(0.5f);
    sk.AlternarMontar(true); yield return new WaitForSeconds(1.0f);
    sr = AudioSettings.outputSampleRate; gl.Clear(); gr.Clear(); ultimo = (long)System.Math.Round(AudioSettings.dspTime * sr);
    float t0 = Time.time; while (Time.time - t0 < 1.0f) { yield return null; Gravar(); }
    int aFundoFim = gl.Count;
    Set("yaw", PipaVerse.Tri.YawDe(dir)); Set("v", 4f); Set("vy", -0.3f); Set("noAr", true); Set("grindArmado", "grind_50_50"); Set("tArmado", 0f);
    T.GetMethod("MoverJogador", F).Invoke(sk, new object[] { A + dir * 0.6f + Vector3.up * (meu.AlturaShape + 0.06f) });
    int aEntra = -1, aSai = -1; bool foto = false; t0 = Time.time;
    while (Time.time - t0 < 4f) {
      yield return null; Gravar();
      if (sk.Grindando && aEntra < 0) aEntra = gl.Count;
      if (sk.Grindando && !foto && aEntra >= 0 && gl.Count - aEntra > sr / 2) { foto = true; ScreenCapture.CaptureScreenshot(EVID + "t20_grind.png"); }
      if (!sk.Grindando && aEntra >= 0 && aSai < 0) aSai = gl.Count;
    }
    PipaVerse.Skate.ManobraNaVaga = vagaAntes;
    float fundo = Rms(0, aFundoFim);
    rel.AppendLine($"grinds contados pelo SomSkate: {SomSkate.Grinds - g0} | {SomSkate.Estado()}");
    rel.AppendLine($"fundo (montado parado ao lado da pista): RMS {Db(fundo):0.0} dBFS");
    if (aEntra >= 0) {
      int w = sr / 20; float m50 = 0f; for (int a = aEntra - w; a < aEntra + sr / 4; a += w / 4) m50 = Mathf.Max(m50, Rms(a, a + w));
      rel.AppendLine($"batida de entrada: pico {Db(Pico(aEntra - w, aEntra + sr / 4)):0.0} dBFS, maior RMS 50 ms {Db(m50):0.0}");
      int fimG = aSai > 0 ? aSai : gl.Count; float lg = Rms(aEntra + sr / 4, fimG);
      rel.AppendLine($"laço do grind ({(fimG - aEntra) / (float)sr:0.00} s no trilho): RMS {Db(lg):0.0} dBFS (só o grind ≈ {Db(Mathf.Sqrt(Mathf.Max(0, lg * lg - fundo * fundo))):0.0}), pico {Db(Pico(aEntra + sr / 4, fimG)):0.0}");
    } else rel.AppendLine("NÃO ENCAIXOU no trilho");
    rel.AppendLine($"Limitador: picoEntrada {Db(LimitadorSaida.PicoEntrada):0.0} dBFS, redução máx {LimitadorSaida.ReducaoMaxDb:0.0} dB");
    if (sk.Ativo) sk.AlternarMontar(false);
    int n = gl.Count;
    using (var f = new System.IO.BinaryWriter(System.IO.File.Create(EVID + "t20_grind.wav"))) {
      f.Write(Encoding.ASCII.GetBytes("RIFF")); f.Write(36 + n * 4); f.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); f.Write(16); f.Write((short)1); f.Write((short)2); f.Write(sr); f.Write(sr * 4); f.Write((short)4); f.Write((short)16);
      f.Write(Encoding.ASCII.GetBytes("data")); f.Write(n * 4);
      for (int i = 0; i < n; i++) { f.Write((short)Mathf.Clamp(gl[i] * 32767f, -32768f, 32767f)); f.Write((short)Mathf.Clamp(gr[i] * 32767f, -32768f, 32767f)); }
    }
    System.IO.File.WriteAllText(EVID + "t20_grind_resumo.txt", rel.ToString());
  }
}
