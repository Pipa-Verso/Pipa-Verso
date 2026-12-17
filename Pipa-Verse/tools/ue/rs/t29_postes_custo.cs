// T27 (29/10/2026): custo das luzes dos postes NO PLAY, à noite. Mede 240 quadros com as luzes acesas e 240 com elas apagadas
// (CicloDiaNoite parado só durante a medida, depois volta igual), sem câmera nova e sem RenderTexture. Resultado em
// tools/agentes_21-10/T27_postes_luz/v29/custo.txt (ler com ARG=ler).
using UnityEngine; using UnityEditor; using System.Reflection; using System.Collections.Generic; using System.IO;
public static class Script {
  const string ARQ = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T27_postes_luz/v29/custo.txt";
  static int fase, n; static double soma, somaGpu, pior; static int nGpu; static string res; static List<Light> luzes; static List<bool> eram; static List<LightShadows> somb;
  static readonly FrameTiming[] ft = new FrameTiming[1];
  public static string Run() {
    if ("@ARG@" == "ler") return File.Exists(ARQ) ? File.ReadAllText(ARQ) : "sem resultado ainda";
    if (!Application.isPlaying) return "fora do Play";
    var ci = PipaVerse.CicloDiaNoite.Instancia;
    luzes = (List<Light>)typeof(PipaVerse.CicloDiaNoite).GetField("luzes", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(ci);
    if (File.Exists(ARQ)) File.Delete(ARQ);
    fase = 0; n = -20; soma = somaGpu = pior = 0; nGpu = 0; res = "";
    EditorApplication.update -= Tick; EditorApplication.update += Tick; return "medindo (~16 s)";
  }
  static float ultimo = -1;
  static void Tick() {
    if (!Application.isPlaying) { EditorApplication.update -= Tick; return; }
    if (Time.frameCount == ultimo) return; ultimo = Time.frameCount;   // um registro por quadro do jogo
    FrameTimingManager.CaptureFrameTimings();
    if (n >= 0) { double dt = Time.unscaledDeltaTime * 1000.0; soma += dt; pior = System.Math.Max(pior, dt);
      if (FrameTimingManager.GetLatestTimings(1, ft) > 0 && ft[0].gpuFrameTime > 0) { somaGpu += ft[0].gpuFrameTime; nGpu++; } }
    n++;
    if (n < 240) return;
    var ci = PipaVerse.CicloDiaNoite.Instancia; int acesas = 0; foreach (var l in luzes) if (l.enabled && l.intensity > 0) acesas++;
    res += $"{(fase == 0 ? "COM as luzes dos postes" : fase == 1 ? "COM as luzes, mas SEM as 4 sombras" : "SEM as luzes dos postes")}: {acesas} luzes acesas | quadro médio {soma / 240:F1} ms ({1000 / (soma / 240):F0} fps), pior {pior:F0} ms | GPU média {(nGpu > 0 ? (somaGpu / nGpu).ToString("F2") + " ms em " + nGpu + " quadros" : "sem leitura da GPU")}\n";
    if (fase == 0) { ci.enabled = false; somb = new List<LightShadows>(); foreach (var l in luzes) { somb.Add(l.shadows); l.shadows = LightShadows.None; } fase = 1; n = -20; soma = somaGpu = pior = 0; nGpu = 0; return; }
    if (fase == 1) { eram = new List<bool>(); foreach (var l in luzes) { eram.Add(l.enabled); l.enabled = false; } fase = 2; n = -20; soma = somaGpu = pior = 0; nGpu = 0; return; }
    for (int i = 0; i < luzes.Count; i++) { luzes[i].enabled = eram[i]; luzes[i].shadows = somb[i]; }
    ci.enabled = true; EditorApplication.update -= Tick;
    File.WriteAllText(ARQ, res + $"hora {PipaVerse.CicloDiaNoite.Hora:F2}, câmera {Camera.main.transform.position:F0}; CicloDiaNoite religado");
  }
}
