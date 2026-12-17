// 18/11/2026 T12 — PROVA da legenda/diálogo embaixo (Eduardo: "tem que ficar em baixo centralizado na horizontal com o gps e na
// vertical com toda a tela"). Rodar com o Play aberto e a cidade carregada (db_entrar_cidade + db_modo_livre): bash rs.sh <este> 60,
// e ler tools/pedidos_2026-11-18b/t12_legenda_baixo/prova_resumo.txt (~45 s depois).
// Para cada resolução: abre a fala do Digo no cartão "fala_canto" (o do print do Eduardo) e depois a fala de quem não está na cena
// (cartão "dialogo", com o botão Continuar); mede em px o centro do cartão × centro da tela (x) e × centro do GPS (y), a sobreposição
// com o HUD visível e com o arco das manobras (ligado só durante a medida, desligado antes da foto) e fotografa a Game view.
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-18b/t12_legenda_baixo/";
  const string FOTOS = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-18b/t12/";
  static readonly (int w, int h, string n)[] RES = { (1920, 1080, "16x9"), (1600, 900, "16x9"), (1366, 768, "16x9"), (1680, 1050, "16x10"), (1024, 768, "4x3") };
  const string TEXTO_DIGO = "Tu tá estranho hoje, hein. Parece que esqueceu até o caminho da praça.";
  const string TEXTO_LONGO = "Ô, chega mais! Hoje o vento tá bom demais lá na laje, e a molecada já tá toda lá em cima esperando tu aparecer com a pipa nova.";
  static double t0; static int fase, iRes, iCaso; static System.Text.StringBuilder resumo; static GameObject digoFalso; static int ok, falhas;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    PipaVerse.Demo.EstadoDemo.SemGravar = true;
    System.IO.Directory.CreateDirectory(FOTOS);
    if (System.IO.File.Exists(PASTA + "gv.txt")) System.IO.File.Delete(PASTA + "gv.txt");
    typeof(PipaVerse.Jogo).GetField("revisaoFotos", F)?.SetValue(J, true);   // tira o "Clique para jogar" (Game view sem foco)
    iRes = 0; iCaso = 0; fase = 0; ok = falhas = 0; resumo = new System.Text.StringBuilder(); t0 = EditorApplication.timeSinceStartup;
    EditorApplication.update -= Passo; EditorApplication.update += Passo;
    return "prova t12 começou (~45 s); resultado em " + PASTA + "prova_resumo.txt";
  }
  static PipaVerse.Jogo J => Object.FindFirstObjectByType<PipaVerse.Jogo>();
  static PipaVerse.Demo.Dialogo D => J.GetType().GetField("dialogo", F).GetValue(J) as PipaVerse.Demo.Dialogo;
  static void Passo() { try { Passo_(); } catch (System.Exception e) { EditorApplication.update -= Passo; resumo?.AppendLine("ERRO " + e); Gravar(); } }
  static void Gravar() => System.IO.File.WriteAllText(PASTA + "prova_resumo.txt", resumo?.ToString() ?? "");
  static void Prox(int f) { fase = f; t0 = EditorApplication.timeSinceStartup; }
  static void Passo_() {
    if (!Application.isPlaying) { EditorApplication.update -= Passo; resumo.AppendLine("saiu do Play"); Gravar(); return; }
    double dt = EditorApplication.timeSinceStartup - t0; var r = RES[iRes];
    if (fase == 0) { resumo.AppendLine($"== {r.w}x{r.h} ({r.n}): " + Res(r.w, r.h)); Prox(1); return; }
    if (fase == 1 && dt > 0.8) {
      if (Screen.width != r.w || Screen.height != r.h) { if (dt > 6) { resumo.AppendLine($"   tela ficou {Screen.width}x{Screen.height}"); Prox(2); } return; }
      Prox(2); return; }
    if (fase == 2) { resumo.AppendLine("   " + Abrir(iCaso)); Prox(3); return; }
    if (fase == 3 && dt > 3.2) {   // texto já todo escrito (45 letras/s)
      string nome = $"t12_{(iCaso == 0 ? "digo_fala_canto" : "dialogo_continuar")}_{Screen.width}x{Screen.height}";
      resumo.AppendLine("   " + Medir(nome));
      ScreenCapture.CaptureScreenshot(FOTOS + nome + ".png"); Prox(4); return; }
    if (fase == 4 && dt > 0.7) {
      D.Cancelar(); if (digoFalso != null) { Object.Destroy(digoFalso); digoFalso = null; }
      iCaso++; if (iCaso < 2) { Prox(2); return; }
      iCaso = 0; iRes++; if (iRes < RES.Length) { Prox(0); return; }
      EditorApplication.update -= Passo;
      try { var s0 = System.IO.File.ReadAllText(PASTA + "gv.txt").Trim(); resumo.AppendLine("game view restaurada: " + Selecionar(int.Parse(s0))); } catch (System.Exception e) { resumo.AppendLine("restaurar: " + e.Message); }
      typeof(PipaVerse.Jogo).GetField("revisaoFotos", F)?.SetValue(J, false);
      resumo.AppendLine($"FIM: {ok} medidas dentro, {falhas} fora"); Gravar(); }
  }
  static string Abrir(int caso) {
    var d = D; d.Cancelar();
    if (caso == 0) {
      // a fala do Digo fora da missão (ou longe) vai para o cartão "fala_canto" — o caso da foto do Eduardo
      var orador = (Transform)typeof(PipaVerse.Demo.Dialogo).GetMethod("Orador", F).Invoke(null, new object[] { "Digo" });
      string quem = orador != null ? "Digo da cena" : "Digo de teste (vazio a 30 m)";
      if (orador == null) { digoFalso = new GameObject("Digo"); digoFalso.transform.position = Object.FindFirstObjectByType<PipaVerse.Jogador>().transform.position + new Vector3(30f, 0f, 0f); }
      d.Falar(null, PipaVerse.Demo.Dialogo.F("Digo", TEXTO_DIGO));
      return $"fala do Digo ({quem}, EmMissao={PipaVerse.Historia.MotorHistoria.EmMissao})";
    }
    d.Falar(null, PipaVerse.Demo.Dialogo.F("Seu Zé da Banca", TEXTO_LONGO));   // quem não está na cena → cartão "dialogo"
    return "fala de quem não está na cena (cartão com Continuar), texto de 3 linhas";
  }
  static Rect R(RectTransform rt) { var c = new Vector3[4]; rt.GetWorldCorners(c); return Rect.MinMaxRect(c[0].x, c[0].y, c[2].x, c[2].y); }
  static RectTransform Filho(string nome) {
    foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) if (c.isRootCanvas && c.transform.Find(nome) is RectTransform t && t.gameObject.activeInHierarchy) return t;
    return null; }
  static string Medir(string nome) {
    Canvas.ForceUpdateCanvases();
    var card = Filho("fala_canto") ?? Filho("dialogo");
    if (card == null) { falhas++; return nome + ": NENHUM CARTÃO DE FALA ATIVO"; }
    var gps = Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None).FirstOrDefault(t => t.name == "minimapa_aro" && t.gameObject.activeInHierarchy)
           ?? Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None).FirstOrDefault(t => t.name == "minimapa");
    float sw = Screen.width, sh = Screen.height; var rc = R(card); var rg = gps != null ? R(gps) : new Rect();
    float dx = rc.center.x - sw / 2f, dy = gps != null ? rc.center.y - rg.center.y : float.NaN;
    // texto cortado?
    int cortado = 0; foreach (var t in card.GetComponentsInChildren<UnityEngine.UI.Text>(false)) if (t.preferredHeight > t.rectTransform.rect.height + 1.5f && t.horizontalOverflow == HorizontalWrapMode.Wrap) cortado++;
    // HUD visível por baixo (fora do próprio cartão)
    string bate = ""; int nb = 0;
    foreach (var g in Object.FindObjectsByType<UnityEngine.UI.Graphic>(FindObjectsSortMode.None)) {
      if (!g.isActiveAndEnabled || g.transform.IsChildOf(card) || g.canvas == null || g.color.a < 0.05f) continue;
      var cg = g.GetComponentInParent<CanvasGroup>(); if (cg != null && cg.alpha < 0.05f) continue;
      var rr = R(g.rectTransform); if (rr.width < 2 || rr.height < 2 || rr.width > sw * 0.95f) continue;
      if (rr.Overlaps(rc)) { nb++; if (nb <= 6) bate += g.name + "(" + g.transform.parent?.name + ") "; } }
    // arco das manobras (aparece de bike/skate/empinando): liga só para medir
    string arco = "sem barra";
    var barra = Object.FindFirstObjectByType<PipaVerse.UI.BarraManobras>();
    if (barra != null && barra.GetType().GetField("raiz", F)?.GetValue(barra) is RectTransform raiz) {
      bool era = raiz.gameObject.activeSelf; raiz.gameObject.SetActive(true); Canvas.ForceUpdateCanvases();
      float folga = float.PositiveInfinity; int bateArco = 0;
      foreach (Transform v in raiz) { if (!v.name.StartsWith("vaga") && v.name != "aviso_trocar") continue; var rv = R((RectTransform)v);
        if (rv.Overlaps(rc)) bateArco++; else if (rv.yMin < rc.yMax && rv.yMax > rc.yMin) folga = Mathf.Min(folga, rv.xMin - rc.xMax); }
      raiz.gameObject.SetActive(era);
      arco = $"arco das manobras: bate={bateArco}, folga até a vaga mais perto={folga:0} px"; if (bateArco > 0) nb++; }
    float folgaGps = gps != null ? rg.xMin - rc.xMax : float.NaN;
    bool dentro = Mathf.Abs(dx) <= 1f && Mathf.Abs(dy) <= 1f && nb == 0 && cortado == 0 && folgaGps > 0;
    if (dentro) ok++; else falhas++;
    return $"{nome}: cartão '{card.name}' x {rc.xMin:0}..{rc.xMax:0} y(de baixo) {rc.yMin:0}..{rc.yMax:0} ({rc.width:0}x{rc.height:0} px) | " +
      $"centro do cartão ({rc.center.x:0.0}, {rc.center.y:0.0}) × centro da tela x {sw / 2f:0.0} → Δx={dx:0.0} px | centro do GPS y {rg.center.y:0.0} → Δy={dy:0.0} px | " +
      $"folga cartão→GPS {folgaGps:0} px | HUD por baixo={nb} {bate}| {arco} | textos cortados={cortado} | {(dentro ? "OK" : "FORA")}";
  }
  // ---- Game view (o mesmo do t3/t30)
  static object Grupo() {
    var gvs = typeof(Editor).Assembly.GetType("UnityEditor.GameViewSizes");
    var inst = typeof(ScriptableSingleton<>).MakeGenericType(gvs).GetProperty("instance").GetValue(null);
    return gvs.GetProperty("currentGroup").GetValue(inst); }
  static EditorWindow Gv() { var t = typeof(Editor).Assembly.GetType("UnityEditor.GameView"); return Resources.FindObjectsOfTypeAll(t).Cast<EditorWindow>().FirstOrDefault(); }
  static string Res(int w, int h) {
    var g = Grupo(); var gt = g.GetType(); var gv = Gv(); if (gv == null) return "sem Game view";
    var p = gv.GetType().GetProperty("selectedSizeIndex", F);
    if (!System.IO.File.Exists(PASTA + "gv.txt")) System.IO.File.WriteAllText(PASTA + "gv.txt", p.GetValue(gv).ToString());
    int n = (int)gt.GetMethod("GetTotalCount").Invoke(g, null); int idx = -1;
    for (int i = 0; i < n; i++) { var s = gt.GetMethod("GetGameViewSize").Invoke(g, new object[] { i }); var st = s.GetType();
      if ((int)st.GetProperty("width").GetValue(s) == w && (int)st.GetProperty("height").GetValue(s) == h && st.GetProperty("sizeType").GetValue(s).ToString() == "FixedResolution") { idx = i; break; } }
    if (idx < 0) {
      var tSize = typeof(Editor).Assembly.GetType("UnityEditor.GameViewSize"); var tTipo = typeof(Editor).Assembly.GetType("UnityEditor.GameViewSizeType");
      var novo = System.Activator.CreateInstance(tSize, System.Enum.Parse(tTipo, "FixedResolution"), w, h, $"t12 {w}x{h}");
      gt.GetMethod("AddCustomSize").Invoke(g, new[] { novo }); idx = (int)gt.GetMethod("GetTotalCount").Invoke(g, null) - 1; }
    return Selecionar(idx); }
  static string Selecionar(int idx) {
    var gv = Gv(); var p = gv.GetType().GetProperty("selectedSizeIndex", F); p.SetValue(gv, idx);
    var cb = gv.GetType().GetMethod("SizeSelectionCallback", F); if (cb != null) cb.Invoke(gv, new object[] { idx, null });
    gv.Repaint(); return $"game view índice {idx}"; }
}
