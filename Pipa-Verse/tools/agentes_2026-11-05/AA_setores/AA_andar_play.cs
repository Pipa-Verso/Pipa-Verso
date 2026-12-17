// agente AA (05/11/2026): mede o percurso de bike (Vila (4,62) → Centro (371,371), 8 m/s) SEM o viés de ordem do X_andar_play.cs
// (lá os setores LIGADOS iam sempre primeiro e pagavam sozinhos tudo que aparece pela 1ª vez no trajeto — shaders, mips, NPCs —,
// e os DESLIGADOS vinham depois, com tudo já quente). Aqui cada modo faz o percurso DUAS vezes: a 1ª passada mostra o custo de
// "1ª vez", a 2ª o custo de regime. A ordem dos modos vem de AA_ordem.txt ("ligados" ou "desligados" primeiro); rode uma vez em
// cada ordem, cada uma num Play NOVO (ciclo.sh), e compare a 2ª passada dos dois modos e a 1ª passada do modo que foi primeiro.
// Cada quadro > 250 ms vira uma linha: posição, renderizadores trocados na rodada, coletas do GC no quadro, shader compilando.
// Saída: production/qa/evidence/setores-2026-11-05/AA_andar_<ordem>.txt   (rodar: bash rs.sh ../agentes_2026-11-05/AA_setores/AA_andar_play.cs 600)
using System.Collections.Generic; using System.IO; using System.Linq; using UnityEditor; using UnityEngine; using PipaVerse.Mundo;
public static class Script {
  static readonly Vector3[] ida = { new Vector3(4, 0, 62), new Vector3(371, 0, 371) };
  const float VEL = 8f, ESPERA = 3f;
  static string[] modos; static int etapa; static float s; static List<float> q = new List<float>(); static int trocas, gc0; static bool[] antes;
  static SetorCidade[] cel; static StreamingSetores ss; static string saida = "", picos = "", ordem; static double t0;
  public static string Run() {
    ordem = File.Exists(Dir + "AA_ordem.txt") ? File.ReadAllText(Dir + "AA_ordem.txt").Trim() : "desligados";
    modos = ordem == "ligados" ? new[] { "LIGADOS", "LIGADOS", "desligados", "desligados" } : new[] { "desligados", "desligados", "LIGADOS", "LIGADOS" };
    cel = Object.FindObjectsByType<SetorCidade>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
    var go = GameObject.Find("StreamingSetores"); ss = go != null ? go.GetComponent<StreamingSetores>() : null;
    if (ss == null || cel.Length == 0) return "ERRO: sem setores na cena (rodar na cópia com WebSetores.GerarV6)";
    etapa = 0; saida = ""; picos = ""; Comecar(); EditorApplication.update -= Tick; EditorApplication.update += Tick;
    return $"andando ({string.Join(" → ", modos)})";
  }
  const string Dir = "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/AA_setores/";
  static void Comecar() {
    s = 0; q.Clear(); trocas = 0; bool lig = modos[etapa] == "LIGADOS"; ss.enabled = lig;
    if (!lig) foreach (var c in cel) c.Mostrar(true, true);
    antes = cel.Select(c => c.Perto).ToArray(); t0 = EditorApplication.timeSinceStartup; gc0 = System.GC.CollectionCount(0);
  }
  static void Tick() {
    if (!Application.isPlaying) { EditorApplication.update -= Tick; return; }
    var j = PipaVerse.Jogador.Atual; if (j == null) return;
    var a = ida[0]; var b = ida[1]; float L = Vector3.Distance(new Vector3(a.x, 0, a.z), new Vector3(b.x, 0, b.z));
    int gc = System.GC.CollectionCount(0); int dgc = gc - gc0; gc0 = gc;
    if (EditorApplication.timeSinceStartup - t0 > ESPERA) {
      float ms = Time.unscaledDeltaTime * 1000f; s += VEL * Time.unscaledDeltaTime; q.Add(ms);
      if (ms > 250f) picos += $"  {modos[etapa]} passada {(etapa % 2) + 1}: {ms:F0} ms em s={s:F0} m; renderizadores trocados na última rodada {StreamingSetores.UltimaRodada}; GC0 no quadro {dgc}; shader compilando {ShaderUtil.anythingCompiling}; {StreamingSetores.Estado}\n";
    }
    var p = Vector3.Lerp(a, b, Mathf.Clamp01(s / L));
    if (Physics.Raycast(new Vector3(p.x, 400, p.z), Vector3.down, out var h, 800, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) p.y = h.point.y;
    j.Teleportar(p + Vector3.up * 0.05f);
    for (int i = 0; i < cel.Length; i++) if (cel[i].Perto != antes[i]) { trocas++; antes[i] = cel[i].Perto; }
    if (s < L) return;
    var o = q.OrderBy(x => x).ToList(); float med = o[o.Count / 2];
    saida += $"{modos[etapa]} passada {(etapa % 2) + 1}: {L:F0} m a {VEL} m/s, {o.Count} quadros, p50 {med:F1} p95 {o[(int)(o.Count * 0.95f)]:F1} p99 {o[(int)(o.Count * 0.99f)]:F1} máx {o[o.Count - 1]:F1} ms, quadros > mediana+50 ms: {o.Count(x => x > med + 50)}, trocas de célula {trocas}\n";
    if (++etapa < modos.Length) { j.Teleportar(ida[0] + Vector3.up * 2f); Comecar(); return; }
    ss.enabled = true; EditorApplication.update -= Tick;
    File.WriteAllText($"D:/Pipa Verse/Pipa-Verse/production/qa/evidence/setores-2026-11-05/AA_andar_{ordem}_primeiro.txt",
      $"andar em Play (editor da cópia), Vila (4,62) → Centro (371,371), ordem: {ordem} primeiro, 2 passadas por modo\n" + saida + "quadros > 250 ms:\n" + picos);
  }
}
