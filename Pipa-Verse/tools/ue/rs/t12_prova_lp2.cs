// t12 PROVA LP2 (rodada LP2, 16/11/2026): igual à t12_prova_lp.cs; só a parte dos 5 interiores antigos ganhou DIAGNÓSTICO, porque na fase P
// (16/11 01:42) o Predio_Q21_045 ficou "desligado" com o jogador na porta (os outros 4 ligaram) e o registro não dizia onde o jogador ficou.
// Agora, na porta: posição real do jogador × ponto pedido (se o teleporte não pegou, tenta 2,5 m para dentro), espera até 5 s o interior ligar
// e escreve as entradas do InterioresPredios com esse nome (quantas, ligado, caixa do térreo, portas, jogador dentro da caixa?, distância
// até a porta, raiz = a carregada agora?). Classifica: "DEFEITO InterioresPredios" (jogador dentro e não ligou) × "MEDIDOR" (jogador não chegou).
// t12 PROVA LP (rodada LP, 15/11/2026) — "se a gente não entrou no prédio, não precisa renderizar a parte de dentro ... não podia aparecer
// por dentro do prédio" (vídeo Prédio.mp4) depois da troca de 82 prédios do Centro pelos LOW POLY (LP_*, O12G: "nada dentro", só casca).
// Roda DENTRO de um Play já aberto com a cidade carregada. Não entra/sai do Play, não grava cena/.cs, não troca o save, não mexe no
// InterioresPredios.Desligado. Run() só inicia a corrotina (~5 min); registro tools/agentes_12-11/t12_interior_predio/rodada_lp/registro.txt (FIM).
// (1) Cada LP_* (lista t07_janelas_predios/rodada_lp/lp_lista.txt): jogador a ~22 m, câmera no prédio, espera carregar e mede:
//   (a) casca fechada: raios de FORA para dentro (3 m fora da caixa do colisor, a cada 1,5 m nas 4 faces e no telhado; LOD1 a cada 2 m)
//       contra os triângulos da malha carregada — o 1º toque tem de ser uma face de FRENTE a ≤ 3,6 m (vão rebaixado ≤ 0,6 m; telhado ≤ 5,5 m).
//       Face de costas ou nada = buraco: de fora se vê o vazio de dentro (o "interior visível" do t12). Guarda-corpo (recorte) fica fora.
//   (b) material transparente na casca (renderQueue ≥ 2500): pela vidraça apareceria a casca vazia por dentro;
//   (c) informativo: renderers de outros sistemas com o centro dentro da casca (não aparecem de fora; ex.: fio, carro, colisor órfão).
// (2) InterioresPredios (t12 de 12/11) continua certo depois da troca: nenhum LP_* registrado como prédio com interior; os 5 prédios antigos
//     com interior (t12_interior_predio/rodada_lp/interiores_lista.txt) — a 8 m da porta: interior DESLIGADO e vitrine opaca (Vidro_vitrine);
//     na porta: LIGADO e transparente; saiu: desligado; e a porta não fica escondida atrás de um LP_* (203 x Q4_015, divisa do O12G).
// Fotos (câmera do jogo; cartão transparente; fala fechada): Q4_015 e Q4_018 por fora a 8 m, LP_203 e LP_Predio_Q21_047 a ~12 m.
// Devolve jogador, giro, hora, cartão e câmera. Última linha: T12_LP=PASSOU|FALHOU com os números.
using UnityEngine; using System.Collections; using System.Collections.Generic; using System.Reflection; using System.Text; using System.Linq; using System.IO;
public static class Script {
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t12_interior_predio/rodada_lp2/";
  const string LISTA_INT0 = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t12_interior_predio/rodada_lp/interiores_lista.txt";
  const string LISTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t07_janelas_predios/rodada_lp/lp_lista.txt";
  const string LISTA_INT = LISTA_INT0;
  const BindingFlags BF = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static readonly string[] FOTOS_LP = { "LP_203_genipabu_build", "LP_Predio_Q21_047" };
  static readonly string[] FOTOS_INT = { "Predio_Q4_015", "Predio_Q4_018", "Predio_Q21_045" };
  static readonly StringBuilder sb = new StringBuilder();
  static void L(string s) { sb.AppendLine($"{System.DateTime.Now:HH:mm:ss} {s}"); File.WriteAllText(PASTA + "registro.txt", sb.ToString()); }
  class Item { public string nome; public Vector3 p; public float yaw; public Bounds vis; public Vector3 cmin, cmax; }
  static PipaVerse.Jogo jogo; static PipaVerse.Jogador jog; static MethodInfo olhar, fim;

  static float F(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
  static List<Item> Ler() {
    var l = new List<Item>();
    foreach (var ln in File.ReadAllLines(LISTA)) {
      if (ln.StartsWith("#") || !ln.Contains(";")) continue; var a = ln.Split(';');
      var it = new Item { nome = a[0], p = new Vector3(F(a[1]), F(a[2]), F(a[3])), yaw = F(a[4]) };
      var mn = new Vector3(F(a[5]), F(a[6]), F(a[7])); var mx = new Vector3(F(a[8]), F(a[9]), F(a[10]));
      it.cmin = new Vector3(F(a[11]), F(a[12]), F(a[13])); it.cmax = new Vector3(F(a[14]), F(a[15]), F(a[16]));
      var q = Quaternion.Euler(0, it.yaw, 0); var b = new Bounds(it.p + q * mn, Vector3.zero);
      for (int i = 0; i < 8; i++) b.Encapsulate(it.p + q * new Vector3((i & 1) == 0 ? mn.x : mx.x, (i & 2) == 0 ? mn.y : mx.y, (i & 4) == 0 ? mn.z : mx.z));
      it.vis = b; l.Add(it);
    }
    return l;
  }

  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem Jogo (cidade não carregada)";
    jog = PipaVerse.Jogador.Atual; if (jog == null) return "sem jogador";
    olhar = typeof(PipaVerse.Jogo).GetMethod("ConferirOlhar", BF); fim = typeof(PipaVerse.Jogo).GetMethod("ConferirFim", BF);
    if (olhar == null || fim == null) return "ABORTADO: Jogo.ConferirOlhar/ConferirFim não existem";
    if (!File.Exists(LISTA) || !File.Exists(LISTA_INT)) return "ABORTADO: sem as listas";
    Directory.CreateDirectory(PASTA + "fotos"); sb.Clear();
    if (FecharDialogos()) { L("ABORTADO: diálogo continua aberto"); L("FIM"); return "ABORTADO: diálogo aberto"; }
    jogo.StartCoroutine(Prova());
    return "t12 prova LP2 rodando (~5 min); registro " + PASTA + "registro.txt (linha FIM)";
  }

  // ------------------------------------------------------------ guarda do estado
  static bool FecharDialogos() { bool ab = false; foreach (var d in Object.FindObjectsByType<PipaVerse.Demo.Dialogo>(FindObjectsSortMode.None)) { if (d.Ativo) d.Cancelar(); if (d.Ativo) ab = true; } return ab; }
  static CanvasGroup cg; static bool cgNovo; static float cgAlfa;
  static void CartaoFora() {
    var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); if (!hud) return;
    var st = typeof(PipaVerse.UI.HudUI).GetField("start", BF)?.GetValue(hud) as Component; if (!st) return;
    cg = st.GetComponent<CanvasGroup>(); cgNovo = !cg; if (cgNovo) cg = st.gameObject.AddComponent<CanvasGroup>(); cgAlfa = cg.alpha; cg.alpha = 0f;
  }
  static void CartaoVolta() { if (!cg) return; if (cgNovo) Object.Destroy(cg); else cg.alpha = cgAlfa; cg = null; }
  static IEnumerator Olhar(Vector3 alvo, float seg) {
    for (float t = 0; t < seg; t += Time.unscaledDeltaTime) { FecharDialogos(); olhar.Invoke(jogo, new object[] { alvo, false, 0f }); yield return null; }
  }
  static IEnumerator Foto(string nome, Vector3 alvo) {
    FecharDialogos(); yield return new WaitForEndOfFrame();
    var tx = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(PASTA + "fotos/" + nome + ".png", tx.EncodeToPNG()); Object.Destroy(tx);
    var c = Camera.main; float ang = c ? Vector3.Angle(c.transform.forward, alvo - c.transform.position) : 999f;
    L($"foto {PASTA}fotos/{nome}.png (câmera {(c ? c.transform.position.ToString("F1") : "-")}, alvo a {ang:F0}° do centro{(ang > 25f ? " — FORA DO QUADRO, não vale" : "")})");
  }
  static bool Lugar(Bounds b, float yaw, float d, out Vector3 p) {
    var c = b.center; var fr = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
    foreach (var ang in new[] { 0f, 180f, 90f, -90f, 45f, -45f, 135f, -135f }) {
      var dir = Quaternion.Euler(0, ang, 0) * fr; var q = c + dir * (d + Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(dir.x), 0, Mathf.Abs(dir.z)))));
      if (!Physics.Raycast(new Vector3(q.x, b.max.y + 60f, q.z), Vector3.down, out var h, b.max.y + 160f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;
      if (h.point.y > b.min.y + 3f) continue;
      q = h.point + Vector3.up * 0.05f;
      if (Physics.CheckCapsule(q + Vector3.up * 0.4f, q + Vector3.up * 1.55f, 0.3f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;
      p = q; return true; }
    p = default; return false;
  }
  static LODGroup Raiz(string nome) {
    foreach (var g in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)) if (g != null && g.name == nome && g.gameObject.activeInHierarchy) return g;
    return null;
  }
  static Transform RaizT(string nome) {
    foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) if (t.name == nome && t.childCount > 0) return t;
    return null;
  }

  // ------------------------------------------------------------ casca (raios contra os triângulos, espaço da raiz)
  sealed class Tris { public Vector3[] a, e1, e2, n; public int cont; }
  static Tris Juntar(Transform raiz, IEnumerable<Renderer> rs) {
    var A = new List<Vector3>(); var E1 = new List<Vector3>(); var E2 = new List<Vector3>(); var N = new List<Vector3>();
    foreach (var r in rs) {
      if (r == null || !r.TryGetComponent<MeshFilter>(out var mf) || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
      var m = mf.sharedMesh; var vs = m.vertices; var M = raiz.worldToLocalMatrix * r.transform.localToWorldMatrix; var w = new Vector3[vs.Length];
      for (int i = 0; i < vs.Length; i++) w[i] = M.MultiplyPoint3x4(vs[i]);
      var ms = r.sharedMaterials;
      for (int s = 0; s < m.subMeshCount; s++) {
        var mt = s < ms.Length ? ms[s] : null; if (mt != null && mt.name.Contains("GuardaCorpo")) continue;   // recorte com vãos: fora do teste
        var t = m.GetTriangles(s);
        for (int i = 0; i + 2 < t.Length; i += 3) { var a = w[t[i]]; var e1 = w[t[i + 1]] - a; var e2 = w[t[i + 2]] - a; A.Add(a); E1.Add(e1); E2.Add(e2); N.Add(Vector3.Cross(e1, e2)); }
      }
    }
    return new Tris { a = A.ToArray(), e1 = E1.ToArray(), e2 = E2.ToArray(), n = N.ToArray(), cont = A.Count };
  }
  /// <summary>1º toque do raio (Möller–Trumbore); frente = a face olha para o raio (Unity: horário = frente, n = Cross(b−a, c−a)).</summary>
  static float Raio(Tris T, Vector3 o, Vector3 d, float max, out bool frente) {
    float melhor = max; int k = -1;
    for (int i = 0; i < T.cont; i++) {
      var p = Vector3.Cross(d, T.e2[i]); float det = Vector3.Dot(T.e1[i], p); if (det > -1e-9f && det < 1e-9f) continue; float inv = 1f / det;
      var s = o - T.a[i]; float u = Vector3.Dot(s, p) * inv; if (u < -1e-5f || u > 1.00001f) continue;
      var q = Vector3.Cross(s, T.e1[i]); float v = Vector3.Dot(d, q) * inv; if (v < -1e-5f || u + v > 1.00001f) continue;
      float t = Vector3.Dot(T.e2[i], q) * inv; if (t > 1e-4f && t < melhor) { melhor = t; k = i; } }
    frente = k >= 0 && Vector3.Dot(T.n[k], d) < 0f;
    return k >= 0 ? melhor : float.PositiveInfinity;
  }
  /// <summary>Raios das 4 faces e do telhado; devolve (raios, de costas, atravessou) e exemplos.</summary>
  static (int n, int costas, int fundo, string ex) Casca(Tris T, Vector3 mn, Vector3 mx, float passo) {
    int n = 0, costas = 0, fundo = 0; var ex = new List<string>();
    void Um(Vector3 o, Vector3 d, float lim) {
      n++; float t = Raio(T, o, d, 60f, out bool fr);
      if (float.IsInfinity(t) || t > lim) { fundo++; if (ex.Count < 3) ex.Add($"atravessa o{o:F1} d{d:F0} t={t:F2}"); }
      else if (!fr) { costas++; if (ex.Count < 3) ex.Add($"costas o{o:F1} d{d:F0} t={t:F2}"); } }
    foreach (int eixo in new[] { 0, 2 }) foreach (int sn in new[] { -1, 1 }) {
      int outro = 2 - eixo;
      for (float u = mn[outro] + 0.3f; u <= mx[outro] - 0.3f + 1e-4f; u += passo)
        for (float y = mn.y + 0.5f; y <= mx.y - 0.3f + 1e-4f; y += passo) {
          var o = Vector3.zero; o.y = y; o[outro] = u; o[eixo] = (sn > 0 ? mx[eixo] : mn[eixo]) + 3f * sn;
          var d = Vector3.zero; d[eixo] = -sn; Um(o, d, 3.6f); } }
    for (float x = mn.x + 0.3f; x <= mx.x - 0.3f + 1e-4f; x += passo)
      for (float z = mn.z + 0.3f; z <= mx.z - 0.3f + 1e-4f; z += passo) Um(new Vector3(x, mx.y + 3f, z), Vector3.down, 5.5f);
    return (n, costas, fundo, string.Join("; ", ex));
  }
  static bool CaixaCol(Transform r, out Vector3 mn, out Vector3 mx) {
    mn = mx = default; var bx = r.GetComponentInChildren<BoxCollider>(true); if (bx == null) return false; bool tem = false;
    for (int i = 0; i < 8; i++) { var c = bx.center + Vector3.Scale(bx.size * 0.5f, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
      var p = r.InverseTransformPoint(bx.transform.TransformPoint(c)); if (!tem) { mn = mx = p; tem = true; } else { mn = Vector3.Min(mn, p); mx = Vector3.Max(mx, p); } }
    return tem;
  }

  // ------------------------------------------------------------ prédios antigos com interior (InterioresPredios)
  static string Estado(string nome) {
    var inst = PipaVerse.Mundo.InterioresPredios.Instancia; if (inst == null) return "sem InterioresPredios";
    foreach (var pte in inst.Lista().Split(' ')) if (pte.StartsWith(nome + ":")) return pte.Substring(nome.Length + 1);
    return "não registrado";
  }
  /// <summary>Entradas do InterioresPredios com este nome (reflexão nos campos privados): ligado, caixa, portas, jogador dentro/perto.</summary>
  static string Diag(string nome, Transform raizAgora, Vector3 pj) {
    var inst = PipaVerse.Mundo.InterioresPredios.Instancia; if (inst == null) return "sem InterioresPredios";
    var lista = typeof(PipaVerse.Mundo.InterioresPredios).GetField("predios", BF)?.GetValue(inst) as System.Collections.IList; if (lista == null) return "sem campo predios";
    var sbd = new StringBuilder(); int n = 0;
    foreach (var p in lista) {
      var t = p.GetType(); if ((string)t.GetField("nome").GetValue(p) != nome) continue; n++;
      var raiz = t.GetField("raiz").GetValue(p) as Transform; bool lig = (bool)t.GetField("ligado").GetValue(p); bool tc = (bool)t.GetField("temCaixa").GetValue(p);
      var cx = (Bounds)t.GetField("caixa").GetValue(p); var portas = t.GetField("portas").GetValue(p) as List<Renderer>;
      bool dentroCx = tc && pj.x > cx.min.x - 0.3f && pj.x < cx.max.x + 0.3f && pj.z > cx.min.z - 0.3f && pj.z < cx.max.z + 0.3f && pj.y > cx.min.y - 1f && pj.y < cx.min.y + PipaVerse.Mundo.InterioresPredios.ALTURA_TERREO;
      float dp = float.PositiveInfinity; string pn = "-";
      if (portas != null) foreach (var r in portas) { if (r == null) continue; var b = r.bounds; float dx = Mathf.Max(b.min.x - pj.x, 0f, pj.x - b.max.x), dz = Mathf.Max(b.min.z - pj.z, 0f, pj.z - b.max.z); float d = Mathf.Sqrt(dx * dx + dz * dz); if (d < dp) { dp = d; pn = r.name + " y " + b.min.y.ToString("F2") + ".." + b.max.y.ToString("F2"); } }
      sbd.Append($"[entrada {n}: raiz {(raiz == null ? "DESTRUÍDA" : (raiz == raizAgora ? "= a carregada" : "OUTRA " + raiz.gameObject.scene.name))}, ligado={lig}, caixa {(tc ? cx.min.ToString("F1") + ".." + cx.max.ToString("F1") : "SEM")}, jogador dentro da caixa={dentroCx}, portas {(portas == null ? 0 : portas.Count)} (mais perto {pn} a {dp:F2} m)] ");
    }
    return $"{n} entrada(s) {sbd}";
  }
  static string MatVitrine(Transform raiz) {
    foreach (Transform c in raiz) if (c.name.Split('.')[0] == "Vitrines_vidro" && c.TryGetComponent<Renderer>(out var r)) return string.Join("+", r.sharedMaterials.Select(m => m ? m.name : "null"));
    return "-";
  }

  static IEnumerator Prova() {
    var itens = Ler();
    var posAntes = jog.Posicao; float yawAntes = jog.transform.eulerAngles.y; float horaAntes = PipaVerse.CicloDiaNoite.Hora;
    var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); bool hudAntes = hud && hud.EsconderInicio;
    CartaoFora(); PipaVerse.CicloDiaNoite.DefinirHora(16.3f);   // 16:20, como no vídeo
    L($"t12 prova LP: {itens.Count} prédios LP; InterioresPredios {(PipaVerse.Mundo.InterioresPredios.Instancia ? PipaVerse.Mundo.InterioresPredios.Instancia.Resumo() : "AUSENTE")}; Desligado={PipaVerse.Mundo.InterioresPredios.Desligado}");
    int medidos = 0, semCol = 0, transp = 0, raios0 = 0, costas0 = 0, fundo0 = 0, raios1 = 0, costas1 = 0, fundo1 = 0, dentroInfo = 0, predBuraco = 0, lpRegistrado = 0;
    var feitos = new HashSet<string>(); var faltam = new List<string>();
    var resto = new List<Item>(itens); var aqui = posAntes; var ordem = new List<Item>();
    while (resto.Count > 0) { var n = resto.OrderBy(x => (x.p - aqui).sqrMagnitude).First(); ordem.Add(n); resto.Remove(n); aqui = n.p; }
    foreach (var it in ordem) {
      if (feitos.Contains(it.nome)) continue;
      LODGroup g = Raiz(it.nome);
      if (g == null) {
        if (!Lugar(it.vis, it.yaw, 18f, out var lp) && !Lugar(it.vis, it.yaw, 30f, out lp)) { L($"{it.nome}: sem lugar livre perto"); faltam.Add(it.nome); continue; }
        jog.Teleportar(lp);
        for (float t = 0; t < 10f && g == null; t += 0.25f) { yield return Olhar(it.vis.center, 0.25f); g = Raiz(it.nome); }
        if (g == null) { L($"{it.nome}: NÃO CARREGOU em 10 s (jogador em {lp:F1})"); faltam.Add(it.nome); continue; }
        yield return Olhar(it.vis.center, 0.5f);
      }
      var todosR = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
      foreach (var lg in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)) {
        if (lg == null || !lg.name.StartsWith("LP_") || lg.name.Contains("_medio") || feitos.Contains(lg.name)) continue;
        var item = itens.FirstOrDefault(x => x.nome == lg.name); if (item == null) continue;
        try {
          var r = lg.transform; var lods = lg.GetLODs();
          var r0 = lods.Length > 0 ? lods[0].renderers.Where(x => x != null).ToList() : new List<Renderer>();
          var r1 = lods.Length > 1 ? lods[lods.Length - 1].renderers.Where(x => x != null).ToList() : new List<Renderer>();
          if (!CaixaCol(r, out var mn, out var mx)) { semCol++; mn = item.cmin; mx = item.cmax; }
          int tr = r0.Concat(r1).SelectMany(x => x.sharedMaterials).Count(m => m != null && m.renderQueue >= 2500); transp += tr;
          var T0 = Juntar(r, r0); var c0 = Casca(T0, mn, mx, 1.5f);
          var T1 = Juntar(r, r1); var c1 = r1.Count > 0 ? Casca(T1, mn, mx, 2f) : (n: 0, costas: 0, fundo: 0, ex: "sem LOD1");
          raios0 += c0.n; costas0 += c0.costas; fundo0 += c0.fundo; raios1 += c1.n; costas1 += c1.costas; fundo1 += c1.fundo;
          if (c0.costas + c0.fundo + c1.costas + c1.fundo > 0) predBuraco++;
          // informativo: o que de outros sistemas está com o centro dentro da casca (30 cm para dentro)
          var dentro = new Bounds((mn + mx) * 0.5f + Vector3.up * 0.15f, (mx - mn) - new Vector3(0.6f, 0.6f, 0.6f)); var lista = new List<string>();
          Bounds bw = default; bool tbw = false; foreach (var x in r0) { if (tbw) bw.Encapsulate(x.bounds); else { bw = x.bounds; tbw = true; } }
          foreach (var x in todosR) {
            if (x == null || (tbw && !bw.Contains(x.bounds.center))) continue;
            if (!x.enabled || !x.gameObject.activeInHierarchy || x is ParticleSystemRenderer || x is LineRenderer || x is TrailRenderer) continue;
            if (x.transform.IsChildOf(r) || x.name.StartsWith("LP_") || x.name.EndsWith("_medio")) continue;   // lp2: "LOD1_medio" = cópia do próprio prédio no anel médio
            if (x.GetComponentInParent<PipaVerse.Jogador>() != null) continue;
            if (dentro.Contains(r.InverseTransformPoint(x.bounds.center))) lista.Add(x.name); }
          dentroInfo += lista.Count;
          medidos++; feitos.Add(lg.name);
          L($"{lg.name}: LOD0 {T0.cont} tri — raios {c0.n}, costas {c0.costas}, atravessa {c0.fundo} {c0.ex} | LOD1 {T1.cont} tri — raios {c1.n}, costas {c1.costas}, atravessa {c1.fundo} {c1.ex} | transparentes {tr} | dentro (info) {lista.Count} {string.Join(",", lista.Take(4))}");
        } catch (System.Exception ex) { L($"{lg.name}: ERRO na medida {ex.Message}"); }
      }
      if (!feitos.Contains(it.nome)) { L($"{it.nome}: carregou mas não foi medido"); faltam.Add(it.nome); }
      yield return null;
    }
    // ---- (2) InterioresPredios
    var inst = PipaVerse.Mundo.InterioresPredios.Instancia;
    int intOk = 0, intTot = 0; var intProb = new List<string>();
    if (inst == null) intProb.Add("InterioresPredios ausente");
    foreach (var ln in File.ReadAllLines(LISTA_INT)) {
      if (ln.StartsWith("#") || !ln.Contains(";")) continue; var a = ln.Split(';'); var nome = a[0]; var p0 = new Vector3(F(a[1]), F(a[2]), F(a[3])); intTot++;
      Transform raiz = RaizT(nome);
      if (raiz == null) { jog.Teleportar(new Vector3(p0.x, p0.y + 0.05f, p0.z - 25f)); for (float t = 0; t < 10f && raiz == null; t += 0.5f) { yield return Olhar(p0 + Vector3.up * 5f, 0.5f); raiz = RaizT(nome); } }
      if (raiz == null) { intProb.Add(nome + " não carregou"); L($"{nome}: NÃO CARREGOU"); continue; }
      yield return null;
      Bounds caixa = default; bool tem = false; Renderer porta = null, vitrine = null;
      foreach (Transform c in raiz) { var rr = c.GetComponent<Renderer>(); var b = c.name.Split('.')[0];
        if (b == "Corpo" && rr != null) { if (!tem) { caixa = rr.bounds; tem = true; } else caixa.Encapsulate(rr.bounds); }
        else if (b == "Porta" && rr != null && porta == null) porta = rr; else if (b == "Vitrines_vidro" && rr != null) vitrine = rr; }
      if (!tem) { intProb.Add(nome + " sem Corpo"); continue; }
      var frente = porta != null ? porta : vitrine; var pc = frente != null ? frente.bounds.center : caixa.center;
      var d = pc - caixa.center; d.y = 0f;
      var fora = Mathf.Abs(d.x) / Mathf.Max(caixa.extents.x, 0.1f) > Mathf.Abs(d.z) / Mathf.Max(caixa.extents.z, 0.1f) ? new Vector3(Mathf.Sign(d.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(d.z));
      var borda = new Vector3(fora.x != 0 ? (fora.x > 0 ? caixa.max.x : caixa.min.x) : pc.x, caixa.min.y, fora.z != 0 ? (fora.z > 0 ? caixa.max.z : caixa.min.z) : pc.z);
      var deFora = borda + fora * 8f + Vector3.Cross(Vector3.up, fora) * 2.5f; var alvo = new Vector3(pc.x, caixa.min.y + 1.5f, pc.z);
      if (Physics.Raycast(deFora + Vector3.up * 3f, Vector3.down, out var hc, 8f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) deFora.y = hc.point.y + 0.05f;
      jog.Teleportar(deFora); yield return Olhar(alvo, 2.5f);
      string e1 = Estado(nome), v1 = MatVitrine(raiz);
      // a porta aparece de fora? (linha do olho até a frente da loja: o 1º toque é do próprio prédio)
      var olho = deFora + Vector3.up * 1.6f; string bloqueio = "livre";
      if (Physics.Linecast(olho, alvo, out var hl, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore) && !hl.collider.transform.IsChildOf(raiz) && (hl.point - alvo).magnitude > 1.0f) bloqueio = hl.collider.name;
      if (FOTOS_INT.Contains(nome)) yield return Foto($"t12lp2_{nome}_fora_8m", alvo);
      var naPorta = new Vector3(pc.x, caixa.min.y, pc.z) - fora * 1.5f + fora * 0.2f;
      if (Physics.Raycast(naPorta + Vector3.up * 3f, Vector3.down, out var hp, 8f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) naPorta.y = hp.point.y + 0.05f;
      var olhaDentro = caixa.center - fora * 2f + Vector3.up * (caixa.min.y + 1.2f - caixa.center.y);
      jog.Teleportar(naPorta); yield return Olhar(olhaDentro, 1.0f);
      if ((jog.Posicao - naPorta).sqrMagnitude > 0.25f) {   // o teleporte não pegou / o jogador foi empurrado: tenta 2,5 m para dentro
        L($"  {nome}: jogador em {jog.Posicao:F2} em vez de {naPorta:F2} (empurrado/segurado); tentando 2,5 m para dentro");
        naPorta -= fora * 1.2f; jog.Teleportar(naPorta); yield return Olhar(olhaDentro, 1.0f); }
      for (float t = 0; t < 5f && !Estado(nome).StartsWith("ligado"); t += 0.5f) yield return Olhar(olhaDentro, 0.5f);
      string e2 = Estado(nome), v2 = MatVitrine(raiz); var pjPorta = jog.Posicao;
      string dg = Diag(nome, raiz, pjPorta);
      L($"  {nome} NA PORTA: pedido {naPorta:F2}, jogador {pjPorta:F2}, estado {e2} | {dg}");
      if (!e2.StartsWith("ligado")) L($"  {nome}: CLASSIFICAÇÃO {(dg.Contains("jogador dentro da caixa=True") || dg.Contains(" a 0,") || dg.Contains(" a 1,") || dg.Contains(" a 2,") || dg.Contains(" a 0.") || dg.Contains(" a 1.") || dg.Contains(" a 2.") ? "DEFEITO InterioresPredios (jogador dentro/na porta e o interior não ligou)" : "MEDIDOR (o jogador não ficou na porta)")}");
      jog.Teleportar(deFora); yield return Olhar(alvo, 2f);
      string e3 = Estado(nome);
      bool ok = e1.StartsWith("desligado") && e2.StartsWith("ligado") && e3.StartsWith("desligado") && (v1 == "-" || !v1.Contains("_transp")) && (v2 == "-" || v2.Contains("_transp")) && !bloqueio.StartsWith("LP_");
      if (ok) intOk++; else intProb.Add(nome);
      L($"{nome} (cena {raiz.gameObject.scene.name}): fora 8 m {e1} vitrine {v1} | na porta {e2} vitrine {v2} | saiu {e3} | linha até a porta: {bloqueio} → {(ok ? "OK" : "FALHOU")}");
    }
    if (inst != null) { lpRegistrado = inst.Lista().Split(' ').Count(x => x.StartsWith("LP_")); L("InterioresPredios: " + inst.Resumo() + " | LP_* registrados como prédio com interior: " + lpRegistrado); }
    // ---- fotos dos LP de perto (janelas/vitrines: casca fechada, sem vazio)
    foreach (var nome in FOTOS_LP) {
      var it = itens.FirstOrDefault(x => x.nome == nome); if (it == null) continue;
      if (!Lugar(it.vis, it.yaw, 12f, out var lp)) { L($"foto {nome}: sem lugar"); continue; }
      jog.Teleportar(lp); for (float t = 0; t < 8f && Raiz(nome) == null; t += 0.25f) yield return Olhar(it.vis.center, 0.25f);
      var g = Raiz(nome); if (g == null) { L($"foto {nome}: não carregou"); continue; }
      var alvo = new Vector3(it.vis.center.x, it.vis.min.y + 4f, it.vis.center.z); yield return Olhar(alvo, 1.5f);
      yield return Foto($"t12lp2_{nome}_12m", alvo);
    }
    // ---- devolve tudo
    fim.Invoke(jogo, null);
    var seco = new Vector3(372f, 0.3f, 300f); if (Physics.Raycast(seco + Vector3.up * 3f, Vector3.down, out var hs, 10f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) seco.y = hs.point.y + 0.05f;
    jog.Teleportar(PipaVerse.AguaMundo.Nivel(posAntes) == null ? posAntes : seco); jog.Virar(yawAntes);
    PipaVerse.CicloDiaNoite.DefinirHora(horaAntes); if (hud) hud.EsconderInicio = hudAntes; CartaoVolta();
    bool conv = raios0 == 0 || costas0 < raios0 / 2;   // sanidade da convenção de frente/costas
    bool passou = conv && medidos == itens.Count && transp == 0 && costas0 + fundo0 + costas1 + fundo1 == 0 && intOk == intTot && intTot > 0 && lpRegistrado == 0 && inst != null;
    L($"faltaram: {(faltam.Count == 0 ? "nenhum" : string.Join(", ", faltam.Distinct()))}; sem BoxCollider (caixa da lista) {semCol}; interiores com problema: {(intProb.Count == 0 ? "nenhum" : string.Join(", ", intProb))}{(conv ? "" : "; CONVENÇÃO frente/costas suspeita: medida não vale")}");
    L($"T12_LP={(passou ? "PASSOU" : "FALHOU")} (LP medidos {medidos}/{itens.Count}; casca LOD0: {raios0} raios, {costas0} de costas, {fundo0} atravessando; LOD1: {raios1} raios, {costas1} de costas, {fundo1} atravessando; prédios com buraco {predBuraco}; materiais transparentes {transp}; dentro da casca (info, não aparece) {dentroInfo}; interiores antigos OK {intOk}/{intTot}; LP_* no InterioresPredios {lpRegistrado})");
    L($"FIM (jogador devolvido em {jog.Posicao:F1}, hora {horaAntes:F2})");
  }
}
