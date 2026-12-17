// t35 FRENTE 3 (rodada 3, 13/11) — fora do Play, com a trava. "Tem essa cerca aí mas tá faltando coisa embaixo dela."
// A prova2 (fase C, 00:27) mostrou: 116 pontos da base da balaustrada da laje sem apoio; 93 são VÃO DE VERDADE (6 cm para dentro ainda
// sem nada embaixo, vão de 2,76–3,07 m até a rua), quase todos na frente SUL (x −87…−62, z 368–371) e 3 na quina leste (x −51, z 374).
// Causa: o t35_frente pôs a balaustrada original do R1 acompanhando a frente da laje com "maior movimento 1,55 m", mas a frente nova da
// laje (Laje_Principal_Base) é irregular (z 369,85…370,74 nos raios da prova) e em vários trechos a balaustrada ficou até ~1 m PARA FORA
// do muro, no ar sobre a rua.
// Conserto: a balaustrada vem para cima do muro (a laje do R1 é a aprovada; não se aumenta a laje sobre a calçada). Para cada frente
// (sul: empurra em +z, função de x; leste: em −x, função de z; norte/oeste do mesmo jeito se aparecer), em faixas de 0,25 m:
//   s(faixa) = menor deslocamento (passo 1 cm, até 2 m) que põe TODOS os pontos de base sem apoio daquela faixa em cima da laje (apoio a ≤ 5 cm)
//   + folga de 3 cm; o perfil s é dilatado 1 faixa para cada lado e interpolado linear entre os centros das faixas (sem degrau = nada rasga;
//   balaústre de 10 cm anda inteiro). Todo vértice da balaustrada a até 1,6 m da borda daquela frente e acima de y 14,9 anda s(x) (ou s(z)).
// Confere DEPOIS com a mesma medida da prova (base 0,25 m, raio de 0,3 m acima até 5 cm abaixo, sem a própria cerca): tem que dar 0 vão.
// ARG: simular | aplicar. aplicar só grava se: vão depois = 0, maior deslocamento ≤ 1,6 m. Backup do asset em t35_cerca/rodada3/antes/.
// Saída t35_cerca/rodada3/frente3_<ARG>.txt.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic; using System.IO; using System.Text;
public static class Script {
  const string ARG = "aplicar";
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t35_cerca/rodada3/";
  const float X0 = -109.45f, X1 = -50.20f, Z0 = 369.85f, Z1 = 395.30f;   // caixa da Laje_Principal_Base
  const float BIN = 0.25f, FAIXA = 1.6f;
  static Collider col;
  // mesma medida da prova: raio de 0,3 m acima do ponto até 30 m abaixo, ignorando a cerca; apoio = primeiro toque a ≤ 5 cm abaixo
  static bool Apoio(Vector3 p) {
    float melhor = 99f;
    foreach (var h in Physics.RaycastAll(p + Vector3.up * 0.3f, Vector3.down, 30f, ~0, QueryTriggerInteraction.Ignore)) if (h.collider != col && h.distance < melhor) melhor = h.distance;
    return melhor - 0.3f <= 0.05f;
  }
  // pontos de base: menor y por célula de 0,25 m que também é o mínimo local (±2 células) — igual à prova
  static List<Vector3> Base(Vector3[] W) {
    var cel = new Dictionary<(int, int), Vector3>();
    foreach (var w in W) { if (w.x < -110 || w.x > -49.5f || w.z < 368 || w.z > 396 || w.y < 14.9f) continue;
      var k = (Mathf.FloorToInt(w.x / 0.25f), Mathf.FloorToInt(w.z / 0.25f)); if (!cel.TryGetValue(k, out var o) || w.y < o.y) cel[k] = w; }
    var res = new List<Vector3>();
    foreach (var kv in cel) { float mloc = 1e9f; for (int a = -2; a <= 2; a++) for (int c = -2; c <= 2; c++) if (cel.TryGetValue((kv.Key.Item1 + a, kv.Key.Item2 + c), out var q)) mloc = Mathf.Min(mloc, q.y);
      if (kv.Value.y <= mloc + 0.01f) res.Add(kv.Value); }
    return res;
  }
  // frente de cada ponto: 0 sul (+z), 1 norte (−z), 2 oeste (+x), 3 leste (−x) — a borda da caixa mais perto
  static int Frente(Vector3 p) { var d = new[] { Mathf.Abs(p.z - Z0), Mathf.Abs(p.z - Z1), Mathf.Abs(p.x - X0), Mathf.Abs(p.x - X1) }; int f = 0; for (int i = 1; i < 4; i++) if (d[i] < d[f]) f = i; return f; }
  static readonly Vector3[] DIR = { Vector3.forward, Vector3.back, Vector3.right, Vector3.left };
  static float Param(int f, Vector3 p) => f < 2 ? p.x : p.z;
  static float DistBorda(int f, Vector3 p) => f == 0 ? Mathf.Abs(p.z - Z0) : f == 1 ? Mathf.Abs(p.z - Z1) : f == 2 ? Mathf.Abs(p.x - X0) : Mathf.Abs(p.x - X1);

  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO: em Play/compilando";
    var cena = UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/PipaVerse/Cenas/ReeloCity.unity"); bool abri = false;
    if (!cena.isLoaded) { cena = EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity", OpenSceneMode.Additive); abri = true; }
    var log = new StringBuilder();
    try {
      Physics.SyncTransforms();
      var go = GameObject.Find("ReeloCityBairros/Bairro_LajeNova/Guarda_corpos"); if (!go) return "ERRO: sem Guarda_corpos";
      col = go.GetComponent<Collider>(); var t = go.transform; var mf = go.GetComponent<MeshFilter>(); var m = mf.sharedMesh;
      var V = m.vertices; var W = V.Select(v => t.TransformPoint(v)).ToArray();
      var base0 = Base(W); var sem = base0.Where(p => !Apoio(p)).ToList();
      log.AppendLine($"{ARG}: base da cerca da laje {base0.Count} pontos, sem apoio ANTES {sem.Count}");
      // perfil de deslocamento por frente
      var perfis = new Dictionary<int, SortedDictionary<int, float>>(); float maior = 0; int impossivel = 0;
      foreach (var g in sem.GroupBy(p => (Frente(p), Mathf.FloorToInt(Param(Frente(p), p) / BIN)))) {
        int f = g.Key.Item1; float s = -1;
        for (float d = 0f; d <= 2.0001f; d += 0.01f) { var dd = d; if (g.All(p => Apoio(p + DIR[f] * dd))) { s = d; break; } }
        if (s < 0) { impossivel++; log.AppendLine($"   frente {f} faixa {g.Key.Item2 * BIN:F2}: nem 2 m resolve ({g.Count()} pts)"); continue; }
        s += 0.03f; if (!perfis.TryGetValue(f, out var pf)) perfis[f] = pf = new SortedDictionary<int, float>();
        pf[g.Key.Item2] = Mathf.Max(pf.TryGetValue(g.Key.Item2, out var v0) ? v0 : 0, s); maior = Mathf.Max(maior, s); }
      // dilata 1 faixa para cada lado
      foreach (var f in perfis.Keys.ToList()) { var pf = perfis[f]; var nv = new SortedDictionary<int, float>(pf);
        foreach (var kv in pf) for (int a = -1; a <= 1; a++) { int k = kv.Key + a; nv[k] = Mathf.Max(nv.TryGetValue(k, out var q) ? q : 0, kv.Value); }
        perfis[f] = nv; log.AppendLine($"   frente {new[] { "SUL", "NORTE", "OESTE", "LESTE" }[f]}: {nv.Count} faixas, de {nv.Keys.Min() * BIN:F2} a {(nv.Keys.Max() + 1) * BIN:F2}, deslocamento máx {nv.Values.Max():F2} m"); }
      System.Func<int, float, float> S = (f, u) => {   // interpolação linear entre centros de faixa (0 fora)
        if (!perfis.TryGetValue(f, out var pf)) return 0f; float c = u / BIN - 0.5f; int k0 = Mathf.FloorToInt(c); float a = c - k0;
        float v0 = pf.TryGetValue(k0, out var x0) ? x0 : 0f, v1 = pf.TryGetValue(k0 + 1, out var x1) ? x1 : 0f; return Mathf.Lerp(v0, v1, a); };
      // move os vértices
      var W2 = (Vector3[])W.Clone(); int movidos = 0;
      for (int i = 0; i < W.Length; i++) { var w = W[i]; if (w.y < 14.9f || w.x < -111 || w.x > -48.5f || w.z < 366.5f || w.z > 397) continue;
        var desl = Vector3.zero;
        for (int f = 0; f < 4; f++) { if (!perfis.ContainsKey(f) || DistBorda(f, w) > FAIXA) continue; float s = S(f, Param(f, w)); if (s > 0) desl += DIR[f] * s; }
        if (desl != Vector3.zero) { W2[i] = w + desl; movidos++; } }
      // confere depois (colisor da cerca não entra na conta; a laje é que dá o apoio)
      var base1 = Base(W2); int vao1 = base1.Count(p => !Apoio(p));
      // a cerca movida não pode entrar nas floreiras/caixa: vértice movido dentro de outro colisor
      int dentro = 0; for (int i = 0; i < W.Length; i++) if (W2[i] != W[i]) foreach (var c in Physics.OverlapSphere(W2[i], 0.005f, ~0, QueryTriggerInteraction.Ignore)) if (c != col && c.name != "Laje_Principal_Base") { dentro++; break; }
      log.AppendLine($"   vértices movidos {movidos} de {W.Length}; maior deslocamento {maior:F2} m; faixas sem solução {impossivel}");
      log.AppendLine($"DEPOIS: base {base1.Count} pontos, sem apoio {vao1} | vértices movidos que entram em outro objeto: {dentro}");
      bool ok = vao1 == 0 && maior <= 1.6f && impossivel == 0 && dentro == 0;
      log.AppendLine(ok ? "CRITÉRIO OK" : "CRITÉRIO NÃO ATENDIDO — não aplicar");
      if (ARG == "aplicar") {
        if (!ok) log.AppendLine("NÃO APLICADO");
        else {
          var arq = AssetDatabase.GetAssetPath(m); Directory.CreateDirectory(PASTA + "antes");
          var raiz = Path.GetFullPath(Application.dataPath + "/..") + "/";
          if (!string.IsNullOrEmpty(arq) && !File.Exists(PASTA + "antes/" + Path.GetFileName(arq))) File.Copy(raiz + arq, PASTA + "antes/" + Path.GetFileName(arq));
          var V2 = W2.Select(w => t.InverseTransformPoint(w)).ToArray();
          m.vertices = V2; m.RecalculateBounds(); EditorUtility.SetDirty(m);
          var mc = go.GetComponent<MeshCollider>(); if (mc) { mc.sharedMesh = null; mc.sharedMesh = m; EditorUtility.SetDirty(mc); }
          AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(cena); bool salvo = EditorSceneManager.SaveScene(cena);
          log.AppendLine($"APLICADO: {arq} regravado, colisor atualizado, cena salva={salvo}; backup em {PASTA}antes/");
        }
      }
    } catch (System.Exception e) { log.AppendLine("EXCEÇÃO " + e); }
    finally { if (abri) EditorSceneManager.CloseScene(cena, true); }
    Directory.CreateDirectory(PASTA); File.WriteAllText(PASTA + "frente3_" + ARG + ".txt", log.ToString());
    return log.ToString().Replace("\n", " | ");
  }
}
