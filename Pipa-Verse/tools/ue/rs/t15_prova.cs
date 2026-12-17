// 18/11/2026 T15 — PROVA do nome em tinta na etiqueta laranja dos cartões de fala (Eduardo: "Pode trocar").
// Rodar com o Play aberto e a cidade carregada (db_entrar_cidade + db_modo_livre): bash rs.sh t15_prova.cs 60, e ler
// tools/pedidos_2026-11-18b/t15_nome_balao/prova_resumo.txt (~15 s depois). Em 1920x1080: abre a fala do Digo (cartão "fala_canto"),
// fotografa e grava o retângulo da etiqueta em px; depois a fala de quem não está na cena (cartão "dialogo") e a pergunta (EscolhaUI).
// A cor do texto de cada etiqueta (fala_canto, dialogo, escolha_historia, balão) é lida dos componentes. O contraste nos pixels é
// medido depois por tools/pedidos_2026-11-18b/t15_nome_balao/medir_contraste.py.
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-18b/t15_nome_balao/";
  const string FOTOS = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-18b/t15/";
  const string TEXTO_DIGO = "Tu tá estranho hoje, hein. Parece que esqueceu até o caminho da praça.";
  static double t0; static int fase, iCaso; static System.Text.StringBuilder resumo; static GameObject digoFalso; static int gv0 = -1;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    PipaVerse.Demo.EstadoDemo.SemGravar = true;
    System.IO.Directory.CreateDirectory(FOTOS);
    typeof(PipaVerse.Jogo).GetField("revisaoFotos", F)?.SetValue(J, true);
    iCaso = 0; fase = 0; resumo = new System.Text.StringBuilder(); t0 = EditorApplication.timeSinceStartup;
    EditorApplication.update -= Passo; EditorApplication.update += Passo;
    return "prova t15 começou; resultado em " + PASTA + "prova_resumo.txt";
  }
  static PipaVerse.Jogo J => Object.FindFirstObjectByType<PipaVerse.Jogo>();
  static PipaVerse.Demo.Dialogo D => J.GetType().GetField("dialogo", F).GetValue(J) as PipaVerse.Demo.Dialogo;
  static void Passo() { try { Passo_(); } catch (System.Exception e) { EditorApplication.update -= Passo; resumo?.AppendLine("ERRO " + e); Gravar(); } }
  static void Gravar() => System.IO.File.WriteAllText(PASTA + "prova_resumo.txt", resumo?.ToString() ?? "");
  static void Prox(int f) { fase = f; t0 = EditorApplication.timeSinceStartup; }
  static void Passo_() {
    if (!Application.isPlaying) { EditorApplication.update -= Passo; resumo.AppendLine("saiu do Play"); Gravar(); return; }
    double dt = EditorApplication.timeSinceStartup - t0;
    if (fase == 0) { resumo.AppendLine("== " + Res(1920, 1080)); resumo.AppendLine(Cores()); Prox(1); return; }
    if (fase == 1 && dt > 0.8) { if (Screen.width != 1920 && dt < 6) return; Prox(2); return; }
    if (fase == 2) { resumo.AppendLine(Abrir(iCaso)); Prox(3); return; }
    if (fase == 3 && dt > 3.2) {
      string nome = new[] { "t15_digo_fala_canto", "t15_dialogo_continuar", "t15_escolha", "t15_balao" }[iCaso] + $"_{Screen.width}x{Screen.height}";
      resumo.AppendLine(Etiqueta(nome));
      ScreenCapture.CaptureScreenshot(FOTOS + nome + ".png"); Prox(4); return; }
    if (fase == 4 && dt > 0.8) {
      D.Cancelar(); Esc()?.Cancelar(); if (digoFalso != null) { Object.Destroy(digoFalso); digoFalso = null; }
      if (balao != null) { balao.Esconder(); balao = null; }
      iCaso++; if (iCaso < 4) { Prox(2); return; }
      EditorApplication.update -= Passo;
      if (gv0 >= 0) resumo.AppendLine("game view restaurada: " + Selecionar(gv0));
      typeof(PipaVerse.Jogo).GetField("revisaoFotos", F)?.SetValue(J, false);
      resumo.AppendLine("FIM"); Gravar(); }
  }
  static PipaVerse.Historia.EscolhaUI Esc() => Object.FindFirstObjectByType<PipaVerse.Historia.EscolhaUI>();
  static string Cores() {
    var sb = new System.Text.StringBuilder("cores dos nomes (componente Text):");
    var d = D;
    foreach (var n in new[] { "quemEl", "cantoQuem" }) { var t = typeof(PipaVerse.Demo.Dialogo).GetField(n, F).GetValue(d) as UnityEngine.UI.Text; sb.Append($" Dialogo.{n}=#{ColorUtility.ToHtmlStringRGB(t.color)}"); }
    var e = Esc(); if (e != null) { var t = e.GetType().GetField("quemEl", F)?.GetValue(e) as UnityEngine.UI.Text; sb.Append($" EscolhaUI.quemEl=#{(t != null ? ColorUtility.ToHtmlStringRGB(t.color) : "?")}"); } else sb.Append(" EscolhaUI=ausente");
    // balão dos moradores: cria um e lê a cor
    try {
      var m = typeof(PipaVerse.UI.BalaoCartoon).GetMethods(F).Where(x => x.Name == "Mostrar").ToArray();
      var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
      var mm = m.FirstOrDefault(x => x.GetParameters().Length >= 3);
      sb.Append(" | BalaoCartoon.Mostrar: " + (mm != null ? string.Join(",", mm.GetParameters().Select(p => p.ParameterType.Name + " " + p.Name)) : "?"));
    } catch (System.Exception ex) { sb.Append(" balão: " + ex.Message); }
    return sb.ToString(); }
  static string Abrir(int caso) {
    var d = D; d.Cancelar();
    if (caso == 0) {
      var orador = (Transform)typeof(PipaVerse.Demo.Dialogo).GetMethod("Orador", F).Invoke(null, new object[] { "Digo" });
      if (orador == null) { digoFalso = new GameObject("Digo"); digoFalso.transform.position = Object.FindFirstObjectByType<PipaVerse.Jogador>().transform.position + new Vector3(30f, 0f, 0f); }
      d.Falar(null, PipaVerse.Demo.Dialogo.F("Digo", TEXTO_DIGO));
      return "caso 0: fala do Digo (" + (orador != null ? "Digo da cena" : "Digo de teste a 30 m") + ")"; }
    if (caso == 1) { d.Falar(null, PipaVerse.Demo.Dialogo.F("Seu Zé da Banca", "Ô, chega mais! Hoje o vento tá bom demais lá na laje.")); return "caso 1: fala de quem não está na cena"; }
    if (caso == 2) {
      var e = Esc(); if (e != null) { e.Perguntar("Digo", "E aí, vai pra laje ou pra praça?", new[] { "Bora pra laje", "Melhor a praça" }, i => { }); return "caso 2: escolha da história (EscolhaUI)"; }
      d.Perguntar("Digo", "E aí, vai pra laje ou pra praça?", "Laje", () => { }, "Praça", () => { }); return "caso 2: sem EscolhaUI, pergunta do Dialogo"; }
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    balao = PipaVerse.UI.BalaoCartoon.Mostrar(j.transform, "Ô, chega mais que o vento tá bom!", 8f, "Marreco");
    return "caso 3: balão de morador em cima da cabeça (BalaoCartoon), na cabeça do jogador"; }
  static PipaVerse.UI.BalaoCartoon balao;
  static Rect R(RectTransform rt) { var c = new Vector3[4]; rt.GetWorldCorners(c); return Rect.MinMaxRect(c[0].x, c[0].y, c[2].x, c[2].y); }
  static string Etiqueta(string nome) {
    Canvas.ForceUpdateCanvases();
    foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) {
      if (!c.isRootCanvas) continue;
      foreach (var card in new[] { "fala_canto", "dialogo", "escolha_historia" }) {
        var t = c.transform.Find(card); if (t == null || !t.gameObject.activeInHierarchy) continue;
        var tag = t.Find("nome") as RectTransform; var q = tag?.Find("quem")?.GetComponent<UnityEngine.UI.Text>(); var img = tag?.GetComponent<UnityEngine.UI.Graphic>();
        if (tag == null || q == null) continue;
        var r = R(tag);
        // linha que o medidor lê: retângulo em px a partir do ALTO da imagem
        return $"{nome}: cartão '{card}' texto='{q.text}' cor do texto=#{ColorUtility.ToHtmlStringRGB(q.color)} fundo=#{ColorUtility.ToHtmlStringRGB(img.color)} " +
               $"ETIQUETA_PX {nome}.png {r.xMin:0} {Screen.height - r.yMax:0} {r.xMax:0} {Screen.height - r.yMin:0} (x0 y0 x1 y1, y do alto) canvas={c.renderMode}"; } }
    if (balao != null) {
      var tag = balao.transform.Find("nome") as RectTransform; var q = tag?.Find("quem")?.GetComponent<UnityEngine.UI.Text>(); var c = balao.GetComponentInParent<Canvas>().rootCanvas;
      if (tag != null && q != null) { var r = R(tag); return $"{nome}: balão texto='{q.text}' cor do texto=#{ColorUtility.ToHtmlStringRGB(q.color)} fundo=#{ColorUtility.ToHtmlStringRGB(tag.GetComponent<UnityEngine.UI.Graphic>().color)} " +
        $"ETIQUETA_PX {nome}.png {r.xMin:0} {Screen.height - r.yMax:0} {r.xMax:0} {Screen.height - r.yMin:0} (x0 y0 x1 y1, y do alto) canvas={c.renderMode}"; } }
    return nome + ": NENHUM CARTÃO DE FALA ATIVO"; }
  static object Grupo() {
    var gvs = typeof(Editor).Assembly.GetType("UnityEditor.GameViewSizes");
    var inst = typeof(ScriptableSingleton<>).MakeGenericType(gvs).GetProperty("instance").GetValue(null);
    return gvs.GetProperty("currentGroup").GetValue(inst); }
  static EditorWindow Gv() { var t = typeof(Editor).Assembly.GetType("UnityEditor.GameView"); return Resources.FindObjectsOfTypeAll(t).Cast<EditorWindow>().FirstOrDefault(); }
  static string Res(int w, int h) {
    var g = Grupo(); var gt = g.GetType(); var gv = Gv(); if (gv == null) return "sem Game view";
    var p = gv.GetType().GetProperty("selectedSizeIndex", F); gv0 = (int)p.GetValue(gv);
    int n = (int)gt.GetMethod("GetTotalCount").Invoke(g, null); int idx = -1;
    for (int i = 0; i < n; i++) { var s = gt.GetMethod("GetGameViewSize").Invoke(g, new object[] { i }); var st = s.GetType();
      if ((int)st.GetProperty("width").GetValue(s) == w && (int)st.GetProperty("height").GetValue(s) == h && st.GetProperty("sizeType").GetValue(s).ToString() == "FixedResolution") { idx = i; break; } }
    if (idx < 0) return "sem tamanho 1920x1080 na Game view";
    return Selecionar(idx) + $" (era {gv0})"; }
  static string Selecionar(int idx) {
    var gv = Gv(); var p = gv.GetType().GetProperty("selectedSizeIndex", F); p.SetValue(gv, idx);
    var cb = gv.GetType().GetMethod("SizeSelectionCallback", F); if (cb != null) cb.Invoke(gv, new object[] { idx, null });
    gv.Repaint(); return $"game view índice {idx}"; }
}
