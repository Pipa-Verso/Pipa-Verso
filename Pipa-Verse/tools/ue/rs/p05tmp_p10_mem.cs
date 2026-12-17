// 24/11/2026 (P10, memória do Play no editor). SÓ MEDE: não muda nada no jogo, não teleporta, não cria nem destrói objeto do jogo,
// não grava em Assets. Rodar com a cidade já carregada (jogador com o controle), ANTES do teste da tarefa, e deixar correndo:
//   bash tools/rs.sh "D:/Pipa Verse/Pipa-Verse/tools/ue/rs/p10_mem.cs" "<rotulo>|<segundos>|<passo_s>|<modo>"
//     rotulo   nome da rodada (ex.: praca_normal, vila_leve)            padrão "medida"
//     segundos duração (máx. 600 = rodada de 10 min)                    padrão 300
//     passo_s  intervalo entre amostras                                 padrão 5
//     modo     "play" (padrão) ou "editor" (mede fora do Play: lotes de cenas do editor, ex.: P05)
//   "ler" devolve o resumo da última rodada. Chamar de novo recomeça. Sair do Play encerra e grava o resumo.
// A cada amostra ACRESCENTA uma linha (gravada na hora — se o editor cair, fica) em
//   tools/pedidos_2026-11-23/p10_memoria_play/medidas/<rotulo>_serie.csv
// Colunas: processo (bytes privados e working set = o que a vigia da máquina vê); Unity nativo alocado/reservado; gerenciado usado/heap;
// driver de vídeo; texturas (atual/desejada/sem streaming); "não rastreado" = privado − reservado − heap gerenciado; por tipo (qtd e MB
// por Profiler.GetRuntimeMemorySizeLong): Texture2D, RenderTexture, Mesh (e quantas legíveis), AnimationClip, AudioClip, Material,
// TextAsset; GameObjects; componentes vivos na cena (Animator, SkinnedMeshRenderer, MeshCollider, AudioSource, Rigidbody);
// cenas carregadas (Perto_/Medio_/Longe_ e nomes); posição do jogador; janelas do editor abertas (Scene view pesa).
// No início e no fim grava o CENSO (<rotulo>_censo_inicio.txt / _fim.txt): os 25 maiores de cada tipo e os grupos de duplicatas
// (mesmo nome e tamanho) — a diferença fim − início por nome mostra o que cresceu. Para com tools/.PARAR_MEMORIA.
using UnityEngine; using UnityEditor; using UnityEngine.SceneManagement; using UnityEngine.Profiling; using System.Linq; using System.Collections.Generic; using System.Text;
public static class Script {
  const string ARG = "p05_prova_13_2|30|5|play";
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p10_memoria_play/medidas/";
  const string PARAR = "D:/Pipa Verse/Pipa-Verse/tools/.PARAR_MEMORIA";
  static string rot = "medida", id = ""; static double t0, prox, dur = 300, passo = 5; static bool modoEditor; static int amostras;
  static readonly List<double[]> serie = new List<double[]>();   // t, privado, alocado, reservado, heapUsado, heap, driver, naoRastreado, texMB, meshMB, GOs, cenas
  static readonly System.Globalization.CultureInfo CI = System.Globalization.CultureInfo.InvariantCulture;
  static double Mb(long b) => b / 1048576.0; static double Mb(ulong b) => b / 1048576.0;
  static string F(double v) => v.ToString("F0", CI);

  /// <summary>Ponto de entrada do rs.sh.</summary>
  public static string Run() {
    var a = ARG.Split('|');
    if (a[0] == "ler") return System.IO.File.Exists(PASTA + "ultimo_resumo.txt") ? System.IO.File.ReadAllText(PASTA + "ultimo_resumo.txt") : "nada medido ainda";
    if (System.IO.File.Exists(PARAR)) return "PARAR_MEMORIA existe: não rodo";
    rot = a[0].Length > 0 && !a[0].StartsWith("@") ? a[0] : "medida";
    dur = a.Length > 1 && double.TryParse(a[1], System.Globalization.NumberStyles.Float, CI, out var d) ? System.Math.Min(d, 600) : 300;
    passo = a.Length > 2 && double.TryParse(a[2], System.Globalization.NumberStyles.Float, CI, out var p) ? System.Math.Max(p, 1) : 5;
    modoEditor = a.Length > 3 && a[3] == "editor";
    if (!modoEditor && !EditorApplication.isPlaying) return "fora do Play (para medir o editor parado: 4º campo = editor)";
    System.IO.Directory.CreateDirectory(PASTA);
    serie.Clear(); amostras = 0; t0 = EditorApplication.timeSinceStartup; prox = 0;
    id = System.Guid.NewGuid().ToString(); SessionState.SetString("p10_mem", id);
    System.IO.File.WriteAllText(PASTA + rot + "_serie.csv",
      "hora;t_s;proc_privado_MB;proc_ws_MB;unity_alocado_MB;unity_reservado_MB;ger_usado_MB;ger_heap_MB;driver_video_MB;nao_rastreado_MB;" +
      "tex_atual_MB;tex_desejada_MB;tex_sem_streaming_MB;Texture2D_n;Texture2D_MB;Texture2D_legiveis;RenderTexture_n;RenderTexture_MB;Mesh_n;Mesh_MB;Mesh_legiveis;" +
      "AnimationClip_n;AnimationClip_MB;AudioClip_n;AudioClip_MB;Material_n;Material_MB;TextAsset_n;TextAsset_MB;GameObjects;" +
      "Animator;SkinnedMeshRenderer;MeshCollider;AudioSource;Rigidbody;cenas;perto;medio;longe;jogador;streaming;nomes_cenas\n");
    string cab = Cabecalho();
    System.IO.File.WriteAllText(PASTA + rot + "_censo_inicio.txt", cab + Censo());
    EditorApplication.update -= Passo; EditorApplication.update += Passo;
    return $"P10 medindo '{rot}' por {dur:F0} s, amostra a cada {passo:F0} s ({(modoEditor ? "editor" : "Play")}) -> {PASTA}{rot}_serie.csv | {cab.Replace("\n", " | ")}";
  }

  /// <summary>Estado do editor e do jogo que muda a leitura (perfil, nível do streaming, janelas abertas).</summary>
  static string Cabecalho() {
    var sb = new StringBuilder();
    sb.AppendLine($"{System.DateTime.Now:dd/MM/yyyy HH:mm:ss} rodada '{rot}' | Unity {Application.unityVersion} | Play {EditorApplication.isPlaying}");
    try { sb.AppendLine($"perfil mínimo {PipaVerse.Mundo.OrcamentoVideo.Minimo} (vram {PipaVerse.Mundo.OrcamentoVideo.VramMb} MB, ram {PipaVerse.Mundo.OrcamentoVideo.RamMb} MB) | streaming nível {PipaVerse.Mundo.StreamingSetores.Nivel}, sem longe {PipaVerse.Mundo.StreamingSetores.SemLonge}, visão {PipaVerse.Mundo.StreamingSetores.Visao:F0} m, médio {PipaVerse.Mundo.StreamingSetores.Medio:F0} m"); } catch (System.Exception e) { sb.AppendLine("perfil/streaming: " + e.Message); }
    sb.AppendLine($"qualidade {QualitySettings.names[QualitySettings.GetQualityLevel()]} | corte de mip global {QualitySettings.globalTextureMipmapLimit} | streaming de mip {QualitySettings.streamingMipmapsActive} orçamento {QualitySettings.streamingMipmapsMemoryBudget:F0} MB | lodBias {QualitySettings.lodBias:F2}");
    var jan = Resources.FindObjectsOfTypeAll<EditorWindow>();
    sb.AppendLine($"janelas do editor: {jan.Length} ({string.Join(", ", jan.Select(w => w.GetType().Name).GroupBy(n => n).Select(g => g.Count() > 1 ? g.Key + "×" + g.Count() : g.Key))}) | Scene views {SceneView.sceneViews.Count} | Profiler gravando {Profiler.enabled}");
    return sb.ToString();
  }

  static void Tipo<T>(out int n, out double mb, out int legiveis) where T : Object {
    n = 0; legiveis = 0; long b = 0;
    foreach (var o in Resources.FindObjectsOfTypeAll<T>()) {
      if (o == null) continue; n++; b += Profiler.GetRuntimeMemorySizeLong(o);
      if (o is Mesh m) { if (m.isReadable) legiveis++; } else if (o is Texture2D t) { if (t.isReadable) legiveis++; }
    }
    mb = Mb(b);
  }

  static int Vivos<T>() where T : Component => Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;

  static double[] Amostra(double t, StringBuilder sb) {
    var proc = System.Diagnostics.Process.GetCurrentProcess(); proc.Refresh();
    double priv = Mb(proc.PrivateMemorySize64), ws = Mb(proc.WorkingSet64);
    double aloc = Mb(Profiler.GetTotalAllocatedMemoryLong()), res = Mb(Profiler.GetTotalReservedMemoryLong());
    double gu = Mb(Profiler.GetMonoUsedSizeLong()), gh = Mb(Profiler.GetMonoHeapSizeLong()), drv = Mb(Profiler.GetAllocatedMemoryForGraphicsDriver());
    double nr = priv - res - gh;
    Tipo<Texture2D>(out int t2n, out double t2mb, out int t2leg); Tipo<RenderTexture>(out int rtn, out double rtmb, out _);
    Tipo<Mesh>(out int mn, out double mmb, out int mleg); Tipo<AnimationClip>(out int an, out double amb, out _);
    Tipo<AudioClip>(out int aun, out double aumb, out _); Tipo<Material>(out int man, out double mamb, out _); Tipo<TextAsset>(out int tan, out double tamb, out _);
    int gos = Resources.FindObjectsOfTypeAll<GameObject>().Length;
    int np = 0, nm = 0, nl = 0; var nomes = new List<string>();
    for (int i = 0; i < SceneManager.sceneCount; i++) { var s = SceneManager.GetSceneAt(i); if (!s.isLoaded) continue; nomes.Add(s.name); if (s.name.StartsWith("Perto_")) np++; else if (s.name.StartsWith("Medio_")) nm++; else if (s.name.StartsWith("Longe_")) nl++; }
    string jog = "", stream = "";
    if (EditorApplication.isPlaying) { try { var j = PipaVerse.Jogador.Atual; if (j != null) { var p = j.transform.position; jog = $"{p.x.ToString("F1", CI)},{p.y.ToString("F1", CI)},{p.z.ToString("F1", CI)}"; } stream = PipaVerse.Mundo.StreamingSetores.Estado.Replace(";", ","); } catch { } }
    sb.Append(System.DateTime.Now.ToString("HH:mm:ss")).Append(';').Append(t.ToString("F0", CI)).Append(';')
      .Append(F(priv)).Append(';').Append(F(ws)).Append(';').Append(F(aloc)).Append(';').Append(F(res)).Append(';').Append(F(gu)).Append(';').Append(F(gh)).Append(';').Append(F(drv)).Append(';').Append(F(nr)).Append(';')
      .Append(F(Mb(Texture.currentTextureMemory))).Append(';').Append(F(Mb(Texture.desiredTextureMemory))).Append(';').Append(F(Mb(Texture.nonStreamingTextureMemory))).Append(';')
      .Append(t2n).Append(';').Append(F(t2mb)).Append(';').Append(t2leg).Append(';').Append(rtn).Append(';').Append(F(rtmb)).Append(';').Append(mn).Append(';').Append(F(mmb)).Append(';').Append(mleg).Append(';')
      .Append(an).Append(';').Append(F(amb)).Append(';').Append(aun).Append(';').Append(F(aumb)).Append(';').Append(man).Append(';').Append(F(mamb)).Append(';').Append(tan).Append(';').Append(F(tamb)).Append(';').Append(gos).Append(';')
      .Append(Vivos<Animator>()).Append(';').Append(Vivos<SkinnedMeshRenderer>()).Append(';').Append(Vivos<MeshCollider>()).Append(';').Append(Vivos<AudioSource>()).Append(';').Append(Vivos<Rigidbody>()).Append(';')
      .Append(nomes.Count).Append(';').Append(np).Append(';').Append(nm).Append(';').Append(nl).Append(';').Append(jog).Append(';').Append(stream).Append(';').Append(string.Join(" ", nomes)).Append('\n');
    return new[] { t, priv, aloc, res, gu, gh, drv, nr, t2mb + rtmb, mmb, gos, nomes.Count };
  }

  static void UmTipo<T>(StringBuilder sb, string nome) where T : Object {
    var l = new List<(string n, long b, bool leg)>(); long tot = 0, totLeg = 0; int nLeg = 0;
    foreach (var o in Resources.FindObjectsOfTypeAll<T>()) {
      if (o == null) continue; long b = Profiler.GetRuntimeMemorySizeLong(o); bool leg = o is Mesh m ? m.isReadable : o is Texture2D t && t.isReadable;
      string n = o.name; if (o is Texture tx) n += $" {tx.width}x{tx.height} {tx.graphicsFormat}"; else if (o is Mesh me) n += $" v{me.vertexCount}";
      l.Add((n, b, leg)); tot += b; if (leg) { nLeg++; totLeg += b; }
    }
    sb.AppendLine($"== {nome}: {l.Count} objetos, {Mb(tot):F1} MB | legíveis (cópia na CPU): {nLeg}, {Mb(totLeg):F1} MB");
    foreach (var x in l.OrderByDescending(x => x.b).Take(25)) sb.AppendLine($"   {Mb(x.b),8:F2} MB  {x.n}{(x.leg ? " LEGÍVEL" : "")}");
    var dup = l.GroupBy(x => x.n + "|" + x.b).Where(g => g.Count() > 1).Select(g => (n: g.First().n, c: g.Count(), extra: g.First().b * (g.Count() - 1))).OrderByDescending(g => g.extra).ToList();
    sb.AppendLine($"   duplicatas (mesmo nome e tamanho): {dup.Count} grupos, {Mb(dup.Sum(g => g.extra)):F1} MB nas cópias extras");
    foreach (var g in dup.Take(15)) sb.AppendLine($"   {Mb(g.extra),8:F2} MB  ×{g.c}  {g.n}");
  }

  /// <summary>Os maiores objetos e as duplicatas de cada tipo (comparar início × fim para ver o que cresceu).</summary>
  static string Censo() {
    var sb = new StringBuilder();
    try { UmTipo<Texture2D>(sb, "Texture2D"); UmTipo<RenderTexture>(sb, "RenderTexture"); UmTipo<Mesh>(sb, "Mesh"); UmTipo<AnimationClip>(sb, "AnimationClip"); UmTipo<AudioClip>(sb, "AudioClip"); }
    catch (System.Exception e) { sb.AppendLine("erro no censo: " + e.Message); }
    // quem são os GameObjects: raízes de cena com mais filhos (população, trânsito, pipas, setores)
    try {
      var raizes = new List<(string n, int c)>();
      for (int i = 0; i < SceneManager.sceneCount; i++) { var s = SceneManager.GetSceneAt(i); if (!s.isLoaded) continue; foreach (var r in s.GetRootGameObjects()) raizes.Add((s.name + "/" + r.name, r.GetComponentsInChildren<Transform>(true).Length)); }
      sb.AppendLine($"== raízes de cena com mais objetos ({raizes.Count} raízes, {raizes.Sum(x => x.c)} transforms)");
      foreach (var x in raizes.OrderByDescending(x => x.c).Take(40)) sb.AppendLine($"   {x.c,7}  {x.n}");
    } catch (System.Exception e) { sb.AppendLine("erro nas raízes: " + e.Message); }
    return sb.ToString();
  }

  static void Fim(string motivo) {
    EditorApplication.update -= Passo;
    var sb = new StringBuilder(); sb.AppendLine($"== P10 memória '{rot}': {amostras} amostras, {motivo}"); sb.Append(Cabecalho());
    if (serie.Count > 0) {
      string[] nomes = { "t_s", "processo privado", "Unity alocado", "Unity reservado", "gerenciado usado", "heap gerenciado", "driver de vídeo", "não rastreado", "texturas (2D+RT)", "malhas", "GameObjects", "cenas" };
      var a = serie[0]; var z = serie[serie.Count - 1]; double min = System.Math.Max((z[0] - a[0]) / 60.0, 1e-6);
      sb.AppendLine("coluna | início | fim | máximo | diferença | por minuto   (MB, menos GameObjects e cenas)");
      for (int k = 1; k < nomes.Length; k++) sb.AppendLine($"  {nomes[k],-18} | {a[k]:F0} | {z[k]:F0} | {serie.Max(x => x[k]):F0} | {z[k] - a[k]:+0;-0;0} | {(z[k] - a[k]) / min:+0.0;-0.0;0.0}");
    }
    try { System.IO.File.WriteAllText(PASTA + rot + "_censo_fim.txt", Cabecalho() + Censo()); } catch (System.Exception e) { sb.AppendLine("censo do fim: " + e.Message); }
    System.IO.File.WriteAllText(PASTA + rot + "_resumo.txt", sb.ToString()); System.IO.File.WriteAllText(PASTA + "ultimo_resumo.txt", sb.ToString());
  }

  static void Passo() {
    if (SessionState.GetString("p10_mem", "") != id) { EditorApplication.update -= Passo; return; }   // outra chamada recomeçou
    double t = EditorApplication.timeSinceStartup - t0;
    if (!modoEditor && !EditorApplication.isPlaying) { try { Fim($"saiu do Play em {t:F0} s"); } catch { EditorApplication.update -= Passo; } return; }
    if (t < prox) return; prox = t + passo;
    try {
      if (System.IO.File.Exists(PARAR)) { Fim($"PARAR_MEMORIA em {t:F0} s"); return; }
      var sb = new StringBuilder(); serie.Add(Amostra(t, sb)); amostras++;
      System.IO.File.AppendAllText(PASTA + rot + "_serie.csv", sb.ToString());
      if (t >= dur) Fim($"completa ({dur:F0} s)");
    } catch (System.Exception e) { System.IO.File.AppendAllText(PASTA + rot + "_serie.csv", "ERRO;" + e.Message.Replace("\n", " ") + "\n"); }
  }
}
