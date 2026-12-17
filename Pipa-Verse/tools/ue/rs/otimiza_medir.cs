// 20/10/2026: medição de desempenho em Play (LEI: otimizar e mostrar números antes de compilar). ARG = rótulo da medição.
// Grava o tempo de cada quadro por 8 s (EditorApplication.update) e, no fim, escreve em tools/otimiza/medidas.txt: fps médio,
// 1% piores, máximo, quadros > 50 ms, memória de vídeo (driver), batches/setpass/triângulos (UnityStats) e memória total.
// (cada run_script é um assembly novo: o resultado vai para o arquivo, não para uma variável estática)
using UnityEngine; using UnityEditor; using System.Collections.Generic; using System.Linq;
public static class Script {
  const string ARG = "@ARG@";
  const string ARQ = "D:/Pipa Verse/Pipa-Verse/tools/otimiza/medidas.txt";
  static readonly List<float> q = new List<float>(); static double fim; static int f0; static long batches, setpass, tris; static int nAmostras;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    q.Clear(); fim = EditorApplication.timeSinceStartup + 8; f0 = Time.frameCount; batches = setpass = tris = 0; nAmostras = 0;
    EditorApplication.update += Gravar; return "gravando 8 s: " + ARG;
  }
  static void Gravar() {
    if (!Application.isPlaying) { EditorApplication.update -= Gravar; return; }
    if (Time.frameCount != f0) { q.Add(Time.unscaledDeltaTime * 1000f); f0 = Time.frameCount;
      batches += UnityStats.batches; setpass += UnityStats.setPassCalls; tris += UnityStats.triangles; nAmostras++; }
    if (EditorApplication.timeSinceStartup < fim) return;
    EditorApplication.update -= Gravar;
    if (q.Count == 0) return;
    var o = q.OrderByDescending(x => x).ToList(); float media = q.Average(); float p1 = o.Take(Mathf.Max(1, o.Count / 100)).Average();
    long vid = UnityEngine.Profiling.Profiler.GetAllocatedMemoryForGraphicsDriver();
    var linha = $"{System.DateTime.Now:HH:mm} [{ARG}] {1000f / media:F0} fps (média {media:F1} ms), 1% piores {p1:F0} ms, máx {o[0]:F0} ms, >50 ms: {q.Count(x => x > 50)}/{q.Count} | vídeo {vid / 1048576} MB | batches {batches / nAmostras} setpass {setpass / nAmostras} triângulos {tris / nAmostras / 1000}k | memória {UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1048576} MB";
    System.IO.File.AppendAllText(ARQ, linha + "\n");
  }
}
