// t25 rodada2 (12/11/2026 23:45) — "o mais da frente mostrando por dentro": o Predio_93_mega_moduler_apartment_building (Bairro_Centro/
// PrediosNovos, caixa x 398–432 z 355–377, na esquina da avenida central com o bulevar) é um .glb do Sketchfab com as janelas como VÃOS
// ABERTOS (sem vidro e sem sala atrás) e material de um lado só (_Cull=2). Medido na foto de raio (fotos/raio/antes_93_*.png e
// antes.txt da Fase B): 1.308–1.368 raios por fachada ATRAVESSAM o prédio inteiro pelas janelas (azul) e 79–150 batem em face de
// costas que some (vermelho) → de fora se vê o céu/a rua do outro lado e o avesso das paredes = "mostrando por dentro".
// Correção (fechar buraco de modelo já aprovado = correção de bug; nenhum vértice do prédio muda, nenhuma outra peça é tocada):
//   cria UM filho "Fundo_janelas_t25": caixa fechada escura (12 triângulos) DENTRO do prédio, recuada FUNDO_RECUO da face da parede
//   de cada lado (medida por raio na própria malha) e do chão até a cornija (o telhado mansarda fica de fora para não furar o telhado).
//   Pelas janelas passa a aparecer o fundo escuro de um cômodo, como janela de verdade de dia; nada atravessa mais.
// ARG: simular (só mede: paredes, cornija, raios que atravessam antes/depois — não grava) | aplicar (cria a caixa + material/malha em
//      PrediosCentro/Fundo/ e salva a cena) | desfazer (apaga o filho e os assets, salva a cena).
// Roda FORA do Play, cena ReeloCity aberta, com a trava do Unity (o coordenador). Saída: t25_predios/rodada2/fundo93_<ARG>.txt
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  const string ARG = "@ARG@";
  const string NOME = "Predio_93_mega_moduler_apartment_building";
  const string FILHO = "Fundo_janelas_t25";
  const string PASTA = "Assets/PipaVerse/Cenario/ReeloCity/PrediosCentro/Fundo";
  const float FUNDO_RECUO = 0.55f;   // m atrás da face da parede (passa do requadro/peitoril das janelas)
  const string SAIDA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t25_predios/rodada2/fundo93_";

  // triângulos do LOD0 em mundo (só opacos; mesma regra da foto de raio)
  static List<Vector3> Tris(Transform raiz, bool comFundo) {
    var V = new List<Vector3>(); var lg = raiz.GetComponentInChildren<LODGroup>();
    IEnumerable<Renderer> rs = lg ? lg.GetLODs()[0].renderers.Where(r => r) : raiz.GetComponentsInChildren<MeshRenderer>(true).Where(r => !r.name.EndsWith("_LOD1"));
    if (comFundo) { var f = raiz.Find(FILHO); if (f) rs = rs.Concat(f.GetComponents<MeshRenderer>()); }
    foreach (var r in rs) { var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue; var m = mf.sharedMesh;
      Vector3[] vs; try { vs = m.vertices; } catch { continue; } var M = r.localToWorldMatrix;
      for (int s = 0; s < m.subMeshCount && s < r.sharedMaterials.Length; s++) { var mat = r.sharedMaterials[s]; if (!mat || mat.renderQueue >= 3000) continue;
        var ix = m.GetTriangles(s); for (int i = 0; i < ix.Length; i++) V.Add(M.MultiplyPoint3x4(vs[ix[i]])); } }
    return V; }
  // raio horizontal com baldes de 1 m (y, largura) por lado — senão são 360 mil triângulos por raio
  sealed class Grade { public List<Vector3> V; public int eixo, outro, BW, BH; public Vector3 mn; public List<int>[] bal; }
  static Grade Montar(List<Vector3> V, Bounds b, int lado) {
    var g = new Grade { V = V, eixo = lado < 2 ? 0 : 2, outro = lado < 2 ? 2 : 0, mn = b.min };
    g.BW = Mathf.CeilToInt(b.size[g.outro]) + 1; g.BH = Mathf.CeilToInt(b.size.y) + 1; g.bal = new List<int>[g.BW * g.BH];
    for (int k = 0; k < V.Count; k += 3) { Vector3 a = V[k], c = V[k + 1], d = V[k + 2];
      int y0 = Mathf.Clamp((int)(Mathf.Min(a.y, c.y, d.y) - g.mn.y), 0, g.BH - 1), y1 = Mathf.Clamp((int)(Mathf.Max(a.y, c.y, d.y) - g.mn.y), 0, g.BH - 1);
      int w0 = Mathf.Clamp((int)(Mathf.Min(a[g.outro], c[g.outro], d[g.outro]) - g.mn[g.outro]), 0, g.BW - 1), w1 = Mathf.Clamp((int)(Mathf.Max(a[g.outro], c[g.outro], d[g.outro]) - g.mn[g.outro]), 0, g.BW - 1);
      for (int y = y0; y <= y1; y++) for (int w = w0; w <= w1; w++) (g.bal[y * g.BW + w] ??= new List<int>()).Add(k); }
    return g; }
  static float Raio(Grade g, Vector3 o, Vector3 D) { float best = 1e9f;
    var l = g.bal[Mathf.Clamp((int)(o.y - g.mn.y), 0, g.BH - 1) * g.BW + Mathf.Clamp((int)(o[g.outro] - g.mn[g.outro]), 0, g.BW - 1)]; if (l == null) return -1f;
    foreach (var k in l) { Vector3 v0 = g.V[k], e1 = g.V[k + 1] - v0, e2 = g.V[k + 2] - v0; var h = Vector3.Cross(D, e2); float det = Vector3.Dot(e1, h);
      if (Mathf.Abs(det) < 1e-9f) continue; float f = 1 / det; var s = o - v0; float u = f * Vector3.Dot(s, h); if (u < 0 || u > 1) continue;
      var q = Vector3.Cross(s, e1); float vv = f * Vector3.Dot(D, q); if (vv < 0 || u + vv > 1) continue; float t = f * Vector3.Dot(e2, q); if (t > 1e-4f && t < best) best = t; }
    return best < 1e8f ? best : -1f; }

  const string CENA = "Assets/PipaVerse/Cenas/ReeloCity.unity";
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var sc = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(CENA); bool abri = false;
    if (!sc.IsValid() || !sc.isLoaded) { sc = EditorSceneManager.OpenScene(CENA, OpenSceneMode.Additive); abri = true; }
    try { Physics.SyncTransforms(); return Run0(); }
    finally { if (abri) EditorSceneManager.CloseScene(sc, true); }
  }
  static string Run0() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var log = new StringBuilder(); void L(string s) { log.AppendLine(s); }
    var alvos = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => t.name == NOME && t.gameObject.scene.IsValid()).ToList();
    L($"t25 fundo93 '{ARG}' {System.DateTime.Now:dd/MM HH:mm:ss}; cena {EditorSceneManager.GetActiveScene().path}; prédios '{NOME}': {alvos.Count}");
    if (alvos.Count == 0) { System.IO.File.WriteAllText(SAIDA + ARG + ".txt", log.ToString()); return "ERRO: prédio não achado na cena aberta"; }
    bool mudou = false;
    foreach (var raiz in alvos) {
      var velho = raiz.Find(FILHO);
      if (ARG == "desfazer") { if (velho) { Object.DestroyImmediate(velho.gameObject); mudou = true; L($"{raiz.name}: fundo apagado"); } continue; }
      if (velho && ARG == "aplicar") { L($"{raiz.name}: já tem {FILHO} — não refiz"); continue; }
      var V = Tris(raiz, false); if (V.Count == 0) { L($"{raiz.name}: sem malha legível"); continue; }
      var b = new Bounds(V[0], Vector3.zero); foreach (var v in V) b.Encapsulate(v);
      float H = b.size.y; L($"{raiz.name}: {V.Count / 3} triângulos, caixa {b.min:F2}..{b.max:F2}");
      // 1) parede de cada lado = distância mais comum (moda, 5 cm) dos raios na faixa 15–55% da altura, no meio 80% da largura
      var parede = new float[4]; var topoLado = new float[4];
      for (int lado = 0; lado < 4; lado++) {
        int eixo = lado < 2 ? 0 : 2, outro = lado < 2 ? 2 : 0; float sin = lado % 2 == 0 ? 1 : -1; var D = Vector3.zero; D[eixo] = sin;
        float ini = sin > 0 ? b.min[eixo] - 1 : b.max[eixo] + 1; var hist = new Dictionary<int, int>(); var G = Montar(V, b, lado);
        for (float y = b.min.y + 0.15f * H; y <= b.min.y + 0.55f * H; y += 0.25f) for (float w = b.min[outro] + 0.1f * b.size[outro]; w <= b.max[outro] - 0.1f * b.size[outro]; w += 0.25f) {
          var o = Vector3.zero; o.y = y; o[outro] = w; o[eixo] = ini; float t = Raio(G, o, D); if (t < 0) continue; int c = Mathf.RoundToInt(t / 0.05f); hist[c] = hist.TryGetValue(c, out var n) ? n + 1 : 1; }
        if (hist.Count == 0) { L($"  lado {lado}: sem parede — abortado"); parede = null; break; }
        float tp = hist.OrderByDescending(kv => kv.Value).First().Key * 0.05f; parede[lado] = ini + sin * tp;
        // 2) cornija: a linha mais alta em que ≥ 40% dos raios ainda batem na parede (±0,15 m)
        topoLado[lado] = b.min.y;
        for (float y = b.min.y + 0.5f; y <= b.max.y; y += 0.25f) { int na = 0, tot = 0;
          for (float w = b.min[outro] + 0.1f * b.size[outro]; w <= b.max[outro] - 0.1f * b.size[outro]; w += 0.5f) { var o = Vector3.zero; o.y = y; o[outro] = w; o[eixo] = ini; float t = Raio(G, o, D); tot++; if (t >= 0 && Mathf.Abs(t - tp) <= 0.15f) na++; }
          if (tot > 0 && na >= 0.4f * tot) topoLado[lado] = y; }
        L($"  lado {lado} ({(lado < 2 ? "X" : "Z")}{(sin > 0 ? "−" : "+")}): parede em {parede[lado]:F2} (raio {tp:F2} m), parede até y {topoLado[lado]:F2}"); }
      if (parede == null) continue;
      float x0 = parede[0] + FUNDO_RECUO, x1 = parede[1] - FUNDO_RECUO, z0 = parede[2] + FUNDO_RECUO, z1 = parede[3] - FUNDO_RECUO;
      float y0 = b.min.y + 0.05f, y1 = topoLado.Min() - 0.30f;
      if (x1 - x0 < 2f || z1 - z0 < 2f || y1 - y0 < 3f) { L($"  caixa inválida x {x0:F2}..{x1:F2} z {z0:F2}..{z1:F2} y {y0:F2}..{y1:F2} — não apliquei"); continue; }
      L($"  FUNDO: x {x0:F2}..{x1:F2}  z {z0:F2}..{z1:F2}  y {y0:F2}..{y1:F2} (recuo {FUNDO_RECUO} m da parede, 0,30 m abaixo da cornija)");
      // 3) raios que atravessam ANTES x DEPOIS (com a caixa simulada), por lado, na altura das paredes (até a cornija)
      var cx = new List<Vector3>(); var cmin = new Vector3(x0, y0, z0); var cmax = new Vector3(x1, y1, z1);
      Vector3 P(int i) => new Vector3((i & 1) == 0 ? cmin.x : cmax.x, (i & 2) == 0 ? cmin.y : cmax.y, (i & 4) == 0 ? cmin.z : cmax.z);
      int[] faces = { 0, 2, 6, 4,  1, 5, 7, 3,  0, 4, 5, 1,  2, 3, 7, 6,  0, 1, 3, 2,  4, 6, 7, 5 };   // −X +X −Y +Y −Z +Z (normal para fora)
      for (int f = 0; f < 6; f++) { var q = faces.Skip(f * 4).Take(4).Select(P).ToArray(); cx.AddRange(new[] { q[0], q[1], q[2], q[0], q[2], q[3] }); }
      var V2 = new List<Vector3>(V); V2.AddRange(cx);
      for (int lado = 0; lado < 4; lado++) { int eixo = lado < 2 ? 0 : 2, outro = lado < 2 ? 2 : 0; float sin = lado % 2 == 0 ? 1 : -1; var D = Vector3.zero; D[eixo] = sin;
        float ini = sin > 0 ? b.min[eixo] - 1 : b.max[eixo] + 1; int a1 = 0, a2 = 0, tot = 0, fora = 0; var G1 = Montar(V, b, lado); var G2 = Montar(V2, b, lado);
        for (float y = b.min.y + 0.25f; y <= y1; y += 0.25f) for (float w = b.min[outro] + 0.125f; w <= b.max[outro]; w += 0.25f) {
          var o = Vector3.zero; o.y = y; o[outro] = w; o[eixo] = ini; tot++; float t1 = Raio(G1, o, D), t2 = Raio(G2, o, D); if (t1 < 0) a1++; if (t2 < 0) a2++;
          // a caixa NUNCA pode ser o 1º toque numa parede cheia: se antes o raio batia na parede e agora bate antes dela, a caixa saiu para fora
          if (t1 >= 0 && t2 >= 0 && t2 < t1 - 0.01f) fora++; }
        L($"  lado {lado}: raios {tot}, atravessam ANTES {a1} → DEPOIS {a2}; caixa aparecendo na frente de parede: {fora} (tem que ser 0)"); }
      if (ARG != "aplicar") continue;
      // 4) grava: malha + material + filho (estático como o pai)
      if (!AssetDatabase.IsValidFolder(PASTA)) AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario/ReeloCity/PrediosCentro", "Fundo");
      var matArq = PASTA + "/Fundo_janela_escuro.mat"; var mat = AssetDatabase.LoadAssetAtPath<Material>(matArq);
      if (!mat) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); mat.name = "Fundo_janela_escuro";
        mat.SetColor("_BaseColor", new Color(0.055f, 0.05f, 0.048f)); mat.SetFloat("_Smoothness", 0.05f); mat.SetFloat("_Metallic", 0f); mat.enableInstancing = true;
        AssetDatabase.CreateAsset(mat, matArq); }
      var go = new GameObject(FILHO); go.transform.SetParent(raiz, false);   // transform local identidade; a malha é escrita no espaço local
      var W2L = go.transform.worldToLocalMatrix; var mesh = new Mesh { name = "Fundo_93_" + raiz.GetInstanceID() };
      var vs = new List<Vector3>(); var ns = new List<Vector3>(); var ts = new List<int>();
      Vector3[] nrm = { Vector3.left, Vector3.right, Vector3.down, Vector3.up, Vector3.back, Vector3.forward };
      for (int f = 0; f < 6; f++) { int b0 = vs.Count; foreach (var i in faces.Skip(f * 4).Take(4)) { vs.Add(W2L.MultiplyPoint3x4(P(i))); ns.Add(W2L.MultiplyVector(nrm[f]).normalized); }
        ts.AddRange(new[] { b0, b0 + 1, b0 + 2, b0, b0 + 2, b0 + 3 }); }
      mesh.SetVertices(vs); mesh.SetNormals(ns); mesh.SetTriangles(ts, 0); mesh.RecalculateBounds();
      var arq = PASTA + "/Fundo_93_" + alvos.IndexOf(raiz) + ".asset"; AssetDatabase.CreateAsset(mesh, arq);
      go.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;
      mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
      GameObjectUtility.SetStaticEditorFlags(go, GameObjectUtility.GetStaticEditorFlags(raiz.gameObject)); go.layer = raiz.gameObject.layer;
      mudou = true; L($"  APLICADO: {FILHO} (12 triângulos) em {arq}, material {matArq}");
    }
    if (ARG == "desfazer") { AssetDatabase.DeleteAsset(PASTA); }
    if (mudou) { AssetDatabase.SaveAssets(); var c = alvos[0].gameObject.scene; EditorSceneManager.MarkSceneDirty(c); EditorSceneManager.SaveScene(c); L("cena salva"); }
    System.IO.File.WriteAllText(SAIDA + ARG + ".txt", log.ToString());
    return log.ToString();
  }
}
