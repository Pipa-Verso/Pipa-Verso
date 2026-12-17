// t29_prova2 (12/11 Fase B, rodada 2): chão seco/aberto, 11 h, diálogo fechado. Log fotos/prova2_log.txt.
// t29 (12/11/2026) — PROVA "planar sem rabiola". Roda DENTRO de um Play já aberto com a cidade carregada (não entra/sai do Play,
// não grava .cs, não mexe no save). Põe o jogador 28 m acima de onde está → o planador começa sozinho (queda) → mede a cada 0,25 s
// se existe rabiola na pipa do planador (campo Planador.rabiola + objetos "Rabiola" ativos filhos de "PipaPlanador") e tira fotos
// pegando/planando; ao pousar solta a pipa normal (como o F), espera 4 s e confere que a rabiola dela está visível (foto).
// Depois guarda a pipa, devolve o jogador ao lugar. Log: tools/agentes_12-11/t29_planar_rabiola/fotos/prova_log.txt (linha "FIM").
using UnityEngine; using System.Reflection; using System.Collections;
public static class Script {
  const string D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t29_planar_rabiola/fotos/";
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static object G(object o, string n) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); var p = t.GetProperty(n, F); if (p != null) return p.GetValue(o); } return null; }
  static void S(object o, string n, object v) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) { f.SetValue(o, v); return; } } }
  static void Log(string s) { System.IO.File.AppendAllText(D + "prova2_log.txt", System.DateTime.Now.ToString("HH:mm:ss") + " " + s + "\n"); }
  // rabiolas ativas penduradas na pipa do planador
  static int RabiolasPlanador() {
    int n = 0;
    foreach (var lr in Object.FindObjectsByType<LineRenderer>(FindObjectsSortMode.None))
      if (lr.name == "Rabiola" && lr.transform.parent != null && lr.transform.parent.name == "PipaPlanador" && lr.gameObject.activeInHierarchy) n++;
    return n;
  }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var J = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (!J) return "sem Jogo (cidade não carregada)";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (!j) return "sem jogador";
    var pl = j.GetComponent<PipaVerse.Planador>(); if (!pl) return "jogador sem Planador";
    System.IO.Directory.CreateDirectory(D);
    j.StartCoroutine(Rec(J, j, pl));
    return "prova t29 (rodada 2) começou (~45 s); ver " + D + "prova2_log.txt";
  }
  static IEnumerator Rec(PipaVerse.Jogo J, PipaVerse.Jogador j, PipaVerse.Planador pl) {
    var pipa = (PipaVerse.Pipa)G(J, "pipa");
    var dlg = G(J, "dialogo") as PipaVerse.Demo.Dialogo; bool tinhaDlg = dlg != null && dlg.Ativo; if (tinhaDlg) dlg.Cancelar();
    if (dlg != null && dlg.Ativo) { Log("diálogo continua aberto: rode db_modo_livre.cs e fechar_dialogo.cs antes — FIM"); yield break; }
    PipaVerse.CicloDiaNoite.DefinirHora(11f);
    Vector3 seco = new Vector3(385.8f, 3.2f, 65.3f);
    if (UnityEngine.AI.NavMesh.SamplePosition(seco, out var nh, 10f, UnityEngine.AI.NavMesh.AllAreas)) seco = nh.position;
    bool teto = Physics.Raycast(seco + Vector3.up * 2.2f, Vector3.up, 40f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
    j.Teleportar(seco + Vector3.up * 0.05f); yield return new WaitForSeconds(1.5f);
    Log($"rodada 2: diálogo aberto no início={tinhaDlg} (fechado); ponto seco {j.Posicao:F1} nadando={j.Nadando} chão={j.grounded} teto até 40 m={teto}");
    if (j.Nadando || teto) { Log("PROVA INVÁLIDA: ponto na água ou com teto — FIM"); yield break; }
    var pos0 = j.Posicao;
    Log($"INÍCIO prova t29 — pos {pos0:F1} podePlanar={pl.podePlanar} pipaNoMundo={pipa.InWorld} empinando={G(J, "empinando")}");
    if (pipa.InWorld) { pipa.Guardar(); S(J, "empinando", false); Log("pipa estava no mundo: guardei"); yield return new WaitForSeconds(0.5f); }
    // ---- 1) planar
    j.Teleportar(pos0 + Vector3.up * 28f);
    float t0 = Time.time; while (!pl.Ativo && Time.time - t0 < 6f) yield return null;
    if (!pl.Ativo) { Log($"FALHOU: o planador não começou em 6 s (podePlanar={pl.podePlanar}) — FIM"); j.Teleportar(pos0); yield break; }
    t0 = Time.time; float ult = -1f; int maxRab = 0, amostras = 0; bool fPeg = false, fPlan1 = false, fPlan2 = false;
    while (Time.time - t0 < 30f) {
      float t = Time.time - t0; string c = j.PoseClipe ?? "-"; float q = j.PoseQuadro;
      if (pl.Ativo && t - ult >= 0.25f) {
        ult = t; amostras++;
        int n = RabiolasPlanador(); bool campo = G(pl, "rabiola") != null; maxRab = Mathf.Max(maxRab, n + (campo ? 1 : 0));
        var pp = GameObject.Find("PipaPlanador");
        Log($"planar t={t:F2} clipe={c} q={q:F1} y={j.Posicao.y:F1} pipaPlanadorAtiva={(pp != null)} rabiolaCampo={(campo ? "EXISTE" : "null")} rabiolasAtivas={n}");
      }
      if (!fPeg && pl.Ativo && c.Contains("pegar") && q >= 20f) { fPeg = true; ScreenCapture.CaptureScreenshot(D + "prova2_depois_1_pegando_sem_rabiola.png"); Log("foto depois_1_pegando_sem_rabiola"); }
      if (!fPlan1 && pl.Ativo && c.Contains("planar") && t > 2.5f) { fPlan1 = true; ScreenCapture.CaptureScreenshot(D + "prova2_depois_2_planando_sem_rabiola.png"); Log("foto depois_2_planando_sem_rabiola"); }
      if (!fPlan2 && pl.Ativo && c.Contains("planar") && t > 5f) { fPlan2 = true; ScreenCapture.CaptureScreenshot(D + "prova2_depois_3_planando_sem_rabiola.png"); Log("foto depois_3_planando_sem_rabiola"); }
      if (t > 1f && !pl.Ativo && j.grounded) break;
      yield return null;
    }
    Log($"PLANAR: {amostras} amostras, máximo de rabiolas na pipa do planador = {maxRab} (esperado 0) → {(maxRab == 0 ? "OK" : "FALHOU")}");
    // ---- 2) pipa normal de volta (como o F)
    yield return new WaitForSeconds(1f);
    pipa.Lancar(j.PosicaoMao()); S(J, "empinando", true);
    yield return new WaitForSeconds(4f);
    var rab = G(pipa, "rabiola"); var lr = rab != null ? G(rab, "obj") as LineRenderer : null;
    bool tail = (bool)G(pipa, "tail");
    bool rabVisivel = lr != null && lr.gameObject.activeInHierarchy;
    var cauda = Object.FindObjectsByType<PipaVerse.CaudaFisica>(FindObjectsSortMode.None).Length;
    ScreenCapture.CaptureScreenshot(D + "prova2_depois_4_pipa_normal_com_rabiola.png");
    Log($"PIPA NORMAL: estado={pipa.state} tail={tail} rabiolaDeLacosVisivel={rabVisivel} caudasFisica(modelos)={cauda} → " +
        (tail ? (rabVisivel ? "OK (rabiola de volta)" : "FALHOU (rabiola sumiu)") : "pipa-modelo: a cauda é a do modelo (CaudaFisica), como antes"));
    yield return new WaitForSeconds(0.5f);
    // ---- 3) devolve
    pipa.Guardar(); S(J, "empinando", false); j.Teleportar(pos0);
    Log("FIM (pipa guardada, jogador de volta)");
  }
}
