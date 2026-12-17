// t12 PROVA2 (rodada2 12/11 23:58): a prova 1 tirou as fotos com o diálogo do Digo aberto (câmera presa nele). Agora fecha o diálogo a
// cada quadro e aborta se não fechar, esconde o cartão 'Clique para jogar' e termina com o jogador em chão seco x=372 z=300. Saída prova2.txt, fotos t12p2_*.
// t12 (12/11/2026, vídeo "Prédio" do Eduardo: "se a gente não entrou no prédio, não precisa renderizar a parte de dentro") —
// PROVA dentro de um Play JÁ aberto com a cidade carregada. Não entra/sai do Play, não grava cena/.cs, não mexe no save.
// Roda sozinho ~1,5 min (corrotina no Jogo). Para cada prédio com interior do Centro (Predio_Q4_015 = Sede, o do vídeo, e os outros):
//   1) jogador na calçada a 8 m da porta, olhando a fachada: ANTES (InterioresPredios.Desligado=true, tudo ligado como antes) e
//      DEPOIS (regra nova) — mede batches/setpass/triângulos (UnityStats, média de 10 quadros) e tira foto de cada um;
//   2) jogador na porta (1,5 m para dentro): confere que o interior LIGOU e a vitrine voltou a ser transparente + foto;
//   3) volta para fora (8 m): confere que DESLIGOU.
// Resultado: tools/agentes_12-11/t12_interior_predio/prova.txt (linha "FIM"); fotos em t12_interior_predio/fotos/t12_*.png.
using UnityEngine; using System.Collections; using System.Collections.Generic; using System.Reflection; using System.Text; using System.Linq;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t12_interior_predio/";
  static readonly string[] PREDIOS = { "Predio_Q4_015", "Predio_Q21_045", "Predio_Q9_013", "Predio_Q7_024", "Predio_Q4_018" };
  static StringBuilder log = new StringBuilder();
  static void L(string s) { log.AppendLine($"{System.DateTime.Now:HH:mm:ss} {s}"); System.IO.File.WriteAllText(PASTA + "prova2.txt", log.ToString()); }
  static PipaVerse.Jogo jogo; static PipaVerse.Jogador jog; static MethodInfo olhar, fim;

  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem Jogo (cidade não carregada)";
    jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador", F).GetValue(jogo);
    olhar = typeof(PipaVerse.Jogo).GetMethod("ConferirOlhar", F); fim = typeof(PipaVerse.Jogo).GetMethod("ConferirFim", F);
    System.IO.Directory.CreateDirectory(PASTA + "fotos"); log.Clear();
    jogo.StartCoroutine(Prova());
    return "prova t12 iniciada (~1,5 min); resultado em " + PASTA + "prova2.txt";
  }

  static IEnumerator Prova() {
    var inst = PipaVerse.Mundo.InterioresPredios.Instancia;
    if (inst == null) { L("ERRO: InterioresPredios não existe (o .cs novo não compilou ou a cena não tem Predio_Q*)"); L("FIM"); yield break; }
    if (FecharDialogos()) { L("ABORTADO: diálogo continua aberto"); L("FIM"); yield break; }
    var volta = new Vector3(372f, 0.3f, 300f); if (Physics.Raycast(volta + Vector3.up * 3f, Vector3.down, out var hs, 10f)) volta.y = hs.point.y + 0.05f;   // chão seco
    float h0 = PipaVerse.CicloDiaNoite.Hora; PipaVerse.CicloDiaNoite.DefinirHora(16.3f);   // 16:20 como no vídeo
    L("registro: " + inst.Resumo()); L("lista: " + inst.Lista());
    foreach (var nome in PREDIOS) yield return Predio(nome);
    PipaVerse.Mundo.InterioresPredios.Desligado = false;
    jog.Teleportar(volta); fim.Invoke(jogo, null); PipaVerse.CicloDiaNoite.DefinirHora(h0);
    L("depois de tudo: " + inst.Resumo());
    L($"FIM (jogador em chão seco {jog.Posicao:F1})");
  }

  static Transform Achar(string nome) {
    foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) if (t.name == nome && t.childCount > 0) return t;
    return null;
  }

  static IEnumerator Predio(string nome) {
    var raiz = Achar(nome); if (raiz == null) { L($"{nome}: não está carregado"); yield break; }
    Bounds caixa = default; bool tem = false; Renderer porta = null, vitrine = null; var dentro = new List<GameObject>();
    foreach (Transform c in raiz) {
      var r = c.GetComponent<Renderer>(); var b = c.name.Split('.')[0];
      if (b == "Corpo" && r != null) { if (!tem) { caixa = r.bounds; tem = true; } else caixa.Encapsulate(r.bounds); }
      else if (b == "Porta" && r != null && porta == null) porta = r;
      else if (b == "Vitrines_vidro" && r != null) vitrine = r;
      else if (b == "Mesa" || b == "Lampada" || b == "Painel_perfurado" || b == "Arara1" || b == "Quadro_avisos" || b == "Balcao_base") dentro.Add(c.gameObject);
    }
    if (!tem) { L($"{nome}: sem Corpo"); yield break; }
    var frenteR = porta != null ? porta : vitrine;
    var pc = frenteR != null ? frenteR.bounds.center : caixa.center;
    var d = pc - caixa.center; d.y = 0f;
    var fora = Mathf.Abs(d.x) / Mathf.Max(caixa.extents.x, 0.1f) > Mathf.Abs(d.z) / Mathf.Max(caixa.extents.z, 0.1f) ? new Vector3(Mathf.Sign(d.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(d.z));
    var bordaFora = new Vector3(fora.x != 0 ? (fora.x > 0 ? caixa.max.x : caixa.min.x) : pc.x, caixa.min.y, fora.z != 0 ? (fora.z > 0 ? caixa.max.z : caixa.min.z) : pc.z);
    var lado = Vector3.Cross(Vector3.up, fora);
    var deFora = bordaFora + fora * 8f + lado * 2.5f;
    var alvo = new Vector3(pc.x, caixa.min.y + 1.5f, pc.z);
    L($"== {nome} caixa {caixa.center:F1} tam {caixa.size:F1}; porta {(porta != null ? porta.name : "-")} vitrine {(vitrine != null ? vitrine.name : "-")}; fora {fora}");

    PipaVerse.Mundo.InterioresPredios.Desligado = true;
    yield return Olhar(alvo, deFora, 4f);
    var antes = Medir(); yield return Foto($"{nome}_antes_fora");
    L($"  ANTES (tudo ligado) fora a 8 m: {antes} | interior ativo {Ativos(dentro)}/{dentro.Count} | vitrine {Mat(vitrine)}");

    PipaVerse.Mundo.InterioresPredios.Desligado = false;
    yield return Olhar(alvo, deFora, 2f);
    var depois = Medir(); yield return Foto($"{nome}_depois_fora");
    L($"  DEPOIS (regra nova) fora a 8 m: {depois} | interior ativo {Ativos(dentro)}/{dentro.Count} | vitrine {Mat(vitrine)}");

    var naPorta = new Vector3(pc.x, caixa.min.y, pc.z) - fora * 1.5f;
    yield return Olhar(caixa.center - fora * 2f + Vector3.up * (caixa.min.y + 1.2f - caixa.center.y), naPorta + fora * 0.2f, 3f);
    var nela = Medir(); yield return Foto($"{nome}_dentro");
    L($"  NA PORTA/DENTRO: {nela} | interior ativo {Ativos(dentro)}/{dentro.Count} | vitrine {Mat(vitrine)} | jogador {jog.Posicao:F1}");

    yield return Olhar(alvo, deFora, 2f);
    L($"  SAIU (8 m): interior ativo {Ativos(dentro)}/{dentro.Count} | vitrine {Mat(vitrine)}");
  }

  static string Ativos(List<GameObject> l) => l.Count(g => g != null && g.activeInHierarchy).ToString();
  static string Mat(Renderer r) => r == null ? "-" : string.Join("+", r.sharedMaterials.Select(m => m != null ? m.name : "null"));

  static string Medir() {
    // UnityStats é do último quadro desenhado: chamado depois de Olhar (vários quadros parados no mesmo lugar)
    return $"batches {UnityEditor.UnityStats.batches} setpass {UnityEditor.UnityStats.setPassCalls} draws {UnityEditor.UnityStats.drawCalls} tris {UnityEditor.UnityStats.triangles} verts {UnityEditor.UnityStats.vertices}";
  }

  static bool FecharDialogos() { bool ab = false; foreach (var d in Object.FindObjectsByType<PipaVerse.Demo.Dialogo>(FindObjectsSortMode.None)) { if (d.Ativo) d.Cancelar(); if (d.Ativo) ab = true; } return ab; }
  static void SemCartao() { var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); if (!hud) return;
    var st = typeof(PipaVerse.UI.HudUI).GetField("start", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.GetValue(hud) as Component; if (st) st.gameObject.SetActive(false); }
  static IEnumerator Foto(string nome) {
    FecharDialogos(); SemCartao(); yield return new WaitForEndOfFrame();
    ScreenCapture.CaptureScreenshot(PASTA + "fotos/t12p2_" + nome + ".png");
    yield return null; yield return null;
  }

  /// <summary>Jogador em <paramref name="de"/> (no chão), câmera do jogo olhando <paramref name="alvo"/> por <paramref name="seg"/> s.</summary>
  static IEnumerator Olhar(Vector3 alvo, Vector3 de, float seg) {
    if (Physics.Raycast(de + Vector3.up * 3f, Vector3.down, out var h, 8f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) de.y = h.point.y + 0.05f;
    jog.Teleportar(de);
    for (float t = 0; t < seg; t += Time.unscaledDeltaTime) { FecharDialogos(); olhar.Invoke(jogo, new object[] { alvo, false, 0f }); SemCartao(); yield return null; }
  }
}
