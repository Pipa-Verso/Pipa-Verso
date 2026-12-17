// 06/11/2026 agente NN — EM PLAY: anda com o jogador pelo trajeto fixo de tools/agentes_2026-11-06/NN_malhas/NN_rota.txt
// (linhas "x z", primeira = início) a 8 m/s, pelo mesmo caminho do percurso do jogo (Jogo.PercursoMover: jogador no chão,
// câmera do jogo atrás; sem câmera extra). Fica 4 s parado no início para assentar e mede cada quadro: tempo do quadro,
// thread principal, render thread, PlayerLoop, render do URP, culling, batches, SetPass, draw calls, triângulos.
// Rótulo em NN_malhas/andar_arg.txt. Resultado em NN_malhas/medicoes/andar_<rotulo>.txt (por trecho e total).
using UnityEngine; using UnityEditor; using Unity.Profiling; using System.Linq; using System.Collections.Generic; using System.Globalization; using System.Text;
public static class Script {
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-06/NN_malhas/";
  static readonly CultureInfo ci = CultureInfo.InvariantCulture;
  static List<Vector3> rota; static int seg; static float s; static double tIni; static int ultQuadro; static string rotulo;
  static System.Reflection.MethodInfo mover; static Object jogo;
  static readonly string[] NOMES = { "Main Thread", "Render Thread", "PlayerLoop", "Inl_UniversalRenderTotal", "UniversalRenderTotal", "PostLateUpdate.FinishFrameRendering", "CullScriptable", "Batches Count", "SetPass Calls Count", "Draw Calls Count", "Triangles Count", "Visible Skinned Meshes Count" };
  static ProfilerRecorder[] rec;
  static List<float[]>[] porSeg;
  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    rotulo = System.IO.File.ReadAllText(DIR + "andar_arg.txt").Trim();
    rota = System.IO.File.ReadAllLines(DIR + "NN_rota.txt").Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith("#")).Select(l => { var a = l.Split(' '); return new Vector3(float.Parse(a[0], ci), 0, float.Parse(a[1], ci)); }).ToList();
    jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (!jogo) return "ERRO: sem Jogo";
    mover = typeof(PipaVerse.Jogo).GetMethod("PercursoMover", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
    if (mover == null) return "ERRO: sem PercursoMover";
    if (rec != null) foreach (var r in rec) r.Dispose();
    var hs = new List<ProfilerRecorderHandle>(); ProfilerRecorderHandle.GetAvailable(hs);
    var porNome = new Dictionary<string, ProfilerRecorderHandle>(); foreach (var h in hs) { var n = ProfilerRecorderHandle.GetDescription(h).Name; if (!porNome.ContainsKey(n)) porNome[n] = h; }
    rec = NOMES.Select(n => porNome.TryGetValue(n, out var h) ? new ProfilerRecorder(h, 1, ProfilerRecorderOptions.Default | ProfilerRecorderOptions.StartImmediately) : ProfilerRecorder.StartNew(ProfilerCategory.Render, n)).ToArray();
    porSeg = new List<float[]>[rota.Count]; for (int i = 0; i < rota.Count; i++) porSeg[i] = new List<float[]>();
    seg = 0; s = 0; tIni = EditorApplication.timeSinceStartup; ultQuadro = Time.frameCount;
    Mover(rota[0], rota[1] - rota[0]);
    EditorApplication.update -= Passo; EditorApplication.update += Passo;
    return $"andando {rota.Count} pontos ({string.Join(",", NOMES.Select((n, i) => n + "=" + rec[i].Valid))})";
  }
  static void Mover(Vector3 p, Vector3 d) => mover.Invoke(jogo, new object[] { p, d });
  static void Passo() {
    if (!EditorApplication.isPlaying) { EditorApplication.update -= Passo; return; }
    if (Time.frameCount == ultQuadro) return; ultQuadro = Time.frameCount;
    double t = EditorApplication.timeSinceStartup - tIni;
    if (t < 4.0) { Mover(rota[0], rota[1] - rota[0]); return; }
    // amostra do quadro anterior
    var v = new float[NOMES.Length + 1]; v[0] = Time.unscaledDeltaTime * 1000f;
    for (int i = 0; i < NOMES.Length; i++) v[i + 1] = rec[i].Valid ? (NOMES[i].EndsWith("Count") ? rec[i].LastValue : rec[i].LastValue / 1e6f) : float.NaN;
    porSeg[seg].Add(v);
    float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
    var a = rota[seg]; var b = rota[seg + 1]; float d = Vector3.Distance(a, b);
    s += 8f * dt;
    while (s >= d) { s -= d; seg++; if (seg >= rota.Count - 1) { Fim(); return; } a = rota[seg]; b = rota[seg + 1]; d = Vector3.Distance(a, b); }
    Mover(Vector3.Lerp(a, b, s / d), b - a);
  }
  static string Linha(string nome, List<float[]> l) {
    if (l.Count == 0) return nome + ": sem quadros";
    var sb = new StringBuilder($"{nome}: {l.Count} quadros");
    var q = l.Select(x => x[0]).OrderBy(x => x).ToList();
    sb.Append($" | quadro med {q.Average():F1} p50 {q[q.Count / 2]:F1} p95 {q[(int)(q.Count * 0.95)]:F1} max {q.Last():F1} ms (fps {1000f / q.Average():F1})");
    for (int i = 0; i < NOMES.Length; i++) { var c = l.Select(x => x[i + 1]).Where(x => !float.IsNaN(x)).ToList(); if (c.Count == 0) continue; sb.Append($" | {NOMES[i]} {c.Average():F2}"); }
    return sb.ToString();
  }
  static void Fim() {
    EditorApplication.update -= Passo;
    var sb = new StringBuilder($"andar {rotulo} — {System.DateTime.Now:dd/MM HH:mm:ss}, tela {Screen.width}x{Screen.height}, qualidade {QualitySettings.names[QualitySettings.GetQualityLevel()]} (ms; contagens por quadro)\n");
    for (int i = 0; i < rota.Count - 1; i++) sb.AppendLine(Linha($"trecho {i} ({rota[i].x:F0},{rota[i].z:F0})->({rota[i + 1].x:F0},{rota[i + 1].z:F0})", porSeg[i]));
    sb.AppendLine(Linha("TOTAL", porSeg.SelectMany(x => x).ToList()));
    System.IO.Directory.CreateDirectory(DIR + "medicoes");
    System.IO.File.WriteAllText(DIR + "medicoes/andar_" + rotulo + ".txt", sb.ToString());
    foreach (var r in rec) r.Dispose(); rec = null;
  }
}
