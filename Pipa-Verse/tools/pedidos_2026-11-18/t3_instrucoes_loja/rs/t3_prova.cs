// 18/11/2026 tarefa 3 — PROVA da dica "como comprar" das lojas no Play (Eduardo: "tinha que aparecer do lado, não trancando a tela").
// Rodar com o Play aberto e a cidade carregada (db_entrar_cidade + db_modo_livre): bash rs.sh <este> 60, e ler prova_resumo.txt
// (≈60 s depois). Para cada loja (pipas, roupas, barbearia, bicicletaria, skate): leva o jogador para dentro, espera o Jogo ver a loja,
// mostra a dica real (Jogo.CartaoInstrucaoLoja) e, em 1600x900 e 1280x720, mede a dica × tela/HUD e fotografa a Game view.
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection; using System.Collections;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-18/t3_instrucoes_loja/";
  const string FOTOS = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-18/t3/";
  static readonly string[] LOJAS = { "pipas", "roupas", "barbearia", "bicicletaria", "skate" };
  static readonly (int w, int h)[] RES = { (1600, 900), (1280, 720) };
  static bool reentrou, nomeFeito; static int cortes; static bool avisouBalao;
  static bool Falando() { var j = J; var dlg = G(j, "dialogo") as PipaVerse.Demo.Dialogo; return (dlg != null && dlg.Ativo) || PipaVerse.Historia.MotorHistoria.EmCena; } static double t0; static int fase, iLoja, iRes; static Vector3 volta; static System.Text.StringBuilder resumo;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    PipaVerse.Demo.EstadoDemo.SemGravar = true;
    System.IO.Directory.CreateDirectory(FOTOS);
    if (System.IO.File.Exists(PASTA + "gv.txt")) System.IO.File.Delete(PASTA + "gv.txt");
    volta = Object.FindFirstObjectByType<PipaVerse.Jogador>().transform.position;
    typeof(PipaVerse.Jogo).GetField("revisaoFotos", F)?.SetValue(J, true);   // tira o "Clique para jogar" (a Game view sem foco), como a revisão de fotos
    iLoja = 0; iRes = 0; fase = 0; nomeFeito = false; resumo = new System.Text.StringBuilder(); t0 = EditorApplication.timeSinceStartup;
    EditorApplication.update -= Passo; EditorApplication.update += Passo;
    return "prova t3 começou (~70 s); resultado em " + PASTA + "prova_resumo.txt";
  }
  static PipaVerse.Jogo J => Object.FindFirstObjectByType<PipaVerse.Jogo>();
  static object G(object o, string n) => o.GetType().GetField(n, F)?.GetValue(o);
  static void Passo() { try { Passo_(); } catch (System.Exception e) { EditorApplication.update -= Passo; resumo?.AppendLine("ERRO " + e); Gravar(); } }
  static void Gravar() => System.IO.File.WriteAllText(PASTA + "prova_resumo.txt", resumo?.ToString() ?? "");
  static void Prox(int f) { fase = f; t0 = EditorApplication.timeSinceStartup; }
  static void Passo_() {
    if (!Application.isPlaying) { EditorApplication.update -= Passo; resumo.AppendLine("saiu do Play"); Gravar(); return; }
    double dt = EditorApplication.timeSinceStartup - t0; string loja = LOJAS[iLoja]; var j = J;
    if (fase == 0) { reentrou = false; Res(RES[0].w, RES[0].h); resumo.AppendLine($"== {loja}: " + Entrar(loja)); Prox(1); return; }
    if (fase == 1) {   // espera o Jogo enxergar a loja (lojaDicaAtual) e mostra a dica
      string atual = (string)G(j, "lojaDicaAtual");
      if (atual == loja && !(bool)G(j, "emTransicao")) {
        var ins = (PipaVerse.UI.InstrucaoLoja)typeof(PipaVerse.Jogo).GetMethod("CartaoInstrucaoLoja", F).Invoke(j, null);
        if (!ins.Ativo || ins.Loja != loja) ins.Mostrar(loja, false);
        resumo.AppendLine($"   jogo viu a loja em {dt:0.0} s; dica ativa={ins.Ativo}"); iRes = 0; Prox(2); return; }
      if (dt > 3 && !reentrou) { reentrou = true; resumo.AppendLine("   de novo: " + Entrar(loja)); }
      if (dt > 12) { resumo.AppendLine($"   FALHOU: o Jogo não viu a loja (lojaDicaAtual={atual}) — pula"); ProxLoja(); }
      return; }
    if (fase == 2) { resumo.AppendLine($"   {RES[iRes].w}x{RES[iRes].h}: " + Res(RES[iRes].w, RES[iRes].h)); Prox(3); return; }
    if (fase == 3 && dt > 1.0) {
      var ins = Object.FindFirstObjectByType<PipaVerse.UI.InstrucaoLoja>();
      if (ins != null && (!ins.Ativo || ins.Loja != loja)) ins.Mostrar(loja, false);   // o tempo dela pode ter acabado entre resoluções
      Prox(4); return; }
    if ((fase == 4 || fase == 7) && Falando()) { var dlg = G(j, "dialogo") as PipaVerse.Demo.Dialogo; if (dlg != null && dlg.Ativo) dlg.Cancelar(); cortes++; resumo.AppendLine("   (fala da missão por cima: fechada para a foto; a dica some durante falas, de propósito)"); Prox(fase == 4 ? 3 : 6); return; }
    if (fase == 4 && dt > 0.8 && (Screen.width != RES[iRes].w || Screen.height != RES[iRes].h)) { if (dt > 6) { resumo.AppendLine($"   tela ficou {Screen.width}x{Screen.height}"); Prox(5); } return; }
    if (fase == 4 && dt > 0.8 && dt < 12 && Object.FindFirstObjectByType<PipaVerse.UI.InstrucaoLoja>() is var iv && iv != null && iv.Cartao != null && !iv.Cartao.gameObject.activeSelf) {
      if (!avisouBalao) { avisouBalao = true; resumo.AppendLine($"   dica escondida agora (balão de fala por cima={PipaVerse.UI.BalaoCartoon.AlgumSobre(iv.Cartao)}): espera a fala acabar"); } return; }
    if (fase == 4 && dt > 0.8) { avisouBalao = false;
      string nome = $"t3_{loja}_{Screen.width}x{Screen.height}";
      resumo.AppendLine("   " + Medir(loja, nome));
      ScreenCapture.CaptureScreenshot(FOTOS + nome + ".png");
      Prox(5); return; }
    if (fase == 5 && dt > 0.7) {
      iRes++; if (iRes < RES.Length) { Prox(2); return; }
      if (loja == "pipas" && !nomeFeito) { nomeFeito = true; Res(1600, 900); PipaVerse.GTA4.NomeAreaHud.Mostrar("Vila Reelo", "Rua das Pipas"); Prox(6); return; }
      ProxLoja(); }
    if (fase == 6 && dt > 1.2 && Screen.width == 1600) {
      var ins = Object.FindFirstObjectByType<PipaVerse.UI.InstrucaoLoja>(); if (ins != null && (!ins.Ativo || ins.Loja != loja)) ins.Mostrar(loja, false);
      Prox(7); return; }
    if (fase == 7 && dt > 1.0) {
      string nome = $"t3_{loja}_{Screen.width}x{Screen.height}_com_nome_da_area";
      resumo.AppendLine("   " + Medir(loja, nome) + " | " + PipaVerse.GTA4.NomeAreaHud.Medir());
      ScreenCapture.CaptureScreenshot(FOTOS + nome + ".png"); Prox(8); return; }
    if (fase == 8 && dt > 0.7) ProxLoja(); }
  static void ProxLoja() {
    iLoja++; Prox(0);
    if (iLoja < LOJAS.Length) return;
    EditorApplication.update -= Passo;
    try { var s0 = System.IO.File.ReadAllText(PASTA + "gv.txt").Trim(); resumo.AppendLine("game view restaurada: " + Selecionar(int.Parse(s0))); } catch (System.Exception e) { resumo.AppendLine("restaurar: " + e.Message); }
    Object.FindFirstObjectByType<PipaVerse.Jogador>().Teleportar(volta);
    resumo.AppendLine("FIM"); Gravar(); }
  // ---- entrar na loja
  static string Entrar(string loja) {
    var j = J; var jog = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    if (loja == "bicicletaria" || loja == "skate") {
      var pontos = GameObject.Find("Pontos"); string pre = loja == "skate" ? "loja_skate_" : "loja_bikes_";
      Transform m = null; float dm = float.PositiveInfinity;
      foreach (Transform t in pontos.transform) if (t.name.StartsWith(pre)) { float d = (t.position - jog.transform.position).sqrMagnitude; if (d < dm) { dm = d; m = t; } }
      if (m == null) return "sem marcador " + pre;
      var alvo = m.TransformPoint(new Vector3(3.0f, 0f, -3.0f)); alvo.y = m.position.y + 0.08f;
      jog.Teleportar(alvo); return $"{m.name} em {alvo}"; }
    var lista = (IList)G(j, "lojasAndando");
    foreach (var l in lista) { var id = (string)G(l, "id"); if (id != loja) continue;
      var porta = (Transform)G(l, "porta"); var piso = (Bounds)G(l, "piso");
      var alvo = porta.position - porta.forward * 1.6f; alvo.y = piso.max.y + 0.05f;
      if (!piso.Contains(new Vector3(alvo.x, piso.center.y, alvo.z))) { alvo = porta.position + porta.forward * 1.6f; alvo.y = piso.max.y + 0.05f; }
      jog.Teleportar(alvo); return $"sala {loja} em {alvo}"; }
    return "loja andando não achada: " + loja; }
  // ---- medida: dica × tela, × meio da tela e × HUD visível
  static Rect R(RectTransform rt) { var c = new Vector3[4]; rt.GetWorldCorners(c); return Rect.MinMaxRect(c[0].x, c[0].y, c[2].x, c[2].y); }
  static string Medir(string loja, string nome) {
    var ins = Object.FindFirstObjectByType<PipaVerse.UI.InstrucaoLoja>(); if (ins == null || ins.Cartao == null) return nome + ": SEM DICA";
    var c = ins.Cartao; var rc = R(c); float sw = Screen.width, sh = Screen.height;
    var meio = Rect.MinMaxRect(sw * 0.3f, sh * 0.25f, sw * 0.7f, sh * 0.75f);
    float ox = Mathf.Max(0, Mathf.Min(rc.xMax, meio.xMax) - Mathf.Max(rc.xMin, meio.xMin)), oy = Mathf.Max(0, Mathf.Min(rc.yMax, meio.yMax) - Mathf.Max(rc.yMin, meio.yMin));
    int seguram = c.GetComponentsInChildren<UnityEngine.UI.Graphic>(true).Count(g => g.raycastTarget);
    int fora = 0; foreach (var t in c.GetComponentsInChildren<UnityEngine.UI.Text>(true)) { var r = R(t.rectTransform);
      if (r.xMin < rc.xMin - 0.5f || r.xMax > rc.xMax + 0.5f || r.yMin < rc.yMin - 0.5f || r.yMax > rc.yMax + 0.5f || t.preferredHeight > t.rectTransform.rect.height + 1.5f) fora++; }
    // sobreposição com o resto do HUD visível (retrato, vida, Coin, Rubi, vento, relógio, avisos…)
    string bate = ""; int nb = 0;
    foreach (var g in Object.FindObjectsByType<UnityEngine.UI.Graphic>(FindObjectsSortMode.None)) {
      if (!g.isActiveAndEnabled || g.transform.IsChildOf(c) || g.canvas == null || g.color.a < 0.05f) continue;
      var cg = g.GetComponentInParent<CanvasGroup>(); if (cg != null && cg.alpha < 0.05f) continue;
      var r = R(g.rectTransform); if (r.width < 2 || r.height < 2 || r.width > sw * 0.95f) continue;
      if (r.Overlaps(rc)) { nb++; if (nb <= 6) bate += g.name + "(" + g.transform.parent?.name + ") "; } }
    var cgD = c.GetComponent<CanvasGroup>();
    return $"{nome}: dica x {rc.xMin:0}..{rc.xMax:0} y(de cima) {sh - rc.yMax:0}..{sh - rc.yMin:0} = {rc.width:0}x{rc.height:0} px " +
      $"({100f * rc.width * rc.height / (sw * sh):0.0}% da tela); no miolo da tela {ox * oy:0} px²; gráficos que seguram clique={seguram}; " +
      $"textos fora/cortados={fora}; visível={c.gameObject.activeInHierarchy}; HUD por baixo={nb} {bate}; alfa={(cgD != null ? cgD.alpha : 1f):0.00}";
  }
  // ---- Game view (o mesmo do t30)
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
      var novo = System.Activator.CreateInstance(tSize, System.Enum.Parse(tTipo, "FixedResolution"), w, h, $"t3 {w}x{h}");
      gt.GetMethod("AddCustomSize").Invoke(g, new[] { novo }); idx = (int)gt.GetMethod("GetTotalCount").Invoke(g, null) - 1; }
    return Selecionar(idx); }
  static string Selecionar(int idx) {
    var gv = Gv(); var p = gv.GetType().GetProperty("selectedSizeIndex", F); p.SetValue(gv, idx);
    var cb = gv.GetType().GetMethod("SizeSelectionCallback", F); if (cb != null) cb.Invoke(gv, new object[] { idx, null });
    gv.Repaint(); return $"game view índice {idx}"; }
}
