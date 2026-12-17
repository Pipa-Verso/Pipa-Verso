// 18/11/2026 (T13, som dos carros passando): em Play, já na cidade (db_entrar_cidade + db_modo_livre), grava o AudioListener com
// carros do trânsito passando perto do jogador, ANTES (SomVeiculos.Ativo=false → motor antigo do SonsCidade) e DEPOIS (SomVeiculos).
// Para cada passagem: escolhe um carro andando (> 7 m/s) perto, põe o jogador na beira da faixa 55 m à frente dele, câmera olhando
// o carro, grava até ele passar e sumir (ou 16 s); depois grava 3 s com os motores mudos (fundo do lugar).
// Passagem: só o motor do carro-alvo fica ligado (os outros mudos) = nível × distância daquele carro; fundo: todos mudos 3 s;
// natural: todos ligados 4 s (presença no trânsito de verdade).
// Ordem: antes, depois, antes, depois, depois (ARG opcional: número de passagens). Chamar de novo devolve o andamento.
// Saída: production/qa/evidence/pedidos_2026-11-18b/t13_<passo>.wav, t13_log.csv (t, rms janela, distância e velocidade do carro
// escolhido, volume da fonte), t13_resumo.txt, fotos t13_<passo>.png.
using System.Collections.Generic; using System.Linq; using System.Reflection; using System.Text; using UnityEditor; using UnityEngine;
using PipaVerse; using PipaVerse.Audio;
public static class Script {
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-18b/";
  const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  static string fase = "parado"; static double t0, tFase; static int passo; static string[] ordem;
  static readonly List<string> log = new List<string>(); static readonly StringBuilder csv = new StringBuilder();
  static readonly float[] bl = new float[8192], br = new float[8192];
  static readonly List<float> gravL = new List<float>(), gravR = new List<float>();
  static long ultimo; static int sr; static Motorista alvo; static Vector3 ponto; static float dMin; static bool fotoFeita, mudo;
  static readonly Dictionary<string, List<(float d, float rms)>> porPasso = new Dictionary<string, List<(float, float)>>();
  static readonly Dictionary<string, float> fundoDe = new Dictionary<string, float>(), naturalDe = new Dictionary<string, float>();
  static readonly Dictionary<string, double> msDe = new Dictionary<string, double>();
  static int lacunas;

  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    if (GameObject.Find("T13_prova_rodando") != null) { try { return System.IO.File.ReadAllText(PASTA + "t13_andamento.txt"); } catch { return "rodando"; } }
    MatarAntigos();
    if (fase != "parado") return $"fase={fase} passo={passo}/{ordem.Length} t={EditorApplication.timeSinceStartup - t0:F1}\n" + string.Join("\n", log.Skip(System.Math.Max(0, log.Count - 8)));
    var j = Object.FindFirstObjectByType<Jogo>(); if (j == null) return "sem Jogo (db_entrar_cidade antes)";
    if (TrafegoCidade.Instancia == null || TrafegoCidade.Instancia.Motoristas.Count == 0) return "sem trânsito ainda";
    PipaVerse.Demo.EstadoDemo.SemGravar = true;
    System.IO.Directory.CreateDirectory(PASTA);
    ordem = new[] { "antes1", "depois1", "antes2", "depois2", "depois3" };
    log.Clear(); csv.Clear(); porPasso.Clear(); fundoDe.Clear(); naturalDe.Clear(); msDe.Clear(); lacunas = 0;
    csv.AppendLine("passo,t,rms_db,d_carro,v_carro,vol_fonte,tocando");
    sr = AudioSettings.outputSampleRate; passo = 0; t0 = EditorApplication.timeSinceStartup;
    // custo do jeito antigo de achar os carros (SonsCidade fazia a cada 3 s)
    var sw = System.Diagnostics.Stopwatch.StartNew(); var achados = Object.FindObjectsByType<Motorista>(FindObjectsSortMode.None); sw.Stop();
    log.Add($"audioMasterMute={EditorUtility.audioMasterMute} listenerVol={AudioListener.volume:F2} sr={sr} carros={achados.Length} FindObjectsByType<Motorista>={sw.Elapsed.TotalMilliseconds:F3} ms | {SomVeiculos.Estado().Split('\n')[0]}");
    new GameObject("T13_prova_rodando");
    Comecar();
    EditorApplication.update += Passo;
    return "gravando: " + string.Join(",", ordem);
  }

  // cada rs.sh compila um assembly novo (estáticos novos): tira do update os Passo de execuções anteriores deste roteiro
  static void MatarAntigos() {
    var fld = typeof(EditorApplication).GetField("update", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
    var d = fld?.GetValue(null) as System.Delegate; if (d == null) return;
    foreach (var x in d.GetInvocationList()) {
      var asm = x.Method.DeclaringType != null ? x.Method.DeclaringType.Assembly.GetName().Name : "";
      if (asm.Contains("t13_som_carros_prova") && x.Method.DeclaringType.Assembly != typeof(Script).Assembly) { EditorApplication.update -= (EditorApplication.CallbackFunction)x; log.Add("instância antiga removida: " + asm); }
    }
  }
  static double tAndamento;
  static void Andamento() {
    if (EditorApplication.timeSinceStartup - tAndamento < 1) return; tAndamento = EditorApplication.timeSinceStartup;
    System.IO.File.WriteAllText(PASTA + "t13_andamento.txt", $"fase={fase} passo={passo}/{ordem.Length}\n" + string.Join("\n", log.Skip(System.Math.Max(0, log.Count - 8))));
  }

  static void Comecar() {
    SomVeiculos.Ativo = ordem[passo].StartsWith("depois");
    Mudo(false);
    alvo = Escolher();
    if (alvo == null) { log.Add($"[{ordem[passo]}] nenhum carro andando perto; tento de novo"); fase = "esperando"; tFase = EditorApplication.timeSinceStartup; return; }
    var j = Object.FindFirstObjectByType<Jogo>();
    typeof(Jogo).GetMethod("ConferirPor", F).Invoke(j, new object[] { new Vector3(ponto.x, float.NaN, ponto.z) });
    dMin = 999f; fotoFeita = false; gravL.Clear(); gravR.Clear();
    porPasso[ordem[passo]] = new List<(float, float)>();
    log.Add($"[{ordem[passo]}] Ativo={SomVeiculos.Ativo} carro {alvo.name} v={alvo.v:F1} m/s; jogador em {ponto}");
    fase = "assentar"; tFase = EditorApplication.timeSinceStartup;
  }

  static Motorista Escolher() {
    var jog = Jogador.Atual; if (jog == null) return null;
    Motorista melhor = null; float melhorD = float.MaxValue;
    foreach (var m in TrafegoCidade.Instancia.Motoristas) {
      if (m == null || !m.isActiveAndEnabled || m.v < 7f) continue;
      var t = m.Atual; if (t == null || t.conexao || t.L - m.s < 75f) continue;
      float d = (m.pos - jog.Posicao).magnitude; if (d > 170f || d > melhorD) continue;
      melhor = m; melhorD = d;
    }
    if (melhor == null) return null;
    var tr = melhor.Atual; float s = melhor.s + 55f;
    var dir = tr.Ponto(s + 1f) - tr.Ponto(s - 1f); dir.y = 0f; dir.Normalize();
    var dirReita = Vector3.Cross(Vector3.up, dir);
    ponto = tr.Ponto(s) + dirReita * 5f;
    return melhor;
  }

  /// <summary>m = todos os motores mudos; isolar = só o motor que está no carro-alvo toca.</summary>
  static void Mudo(bool m, bool isolar = false) {
    mudo = m;
    var sc = GameObject.Find("SonsCidade"); if (sc == null) return;
    foreach (var a in sc.GetComponentsInChildren<AudioSource>(true)) {
      string c = a.clip != null ? a.clip.name : "";
      if (!(a.name.StartsWith("motor_veiculo_") || c.StartsWith("Vehicle_Car_Drive") || c.StartsWith("Vehicle_Car_Engine"))) continue;
      bool doAlvo = alvo != null && Vector3.Distance(a.transform.position, alvo.transform.position + Vector3.up * 0.5f) < 1.5f;
      a.mute = m || (isolar && !doAlvo);
    }
  }

  static float Gravar() {
    double dsp = AudioSettings.dspTime; long agora = (long)System.Math.Round(dsp * sr); long novos = agora - ultimo; ultimo = agora;
    if (novos <= 0) return -1f;
    if (novos > bl.Length) { lacunas++; novos = bl.Length; }
    AudioListener.GetOutputData(bl, 0); AudioListener.GetOutputData(br, 1);
    double s = 0; int ini = bl.Length - (int)novos;
    for (int i = ini; i < bl.Length; i++) { gravL.Add(bl[i]); gravR.Add(br[i]); s += bl[i] * bl[i] + br[i] * br[i]; }
    return (float)System.Math.Sqrt(s / (2 * novos));
  }

  static float Db(float r) => 20f * Mathf.Log10(Mathf.Max(r, 1e-6f));

  static void Passo() {
    if (!Application.isPlaying) { EditorApplication.update -= Passo; fase = "parado"; SomVeiculos.Ativo = true; return; }
    if (fase == "parado") { EditorApplication.update -= Passo; return; }
    double tf = EditorApplication.timeSinceStartup - tFase;
    Andamento();
    var j = Object.FindFirstObjectByType<Jogo>();
    if (fase == "esperando") { if (tf > 2) Comecar(); return; }
    if (alvo != null && j != null) typeof(Jogo).GetMethod("ConferirOlhar", F).Invoke(j, new object[] { alvo.transform.position + Vector3.up, false, 0f });
    if (fase == "assentar") { if (tf > 1.2) { fase = "passagem"; tFase = EditorApplication.timeSinceStartup; ultimo = (long)System.Math.Round(AudioSettings.dspTime * sr); gravL.Clear(); gravR.Clear(); } return; }
    float rms = Gravar(); if (rms < 0) return;
    var l = Object.FindAnyObjectByType<AudioListener>(); Vector3 o = l != null ? l.transform.position : Vector3.zero;
    string p = ordem[passo];
    if (fase == "passagem") {
      Mudo(false, true);
      float d = alvo != null ? Vector3.Distance(alvo.transform.position, o) : 999f;
      float vol = 0f;
      var sc = GameObject.Find("SonsCidade");
      if (sc != null) foreach (var a in sc.GetComponentsInChildren<AudioSource>()) if (a.isPlaying && (a.name.StartsWith("motor_veiculo_") || (a.clip != null && a.clip.name.StartsWith("Vehicle_Car"))) && Vector3.Distance(a.transform.position, alvo != null ? alvo.transform.position + Vector3.up * 0.5f : Vector3.zero) < 1.5f) vol = Mathf.Max(vol, a.volume);
      csv.AppendLine($"{p},{tf:F2},{Db(rms):F1},{d:F1},{(alvo != null ? alvo.v : 0f):F1},{vol:F3},{SomVeiculos.Tocando}");
      porPasso[p].Add((d, rms));
      if (d < dMin) dMin = d;
      if (!fotoFeita && d < 9f) { ScreenCapture.CaptureScreenshot(PASTA + $"t13_{p}.png"); fotoFeita = true; }
      bool passou = dMin < 15f && d > 38f;
      if (passou || tf > 16) {
        msDe[p] = SomVeiculos.MsMedio;
        log.Add($"[{p}] passagem {tf:F1} s, dMin={dMin:F1} m, {(passou ? "passou" : "tempo")} | {SomVeiculos.Estado().Split('\n')[0]}");
        Mudo(true); fase = "fundo"; tFase = EditorApplication.timeSinceStartup; fundoAcum = 0; fundoN = 0;
      }
      return;
    }
    if (fase == "fundo") {
      if (tf > 0.5) { fundoAcum += rms * rms; fundoN++; }
      csv.AppendLine($"{p}_fundo,{tf:F2},{Db(rms):F1},,,,");
      if (tf > 3.5) {
        fundoDe[p] = Mathf.Sqrt(fundoAcum / Mathf.Max(1, fundoN));
        Mudo(false); fase = "natural"; tFase = EditorApplication.timeSinceStartup; fundoAcum = 0; fundoN = 0;
      }
      return;
    }
    if (fase == "natural") {
      if (tf > 0.5) { fundoAcum += rms * rms; fundoN++; }
      csv.AppendLine($"{p}_natural,{tf:F2},{Db(rms):F1},,,,{SomVeiculos.Tocando}");
      if (tf > 4.5) {
        naturalDe[p] = Mathf.Sqrt(fundoAcum / Mathf.Max(1, fundoN));
        SalvarWav(PASTA + $"t13_{p}.wav");
        log.Add($"[{p}] fundo {Db(fundoDe[p]):F1} dBFS, natural (todos os motores) {Db(naturalDe[p]):F1} dBFS; wav {gravL.Count / (float)sr:F1} s");
        passo++;
        if (passo >= ordem.Length) { Fim(); return; }
        Comecar();
      }
    }
  }
  static float fundoAcum; static int fundoN;

  static void SalvarWav(string arq) {
    int n = gravL.Count;
    using (var f = new System.IO.BinaryWriter(System.IO.File.Create(arq))) {
      f.Write(Encoding.ASCII.GetBytes("RIFF")); f.Write(36 + n * 4); f.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
      f.Write(16); f.Write((short)1); f.Write((short)2); f.Write(sr); f.Write(sr * 4); f.Write((short)4); f.Write((short)16);
      f.Write(Encoding.ASCII.GetBytes("data")); f.Write(n * 4);
      for (int i = 0; i < n; i++) { f.Write((short)Mathf.Clamp(gravL[i] * 32767f, -32768f, 32767f)); f.Write((short)Mathf.Clamp(gravR[i] * 32767f, -32768f, 32767f)); }
    }
  }

  static void Fim() {
    EditorApplication.update -= Passo; fase = "parado"; SomVeiculos.Ativo = true; Mudo(false);
    var marca = GameObject.Find("T13_prova_rodando"); if (marca != null) Object.Destroy(marca);
    var sb = new StringBuilder();
    sb.AppendLine("T13 — carros passando: nível no AudioListener (dBFS RMS, saída final do jogo, janelas por quadro do editor)");
    sb.AppendLine("Faixas de distância (m) do ouvinte ao carro escolhido: nível total; fundo do lugar (motores mudos); carro = total − fundo (potência)");
    float[] faixas = { 0, 5, 10, 15, 20, 30, 40, 60 };
    foreach (var kv in porPasso) {
      float fundo = fundoDe.TryGetValue(kv.Key, out var fu) ? fu : 0f;
      sb.Append($"{kv.Key,-8} fundo {Db(fundo),6:F1} natural {(naturalDe.TryGetValue(kv.Key, out var na) ? Db(na) : 0f),6:F1} |");
      for (int i = 0; i + 1 < faixas.Length; i++) {
        var xs = kv.Value.Where(x => x.d >= faixas[i] && x.d < faixas[i + 1]).Select(x => x.rms).ToList();
        if (xs.Count == 0) { sb.Append($" {faixas[i]}-{faixas[i + 1]}m: -    |"); continue; }
        float tot = Mathf.Sqrt(xs.Select(x => x * x).Average());
        float carro = Mathf.Sqrt(Mathf.Max(0f, tot * tot - fundo * fundo));
        sb.Append($" {faixas[i]}-{faixas[i + 1]}m: {Db(tot):F1} (carro {(carro > 0 ? Db(carro).ToString("F1") : "<fundo")}) |");
      }
      sb.AppendLine(msDe.TryGetValue(kv.Key, out var ms) ? $" SomVeiculos ms_medio={ms:F4}" : "");
    }
    sb.AppendLine($"lacunas na gravação (quadro > {bl.Length} amostras): {lacunas}");
    sb.AppendLine(); sb.AppendLine(string.Join("\n", log));
    System.IO.File.WriteAllText(PASTA + "t13_resumo.txt", sb.ToString());
    System.IO.File.WriteAllText(PASTA + "t13_log.csv", csv.ToString());
    log.Add("FIM: " + PASTA + "t13_resumo.txt");
    System.IO.File.WriteAllText(PASTA + "t13_andamento.txt", "FIM\n" + sb.ToString());
  }
}
