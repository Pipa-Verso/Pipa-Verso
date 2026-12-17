// t30_prova2 (12/11 Fase B, rodada 2): fecha o diálogo e só mede com o nome visível (alfa >= 0,9). Saída prova2_resumo.txt.
// 12/11/2026 t30 — PROVA do nome da área (Eduardo: "a escrita da área tá ficando por cima das outras coisas, tá bugado").
// Rodar com o Play aberto e a cidade carregada: bash rs.sh t30_prova.cs 60 — e ler tools/agentes_12-11/t30_texto_area/prova_resumo.txt
// (≈25 s depois). Fotos em t30_texto_area/fotos/t30_depois_<W>x<H>_<zona>.png; mede em cada uma as sobreposições do nome com o HUD.
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection; using System.Collections.Generic;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t30_texto_area/";
  static double t0; static int fase; static string foto;
  // Prova (FASE B): roda dentro de um Play com a cidade carregada; não entra/sai do Play. Para cada resolução: Game view em W×H,
  // tira o jogador da zona, entra na zona, espera 1,6 s, mede o nome × todo o HUD visível (e onde o nome antigo ficaria) e fotografa.
  static readonly (int w, int h, string zona, float x, float z)[] PASSOS = {
    (1920, 1080, "T11", 361.36f, 291.94f), (1920, 1200, "T11", 361.36f, 291.94f), (2560, 1080, "T11", 361.36f, 291.94f),
    (1280, 720, "T11", 361.36f, 291.94f), (1280, 720, "T3", 413.9f, 480.65f) };
  static int i; static Vector3 volta; static System.Text.StringBuilder resumo;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    if (System.IO.File.Exists(PASTA + "t30_gv.txt")) System.IO.File.Delete(PASTA + "t30_gv.txt");
    volta = Object.FindFirstObjectByType<PipaVerse.Jogador>().transform.position;
    i = 0; fase = -1; resumo = new System.Text.StringBuilder(); t0 = EditorApplication.timeSinceStartup;
    resumo.AppendLine("rodada 2: diálogo aberto no início=" + FecharDialogo());
    EditorApplication.update -= Passo; EditorApplication.update += Passo;
    return "prova t30 começou (~25 s); resultado em " + PASTA + "prova2_resumo.txt";
  }
  static void Tel(float x, float z) {
    var jog = Object.FindFirstObjectByType<PipaVerse.Jogador>(); int mask = ~((1<<8)|(1<<9)|(1<<10)|(1<<11)|(1<<12)); float y = 0.2f;
    if (Physics.Raycast(new Vector3(x, 120f, z), Vector3.down, out var h, 200f, mask, QueryTriggerInteraction.Ignore)) y = h.point.y + 0.05f;
    jog.Teleportar(new Vector3(x, y, z));
  }
  static void Passo() { try { Passo_(); } catch (System.Exception e) { EditorApplication.update -= Passo; resumo?.AppendLine("ERRO " + e); System.IO.File.WriteAllText(PASTA + "prova2_resumo.txt", resumo?.ToString()); } }
  static void Passo_() {
    if (!Application.isPlaying) { EditorApplication.update -= Passo; return; }
    double dt = EditorApplication.timeSinceStartup - t0; var p = PASSOS[i];
    if (fase == -1) { resumo.AppendLine($"{p.w}x{p.h} {p.zona}: " + Res(p.w, p.h)); fase = 0; t0 = EditorApplication.timeSinceStartup; return; }
    if (fase == 0 && dt > 0.8) { Tel(p.x + 60f, p.z + 60f); fase = 1; t0 = EditorApplication.timeSinceStartup; return; }
    if (fase == 1 && dt > 0.8) { Tel(p.x, p.z); fase = 2; t0 = EditorApplication.timeSinceStartup; return; }
    if (fase == 2 && PipaVerse.Demo.Dialogo.EmConversa) FecharDialogo();
    if (fase == 2 && dt > 1.6 && (Alfa() >= 0.9f || dt > 4.0)) {
      resumo.AppendLine($"  alfa do nome na medida = {Alfa():F2} (EmConversa={PipaVerse.Demo.Dialogo.EmConversa})" + (Alfa() < 0.9f ? " → MEDIDA INVÁLIDA (nome invisível)" : ""));
      foto = $"t30_r2_{p.w}x{p.h}_{p.zona}";
      var m = Medir(); System.IO.File.WriteAllText(PASTA + "medida2_" + foto + ".txt", m);
      foreach (var l in m.Split((char)10)) if (l.StartsWith("tela") || l.StartsWith("NOME") || l.StartsWith("ANTIGO") || l.StartsWith("SOBREPOE") || l.StartsWith("(antes)") || l.StartsWith("gráficos")) resumo.AppendLine("  " + l.TrimEnd());
      ScreenCapture.CaptureScreenshot(PASTA + "fotos/" + foto + ".png");
      fase = 3; t0 = EditorApplication.timeSinceStartup; return; }
    if (fase == 3 && dt > 0.7) {
      i++; fase = -1; t0 = EditorApplication.timeSinceStartup;
      if (i >= PASSOS.Length) {
        EditorApplication.update -= Passo;
        try { var s0 = System.IO.File.ReadAllText(PASTA + "t30_gv.txt").Trim(); resumo.AppendLine("restaurado: " + Selecionar(int.Parse(s0))); } catch (System.Exception e) { resumo.AppendLine("restaurar: " + e.Message); }
        Object.FindFirstObjectByType<PipaVerse.Jogador>().Teleportar(volta);
        resumo.AppendLine("FIM"); System.IO.File.WriteAllText(PASTA + "prova2_resumo.txt", resumo.ToString());
      } } }
  static bool FecharDialogo() {
    var jg = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jg == null) return false;
    var d = typeof(PipaVerse.Jogo).GetField("dialogo", F)?.GetValue(jg) as PipaVerse.Demo.Dialogo;
    bool a = d != null && d.Ativo; if (a) d.Cancelar(); return a; }
  static float Alfa() {
    var tipo = System.Type.GetType("PipaVerse.GTA4.NomeAreaHud, Assembly-CSharp"); var m = tipo?.GetMethod("Medir", F);
    var txt = m != null ? (string)m.Invoke(null, null) : ""; var mm = System.Text.RegularExpressions.Regex.Match(txt, @"alfa ([0-9]+[,.][0-9]+)");
    return mm.Success ? float.Parse(mm.Groups[1].Value.Replace(",", "."), System.Globalization.CultureInfo.InvariantCulture) : -1f; }
  static Rect R(RectTransform rt) { var c = new Vector3[4]; rt.GetWorldCorners(c); return Rect.MinMaxRect(c[0].x, c[0].y, c[2].x, c[2].y); }
  static string Caminho(Transform t) { var s = t.name; for (int i = 0; i < 3 && t.parent != null; i++) { t = t.parent; s = t.name + "/" + s; } return s; }
  static string Medir() {
    var sb = new System.Text.StringBuilder();
    var tipo = System.Type.GetType("PipaVerse.GTA4.NomeAreaHud, Assembly-CSharp");
    var m = tipo?.GetMethod("Medir", F); sb.AppendLine(m != null ? (string)m.Invoke(null, null) : "NomeAreaHud.Medir não existe (código antigo)");
    // retângulos que o texto do nome ocupa de verdade (largura do texto, não a caixa)
    var meus = new List<(string, Rect)>(); Canvas meu = null;
    foreach (var t in Object.FindObjectsByType<UnityEngine.UI.Text>(FindObjectsSortMode.None)) {
      if (t.canvas == null || t.canvas.name != "NomeArea" || !t.isActiveAndEnabled || string.IsNullOrEmpty(t.text)) continue;
      meu = t.canvas; var r = R(t.rectTransform); float w = Mathf.Min(r.width, t.preferredWidth * t.canvas.scaleFactor);
      meus.Add((t.name + "[" + t.text + "]", new Rect(r.xMin, r.yMin, w, r.height)));
    }
    if (meu == null) { sb.AppendLine("nome da área: uGUI não encontrado (IMGUI antigo: canto inf. direito, x até 92,9 % da largura, y 87,2 %/91,2 % de cima)"); }
    foreach (var (n, r) in meus) sb.AppendLine($"NOME {n}: x {r.xMin:F0}..{r.xMax:F0} y {r.yMin:F0}..{r.yMax:F0}");
    // ANTES (código antigo, IMGUI): mesmo texto, alinhado à direita em 0,929·W, centro em 0,872·H (bairro) e 0,912·H (rua) de cima
    var antigos = new List<(string, Rect)>();
    if (meus.Count > 0) {
      var fonte = PipaVerse.UI.Pv.Titulo; float W = Screen.width, H = Screen.height;
      void Antigo(string txt, float y, float alt) {
        var gen = new TextGenerator(); var cfg = new TextGenerationSettings { font = fonte, fontSize = Mathf.RoundToInt(alt * H), scaleFactor = 1f, color = Color.white, generationExtents = new Vector2(9999, 999), pivot = Vector2.zero, horizontalOverflow = HorizontalWrapMode.Overflow, verticalOverflow = VerticalWrapMode.Overflow, richText = false, updateBounds = true };
        float w = gen.GetPreferredWidth(txt, cfg); float yc = H - y * H;   // y de baixo
        antigos.Add(("ANTIGO[" + txt + "]", Rect.MinMaxRect(0.929f * W - w, yc - alt * H * 0.6f, 0.929f * W, yc + alt * H * 0.6f))); }
      foreach (var (n, _) in meus) { var txt = n.Substring(n.IndexOf('[') + 1).TrimEnd(']'); if (n.StartsWith("bairro")) Antigo(txt, 0.872f, 0.042f); else Antigo(txt, 0.912f, 0.026f); }
      foreach (var (n, r) in antigos) sb.AppendLine($"{n}: x {r.xMin:F0}..{r.xMax:F0} y {r.yMin:F0}..{r.yMax:F0}");
    }
    int bateAntigo = 0;
    // todo gráfico visível de HUD (overlay) de outros canvases
    int n_ = 0, bate = 0; var lista = new System.Text.StringBuilder();
    foreach (var g in Object.FindObjectsByType<UnityEngine.UI.Graphic>(FindObjectsSortMode.None)) {
      if (!g.isActiveAndEnabled || g.canvas == null || g.canvas == meu || g.canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
      if (g.color.a < 0.02f || g.canvasRenderer.GetInheritedAlpha() < 0.02f) continue;
      var grupos = g.GetComponentsInParent<CanvasGroup>(); float al = 1f; foreach (var cg in grupos) al *= cg.alpha; if (al < 0.02f) continue;
      var r = R(g.rectTransform); if (r.width < 1f || r.height < 1f) continue;
      if (r.width >= Screen.width * 0.98f && r.height >= Screen.height * 0.98f) continue;   // véu de tela inteira
      n_++;
      if (r.yMin > Screen.height * 0.5f || r.xMax > Screen.width * 0.0f) lista.AppendLine($"  {Caminho(g.transform)} x {r.xMin:F0}..{r.xMax:F0} y {r.yMin:F0}..{r.yMax:F0}");
      foreach (var (mn, mr) in meus) if (mr.Overlaps(r)) { bate++; sb.AppendLine($"SOBREPOE {mn} x {Caminho(g.transform)} ({r.xMin:F0}..{r.xMax:F0}, {r.yMin:F0}..{r.yMax:F0})"); }
      foreach (var (mn, mr) in antigos) if (mr.Overlaps(r)) { bateAntigo++; sb.AppendLine($"(antes) SOBREPUNHA {mn} x {Caminho(g.transform)} ({r.xMin:F0}..{r.xMax:F0}, {r.yMin:F0}..{r.yMax:F0})"); }
    }
    sb.AppendLine($"gráficos de HUD visíveis: {n_}; sobreposições com o nome NOVO: {bate}; com o nome na posição ANTIGA: {bateAntigo}");
    sb.AppendLine("HUD visível:"); sb.Append(lista);
    return sb.ToString();
  }
  // ---- Game view
  static object Grupo() {
    var gvs = typeof(Editor).Assembly.GetType("UnityEditor.GameViewSizes");
    var inst = typeof(ScriptableSingleton<>).MakeGenericType(gvs).GetProperty("instance").GetValue(null);
    return gvs.GetProperty("currentGroup").GetValue(inst);
  }
  static EditorWindow Gv() { var t = typeof(Editor).Assembly.GetType("UnityEditor.GameView"); return Resources.FindObjectsOfTypeAll(t).Cast<EditorWindow>().FirstOrDefault(); }
  static string Res(int w, int h) {
    var g = Grupo(); var gt = g.GetType(); var gv = Gv(); if (gv == null) return "sem Game view";
    var p = gv.GetType().GetProperty("selectedSizeIndex", F);
    if (!System.IO.File.Exists(PASTA + "t30_gv.txt")) System.IO.File.WriteAllText(PASTA + "t30_gv.txt", p.GetValue(gv).ToString());
    int n = (int)gt.GetMethod("GetTotalCount").Invoke(g, null); int idx = -1;
    for (int i = 0; i < n; i++) { var s = gt.GetMethod("GetGameViewSize").Invoke(g, new object[] { i }); var st = s.GetType();
      if ((int)st.GetProperty("width").GetValue(s) == w && (int)st.GetProperty("height").GetValue(s) == h && st.GetProperty("sizeType").GetValue(s).ToString() == "FixedResolution") { idx = i; break; } }
    if (idx < 0) {
      var tSize = typeof(Editor).Assembly.GetType("UnityEditor.GameViewSize"); var tTipo = typeof(Editor).Assembly.GetType("UnityEditor.GameViewSizeType");
      var novo = System.Activator.CreateInstance(tSize, System.Enum.Parse(tTipo, "FixedResolution"), w, h, $"t30 {w}x{h}");
      gt.GetMethod("AddCustomSize").Invoke(g, new[] { novo }); idx = (int)gt.GetMethod("GetTotalCount").Invoke(g, null) - 1; }
    return Selecionar(idx);
  }
  static string Selecionar(int idx) {
    var gv = Gv(); var p = gv.GetType().GetProperty("selectedSizeIndex", F); p.SetValue(gv, idx);
    var cb = gv.GetType().GetMethod("SizeSelectionCallback", F); if (cb != null) cb.Invoke(gv, new object[] { idx, null });
    gv.Repaint(); return $"game view índice {idx}; tela {Screen.width}x{Screen.height}";
  }
}
