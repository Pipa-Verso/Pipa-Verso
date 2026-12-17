// 24/11/2026 (T26 b19) — DIAGNÓSTICO DOS COLISORES das paredes em que o rev9 reprovou no Play (cq12 / cq12b).
// SÓ LEITURA: não cria, não apaga e não altera nada na cena; não entra em Play; não salva cena. A única gravação é o relatório
// em tools/pedidos_2026-11-22/t26_pipa_parede/b19/t26_diag_colisores_saida.txt.
// Uso (com a trava do Unity):  bash tools/rs.sh "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t26_pipa_parede/b19/t26_diag_colisores.cs" 120
// Vale fora do Play (cena da cidade aberta) e dentro dele; os setores "Perto_*" só existem com a cidade carregada perto do ponto
// (4.84, 52.04): o que não for achado sai escrito como NÃO ACHADO, não como zero.
// Mede:
//  1. cada Collider de Platibanda_G82_Oeste, Casa_G88*, Casa_G122*, Casa_G63*, Vila_Patamares_pedra, Poste_04: tipo, convexo, gatilho,
//     camada (entra na Tri.MascaraCenario?), bounds, nº de triângulos, arestas com 1 só face (malha aberta), faces por direção;
//  2. o que a física responde de DENTRO do patamar (ponto 5 cm abaixo do piso): CheckSphere, raio para cima, queriesHitBackfaces;
//  3. guarnições de janela (Guarnicao_*_janela): quais têm colisor; quanto a malha desenhada (LOD0) fica na frente do colisor atrás dela;
//  4. nos lugares de pouso dos casos reprovados: quantos colisores entram no OverlapSphere da cauda (o código usa lista de 48) e em
//     quantos deles o ponto está DENTRO da caixa (bounds) — nesses a triagem por caixa do rev8 nunca dispensa a consulta de cena.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script {
  const string SAIDA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t26_pipa_parede/b19/t26_diag_colisores_saida.txt";
  /// <summary>Raio da lista do rev9 (aplicar.py:246): comprimento da cadeia (28 trechos de 0,168 m) + alcance da pele (~0,19 m) + 0,30 m.</summary>
  const float RAIO_LISTA = 28 * 0.168f + 0.19f + 0.30f;
  const int LISTA_MAX = 48;
  static readonly string[] ALVOS = { "Platibanda_G82_Oeste", "Casa_G88", "Casa_G122", "Casa_G63", "Vila_Patamares_pedra", "Poste_04" };
  /// <summary>Lugares dos casos reprovados (coordenadas dos logs cq12_modo1 e cq12b_modo0: "pipa=" ou "pt=").</summary>
  static readonly (string id, Vector3 p)[] POUSOS = {
    ("m1 w0_Mdesc fita 119 mm (patamar y=6)", new Vector3(12.22f, 6.15f, -18.66f)),
    ("m1 w3_M-45 fita 108 mm (patamar y=6)", new Vector3(11.07f, 6.15f, -16.57f)),
    ("m1 w1_M0 fita 107 mm (patamar y=3)", new Vector3(-14.62f, 3.15f, 9.07f)),
    ("m1 w1_Mdesc fita 106 mm (patamar y=6)", new Vector3(-12.35f, 6.15f, -3.57f)),
    ("m1 w1_M-45 fita 87 mm (patamar y=3)", new Vector3(-15.95f, 3.15f, 9.07f)),
    ("m0 w2_V0 corpo 56 mm (face inclinada do patamar)", new Vector3(5.98f, -0.05f, 48.20f)),
    ("m0 w0_M45 presa no Poste_04", new Vector3(15.96f, 11.01f, 39.09f)),
    ("m0 w1_M45 fita 68 mm (Guarnicao_G107)", new Vector3(16.14f, 3.15f, 33.26f)),
    ("m0 w1_Mdesc fita 29 mm (Guarnicao_G35)", new Vector3(0.15f, 6.15f, 7.07f)),
    ("m0 w0_V-45 laço 114 mm (Guarnicao_G107)", new Vector3(10.27f, 5.41f, 41.10f)),
    ("m0 w0_V45 laço 34 mm (Guarnicao_G107)", new Vector3(11.57f, 5.37f, 41.13f)),
    ("cq11 w1_M-45 fita 42 mm (patamar y=3, antes do patch)", new Vector3(27.27f, 3.19f, 27.42f)),
  };
  static System.Text.StringBuilder o = new System.Text.StringBuilder();
  static int Mask => PipaVerse.Tri.MascaraCenario;
  static void L(string s) { o.AppendLine(s); }
  static string Caminho(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  static string V(Vector3 v) => "(" + v.x.ToString("F2") + "," + v.y.ToString("F2") + "," + v.z.ToString("F2") + ")";
  static bool NaMascara(GameObject g) => (Mask & (1 << g.layer)) != 0;

  /// <summary>Malha: triângulos, arestas com 1 só face (vértices soldados a 1 mm) e faces por direção da normal (no mundo).</summary>
  static string Malha(Mesh m, Transform t) {
    if (m == null) return "malha NULA";
    if (!m.isReadable) return "malha '" + m.name + "' não legível (isReadable=false): triângulos e arestas não medidos";
    var tr = m.triangles; var vs = m.vertices; int nt = tr.Length / 3;
    if (nt > 300000) return "malha '" + m.name + "' " + nt + " triângulos (grande demais para contar arestas)";
    var mundo = new Vector3[vs.Length]; for (int i = 0; i < vs.Length; i++) mundo[i] = t.TransformPoint(vs[i]);
    var chave = new long[vs.Length];
    for (int i = 0; i < vs.Length; i++) { var w = mundo[i]; chave[i] = ((long)(Mathf.RoundToInt(w.x * 1000f) + 1048576) << 42) ^ ((long)(Mathf.RoundToInt(w.y * 1000f) + 1048576) << 21) ^ (long)(Mathf.RoundToInt(w.z * 1000f) + 1048576); }
    var ar = new Dictionary<(long, long), int>(); int cima = 0, baixo = 0, vert = 0, incl = 0;
    for (int i = 0; i < tr.Length; i += 3) {
      var n = Vector3.Cross(mundo[tr[i + 1]] - mundo[tr[i]], mundo[tr[i + 2]] - mundo[tr[i]]); if (n.sqrMagnitude < 1e-16f) continue; n.Normalize();
      if (n.y > 0.99f) cima++; else if (n.y < -0.99f) baixo++; else if (Mathf.Abs(n.y) < 0.05f) vert++; else incl++;
      for (int e = 0; e < 3; e++) { long a = chave[tr[i + e]], b = chave[tr[i + (e + 1) % 3]]; var k = a < b ? (a, b) : (b, a); ar[k] = (ar.TryGetValue(k, out var c) ? c : 0) + 1; }
    }
    int abertas = ar.Values.Count(c => c == 1), mais = ar.Values.Count(c => c > 2);
    return "malha '" + m.name + "' " + nt + " triângulos; arestas com 1 face " + abertas + " de " + ar.Count + (abertas == 0 ? " (FECHADA)" : " (ABERTA)") + ", com mais de 2 faces " + mais +
           "; faces para cima " + cima + ", para baixo " + baixo + ", verticais " + vert + ", inclinadas " + incl;
  }

  static string Colisor(Collider c) {
    var b = c.bounds; string s = c.GetType().Name;
    if (c is MeshCollider mc) s += " convexo=" + mc.convex;
    s += " gatilho=" + c.isTrigger + " ligado=" + (c.enabled && c.gameObject.activeInHierarchy) + " camada=" + LayerMask.LayerToName(c.gameObject.layer) + "(" + c.gameObject.layer + ")" + (NaMascara(c.gameObject) ? " NA máscara do cenário" : " FORA da máscara do cenário");
    s += " bounds centro " + V(b.center) + " tamanho " + V(b.size);
    if (c is MeshCollider m2) { var mf = c.GetComponent<MeshFilter>(); s += "\n        " + Malha(m2.sharedMesh, c.transform) + "; é a malha desenhada do mesmo objeto: " + (mf != null && mf.sharedMesh == m2.sharedMesh); }
    return s;
  }

  public static string Run() {
    o.Clear();
    L("T26 b19 — diagnóstico dos colisores — " + System.DateTime.Now.ToString("dd/MM/yyyy HH:mm") + " — Play=" + Application.isPlaying + " — cena ativa " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    L("Physics.queriesHitBackfaces=" + Physics.queriesHitBackfaces + " (false = raio não acerta o verso de triângulo de MeshCollider); defaultContactOffset=" + Physics.defaultContactOffset.ToString("F4"));
    Physics.SyncTransforms();
    var cols = Object.FindObjectsByType<Collider>(FindObjectsInactive.Include, FindObjectsSortMode.None);
    L("colisores na cena (ativos e inativos): " + cols.Length + "; na máscara do cenário e ligados: " + cols.Count(c => c.enabled && c.gameObject.activeInHierarchy && NaMascara(c.gameObject) && !c.isTrigger));

    // ---------------------------------------------------------------- 1. colisores das paredes
    L("\n== 1. COLISORES DOS ALVOS ==");
    foreach (var alvo in ALVOS) {
      var meus = cols.Where(c => Caminho(c.transform).Contains(alvo)).OrderBy(c => Caminho(c.transform)).ToList();
      L("-- " + alvo + ": " + (meus.Count == 0 ? "NÃO ACHADO (nenhum Collider com esse nome no caminho; setor não carregado ou objeto sem colisor)" : meus.Count + " colisor(es)"));
      foreach (var c in meus.Take(12)) L("    " + Caminho(c.transform) + "\n        " + Colisor(c));
      if (meus.Count > 12) L("    ... e mais " + (meus.Count - 12));
      if (meus.Count == 0) foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => t.name.Contains(alvo)).Take(6))
        L("    objeto sem Collider: " + Caminho(t) + " ativo=" + t.gameObject.activeInHierarchy + " MeshFilter=" + (t.GetComponent<MeshFilter>() != null));
    }

    // ---------------------------------------------------------------- 2. o que a física diz de dentro do patamar
    L("\n== 2. DE DENTRO DO PISO (ponto 5 cm e 30 cm abaixo da superfície achada por raio para baixo) ==");
    foreach (var (id, p) in POUSOS) {
      if (!Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out var h, 3f, Mask, QueryTriggerInteraction.Ignore)) { L("  " + id + ": sem chão em 2,5 m abaixo de " + V(p)); continue; }
      string s = "  " + id + ": chão " + Caminho(h.collider.transform) + " y=" + h.point.y.ToString("F3") + " n=" + V(h.normal) + " [" + h.collider.GetType().Name + (h.collider is MeshCollider mc ? " convexo=" + mc.convex : "") + "]";
      foreach (float prof in new[] { 0.05f, 0.30f }) {
        var d = h.point - h.normal * prof;
        bool esf = Physics.CheckSphere(d, 0.03f, Mask, QueryTriggerInteraction.Ignore);
        bool sobe = Physics.Raycast(d, h.normal, out var h2, prof + 0.2f, Mask, QueryTriggerInteraction.Ignore);
        bool lado = h.collider.Raycast(new Ray(d, h.normal), out var h3, prof + 0.2f);
        s += "\n      " + (prof * 100f).ToString("F0") + " cm dentro: CheckSphere(3 cm)=" + esf + "; raio de dentro para fora (cena)=" + (sobe ? "acertou " + h2.collider.name + " a " + (h2.distance * 1000f).ToString("F0") + " mm" : "NÃO acertou") + "; Collider.Raycast=" + (lado ? "acertou" : "NÃO acertou");
      }
      L(s);
    }
    L("  Leitura: CheckSphere=False e raio NÃO acertou = a física dá por livre um ponto que está dentro do piso (malha de triângulos não tem volume).");

    // ---------------------------------------------------------------- 3. guarnições de janela
    L("\n== 3. GUARNIÇÕES DE JANELA (Guarnicao_*_janela) ==");
    var guar = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => t.name.StartsWith("Guarnicao_") && t.name.EndsWith("_janela")).OrderBy(t => t.name).ToList();
    int semCol = 0; var linhas = new List<(float sal, string txt)>(); var sem = new List<string>();
    foreach (var g in guar) {
      var gc = g.GetComponentsInChildren<Collider>(true); if (gc.Length == 0) { semCol++; sem.Add(g.name); }
      var lod = g.Find("LOD0"); var mf = lod != null ? lod.GetComponent<MeshFilter>() : g.GetComponentInChildren<MeshFilter>(true);
      if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) { linhas.Add((-1f, "  " + g.name + ": colisores " + gc.Length + "; malha desenhada não legível ou ausente")); continue; }
      var vs = mf.sharedMesh.vertices; int passo = Mathf.Max(1, vs.Length / 400);
      // a frente da guarnição é ±forward (foi criada com LookRotation(normal da parede)): mede nos dois sentidos e fica o que acha parede atrás
      string melhor = ""; float melhorSal = float.NegativeInfinity; int melhorN = -1;
      foreach (float sg in new[] { 1f, -1f }) {
        var f = g.forward * sg; float mx = float.NegativeInfinity, soma = 0f; int n = 0, nada = 0; string quem = "";
        for (int i = 0; i < vs.Length; i += passo) {
          var w = mf.transform.TransformPoint(vs[i]);
          if (!Physics.Raycast(w + f * 0.5f, -f, out var h, 1.5f, Mask, QueryTriggerInteraction.Ignore) || h.collider.transform.IsChildOf(g)) { nada++; continue; }
          float sal = h.distance - 0.5f; n++; soma += sal; if (sal > mx) { mx = sal; quem = Caminho(h.collider.transform); }   // + = a malha desenhada está na frente do colisor
        }
        if (n > melhorN) { melhorN = n; melhorSal = n > 0 ? mx : -1f; melhor = "frente " + (sg > 0 ? "+z" : "-z") + ": " + n + " vértices com colisor atrás (máx " + (n > 0 ? (mx * 1000f).ToString("F0") : "-") + " mm, média " + (n > 0 ? (soma / n * 1000f).ToString("F0") : "-") + " mm na frente dele; colisor " + quem + "), " + nada + " sem colisor em 1 m"; }
      }
      linhas.Add((melhorSal, "  " + g.name + " em " + V(g.position) + ": colisores próprios " + gc.Length + (gc.Length > 0 ? " [" + string.Join(", ", gc.Select(c => c.GetType().Name + (c is MeshCollider mc ? " convexo=" + mc.convex : ""))) + "]" : "") + "; " + melhor));
    }
    L("guarnições de janela achadas: " + guar.Count + "; SEM colisor próprio: " + semCol);
    foreach (var nome in new[] { "Guarnicao_G107_janela", "Guarnicao_G35_janela" }) { var q = linhas.Where(x => x.txt.Contains(nome)).ToList(); L("  [caso reprovado] " + (q.Count == 0 ? nome + ": NÃO ACHADA" : string.Join("\n  [caso reprovado] ", q.Select(x => x.txt.Trim())))); }
    L("  as 40 com a malha mais na frente do colisor:"); foreach (var x in linhas.OrderByDescending(x => x.sal).Take(40)) L(x.txt);
    L("  sem colisor próprio (" + sem.Count + "): " + string.Join(", ", sem.Take(400)));

    // ---------------------------------------------------------------- 4. quantos colisores entram na lista da cauda
    L("\n== 4. LISTA DE COLISORES PRÓXIMOS DA CAUDA (OverlapSphere, raio " + RAIO_LISTA.ToString("F2") + " m, máscara do cenário; a lista do rev9 tem " + LISTA_MAX + ") ==");
    foreach (var (id, p) in POUSOS) {
      var viz = Physics.OverlapSphere(p, RAIO_LISTA, Mask, QueryTriggerInteraction.Ignore);
      int naoConv = viz.Count(c => c is MeshCollider mc && !mc.convex), conv = viz.Count(c => c is MeshCollider mc && mc.convex), cx = viz.Count(c => c is BoxCollider), outros = viz.Length - naoConv - conv - cx;
      int dentro = viz.Count(c => c.bounds.Contains(p)); int tri = 0;
      foreach (var c in viz) if (c is MeshCollider mc && mc.sharedMesh != null && mc.sharedMesh.isReadable) tri += (int)(mc.sharedMesh.GetIndexCount(0) / 3);
      var sw = System.Diagnostics.Stopwatch.StartNew(); const int REP = 200; int bate = 0;
      for (int r = 0; r < REP; r++) if (Physics.CheckSphere(p + Vector3.up * 0.05f, 0.10f, Mask, QueryTriggerInteraction.Ignore)) bate++;
      double usEsf = sw.Elapsed.TotalMilliseconds * 1000.0 / REP; sw.Restart();
      for (int r = 0; r < REP; r++) foreach (var c in viz) { var b = c.bounds; if (b.SqrDistance(p) < 0f) bate++; }
      double usCaixa = viz.Length > 0 ? sw.Elapsed.TotalMilliseconds * 1000.0 / REP / viz.Length : 0; sw.Restart();
      for (int r = 0; r < REP; r++) foreach (var c in viz) if (c.Raycast(new Ray(p + Vector3.up * 0.3f, Vector3.down), out _, 0.5f)) bate++;
      double usRaio = viz.Length > 0 ? sw.Elapsed.TotalMilliseconds * 1000.0 / REP / viz.Length : 0;
      L("  " + id + " " + V(p) + ": " + viz.Length + " colisores" + (viz.Length >= LISTA_MAX ? " — PASSA DE " + LISTA_MAX + " (lista cheia: o rev9 faz tudo por consulta de cena)" : "") +
        " [MeshCollider não convexo " + naoConv + ", convexo " + conv + ", caixa " + cx + ", outros " + outros + "]; ponto DENTRO da caixa de " + dentro + " deles; triângulos somados " + tri +
        "; custo medido aqui: CheckSphere de cena " + usEsf.ToString("F2") + " µs, col.bounds por colisor " + usCaixa.ToString("F3") + " µs, Collider.Raycast por colisor " + usRaio.ToString("F3") + " µs");
      foreach (var c in viz.OrderByDescending(c => c.bounds.size.sqrMagnitude).Take(4)) L("      maior caixa: " + Caminho(c.transform) + " tamanho " + V(c.bounds.size) + " " + c.GetType().Name + (c is MeshCollider mc ? " convexo=" + mc.convex : ""));
    }
    L("  Leitura: o teto do rev9 cobra 0,16 por teste por colisor (estimativa 0,3 µs / 1,9 µs); compare com os µs medidos acima.");

    System.IO.File.WriteAllText(SAIDA, o.ToString());
    return "ok: " + SAIDA + " (" + o.Length + " caracteres)";
  }
}
