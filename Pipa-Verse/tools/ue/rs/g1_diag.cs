// G1 (20/10/2026): DIAGNÓSTICO do custo na área vazia (configurações em memória, restauradas; não salva). Base: MEDIÇÃO em modo de edição (não salva nada). Para cada vista: instâncias/triângulos/lotes da vegetação,
// tempo de quadro (render 1920x1080 + leitura que força a GPU terminar, mediana de 15) com e sem a vegetação, e com o chão novo x URP Lit.
// Memória: texturas, malhas e arquivo de instâncias do G1.
using UnityEngine; using UnityEditor; using UnityEngine.Profiling; using System.IO; using System.Globalization; using System.Linq; using System.Collections.Generic;
public static class Script {
  static float Chao(float x, float z) => Physics.Raycast(new Vector3(x, 120, z), Vector3.down, out var h, 300, ~0, QueryTriggerInteraction.Ignore) ? h.point.y : 0;
  static double Tempo(Camera cam, RenderTexture rt, Texture2D tx) {
    var l = new List<double>();
    for (int k = 0; k < 17; k++) {
      var sw = System.Diagnostics.Stopwatch.StartNew(); cam.Render(); RenderTexture.active = rt; tx.ReadPixels(new Rect(0, 0, 4, 4), 0, 0); tx.Apply(); RenderTexture.active = null; sw.Stop();
      if (k >= 2) l.Add(sw.Elapsed.TotalMilliseconds);
    }
    l.Sort(); return l[l.Count / 2];
  }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var ci = CultureInfo.InvariantCulture; var G = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/G1/";
    var comp = Object.FindAnyObjectByType<PipaVerse.VegetacaoChao>(); if (!comp) return "ERRO: sem VegetacaoChao";
    var piso = AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Cenario/ReeloCity/Materiais/LN_piso.mat"); var shNovo = piso.shader; var shLit = Shader.Find("Universal Render Pipeline/Lit");
    bool sujaAntes = UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty;
    var vistas = new[] { "02_topo_oeste", "03_rua_baixa_sul", "04_perto_casas", "05_area_vazia_oeste", "07_rua_leste", "01_topo_bairro" };
    var linhas = File.ReadAllLines(G + "dados/fotos.txt").Where(l => vistas.Any(v => l.StartsWith(v))).ToArray();
    var sb = new System.Text.StringBuilder(); sb.AppendLine("vista\tinstancias\ttriangulos\tlotes\tms_com\tms_sem\tdelta_veg_ms\tms_chao_lit\tdelta_chao_ms");
    var go = new GameObject("_g1_cam_med"); go.hideFlags = HideFlags.HideAndDontSave; var cam = go.AddComponent<Camera>();
    var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32); rt.antiAliasing = 4; cam.targetTexture = rt; var tx = new Texture2D(4, 4, TextureFormat.RGBA32, false);
    foreach (var l in linhas) {
      var a = l.Split(';'); float F(int i) => float.Parse(a[i], ci);
      var eye = new Vector3(F(1), 0, F(2)); eye.y = Chao(eye.x, eye.z) + F(3); var alvo = new Vector3(F(4), 0, F(5)); alvo.y = Chao(alvo.x, alvo.z) + F(6);
      go.transform.position = eye; go.transform.rotation = Quaternion.LookRotation(alvo - eye, Vector3.up);
      if (F(8) > 0) { cam.orthographic = true; cam.orthographicSize = F(8) * 9f / 32f; } else { cam.orthographic = false; cam.fieldOfView = F(7); }
      cam.nearClipPlane = 0.05f; cam.farClipPlane = 2500;
      double com = Tempo(cam, rt, tx); int ni = PipaVerse.VegetacaoChao.UltInstancias, nt = PipaVerse.VegetacaoChao.UltTriangulos, nl = PipaVerse.VegetacaoChao.UltLotes;
      comp.enabled = false; double sem = Tempo(cam, rt, tx); comp.enabled = true;
      piso.shader = shLit; double lit = Tempo(cam, rt, tx); piso.shader = shNovo;
      float s0 = comp.DistanciaSombra, dc = comp.DistanciaCapim, dg = comp.DistanciaGrama; var tipos = comp.Tipos;
      comp.DistanciaSombra = 0; double semSombra = Tempo(cam, rt, tx); comp.DistanciaSombra = s0;
      comp.DistanciaGrama = 0.01f; double soCapim = Tempo(cam, rt, tx); comp.DistanciaGrama = dg;
      comp.DistanciaCapim = 0.01f; double nada = Tempo(cam, rt, tx); int nInst0 = PipaVerse.VegetacaoChao.UltInstancias; comp.DistanciaCapim = dc;
      comp.DistanciaCapim = 30f; double cap30 = Tempo(cam, rt, tx); comp.DistanciaCapim = dc;
      sb.AppendLine($"   diag {a[0]}: com={com:F2} semSombra={semSombra:F2} soCapim(semGrama)={soCapim:F2} vegZeroInst={nada:F2}(inst {nInst0}) capim30m={cap30:F2} semComp={sem:F2}");
      sb.AppendLine($"{a[0]}\t{ni}\t{nt}\t{nl}\t{com:F2}\t{sem:F2}\t{com - sem:F2}\t{lit:F2}\t{com - lit:F2}");
    }
    cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tx); Object.DestroyImmediate(go);
    // memória
    long mt = 0; var sm = new System.Text.StringBuilder();
    foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/PipaVerse/Cenario/ReeloCity/Vegetacao_G1/Texturas" })) {
      var t = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(g)); long m = Profiler.GetRuntimeMemorySizeLong(t); mt += m; sm.Append($"{t.name} {t.width}x{t.height} {t.format} {m / 1048576f:F1}MB; "); }
    long mm = 0; foreach (var tp in comp.Tipos) { mm += Profiler.GetRuntimeMemorySizeLong(tp.Perto) + Profiler.GetRuntimeMemorySizeLong(tp.Longe); }
    long mb = comp.Instancias ? comp.Instancias.bytes.Length : 0;
    // textura antiga do LN_piso (sai do chão; pode continuar carregada se outro material usar)
    var antigos = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/PipaVerse/Cenario/ReeloCity/Texturas/u_Tiles139_2K-JPG_Color.jpg");
    sb.AppendLine($"MEMORIA texturas_G1={mt / 1048576f:F1}MB malhas={mm / 1048576f:F2}MB instancias_arquivo={mb / 1048576f:F2}MB matrizes_CPU~{(mb / 21) * 64 / 1048576f:F1}MB | {sm}");
    sb.AppendLine($"GPU: {SystemInfo.graphicsDeviceName} {SystemInfo.graphicsMemorySize}MB; cena suja antes={sujaAntes} depois={UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty}");
    File.WriteAllText(G + "dados/medicao.tsv", sb.ToString());
    return sb.ToString().Replace("\t", " | ").Replace("\n", " // ");
  }
}
