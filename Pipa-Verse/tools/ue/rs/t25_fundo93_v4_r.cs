// t25 rodada5 v4 (13/11, avaliador Fase E): igual à v3, mas os 6 vãos do lado Z− 'pulados por placa funda' (as águas-furtadas da mansarda,
// recuadas > 1,5 m da parede mais comum; na Play da Fase E ainda 90 raios vermelhos = avesso que some) ganham placa quando o anel é
// coerente (parede de frente do anel com variação ≤ 1 m e placa ≤ 6 m da moda). As mesmas travas da v3 (retângulo cortado se sairia na
// frente de parede; conferência 8/8 e 4/4) continuam valendo. ARG 'aplicar' REFAZ o filho Fundo_janelas_t25 (apaga o da v3 antes).
// t25 rodada2 (12/11/2026 23:45) — "o mais da frente mostrando por dentro": o Predio_93_mega_moduler_apartment_building (Bairro_Centro/
// PrediosNovos, caixa x 398–432 z 355–377, na esquina da avenida central com o bulevar) é um .glb do Sketchfab com as janelas como VÃOS
// ABERTOS (sem vidro e sem sala atrás) e material de um lado só (_Cull=2). Medido na foto de raio (fotos/raio/antes_93_*.png e
// antes.txt da Fase B): 1.308–1.368 raios por fachada ATRAVESSAM o prédio inteiro pelas janelas (azul) e 79–150 batem em face de
// costas que some (vermelho) → de fora se vê o céu/a rua do outro lado e o avesso das paredes = "mostrando por dentro".
// Correção v2 (00:10, depois da recusa da simulação das 23:53: a caixa única saía em sacadas/reentrâncias — "na frente de parede"
// 176/1076/1586/1586): UMA PLACA ESCURA ATRÁS DE CADA VÃO, medida por raio célula a célula (0,25 m) em cada fachada.
//   - célula "vão" = o raio de fora não bate em nada ou bate primeiro numa face de costas (o azul/vermelho da foto de raio);
//   - vãos ligados (4-vizinhos) formam um buraco; buraco que encosta na borda da grade (contorno do prédio, telhado) ou > 16 m² é ignorado;
//   - profundidade da placa = a face de parede MAIS FUNDA do anel de células em volta do buraco + 15 cm (fica atrás do requadro);
//   - o buraco vira retângulos (corridas de linha juntadas na vertical), cada um com 0,125 m de sobra por lado, que fica atrás do anel.
//   Nenhum vértice do prédio muda; é um filho "Fundo_janelas_t25" com as placas (2 triângulos por retângulo), material escuro.
//   Conferência no simular (obrigatória para aplicar): "placa na frente de parede" = 0 (raio que antes batia numa parede de frente e agora
//   bate antes numa placa, com a parede até 1 m atrás dela) e "vão/avesso visível" caindo ao contorno, numa grade normal e noutra deslocada de 0,125 m.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  const string ARG = "simular";
  const string NOME = "Predio_93_mega_moduler_apartment_building";
  const string FILHO = "Fundo_janelas_t25";
  const string PASTA = "Assets/PipaVerse/Cenario/ReeloCity/PrediosCentro/Fundo";
  const string SAIDA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t25_predios/rodada5/fundo93_v4_";

  // triângulos do LOD0 em mundo (só opacos; mesma regra da foto de raio)
  static List<Vector3> Tris(Transform raiz, bool comFundo) {
    var V = new List<Vector3>(); var lg = raiz.GetComponentInChildren<LODGroup>();
    IEnumerable<Renderer> rs = lg ? lg.GetLODs()[0].renderers.Where(r => r) : raiz.GetComponentsInChildren<MeshRenderer>(true).Where(r => !r.name.EndsWith("_LOD1"));
    if (comFundo) { var f = raiz.Find(FILHO); if (f) rs = rs.Concat(f.GetComponents<MeshRenderer>()); }
    foreach (var r in rs) { var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue; var m = mf.sharedMesh;
      Vector3[] vs; try { vs = m.vertices; } catch { continue; } var M = r.localToWorldMatrix;
      for (int s = 0; s < m.subMeshCount && s < r.sharedMaterials.Length; s++) { var mat = r.sharedMaterials[s]; if (!mat || mat.renderQueue >= 3000) continue;
        var ix = m.GetTriangles(s); bool esp = M.determinant < 0;
        for (int i = 0; i < ix.Length; i += 3) { V.Add(M.MultiplyPoint3x4(vs[ix[i]])); if (esp) { V.Add(M.MultiplyPoint3x4(vs[ix[i + 2]])); V.Add(M.MultiplyPoint3x4(vs[ix[i + 1]])); } else { V.Add(M.MultiplyPoint3x4(vs[ix[i + 1]])); V.Add(M.MultiplyPoint3x4(vs[ix[i + 2]])); } } } }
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
  static float Raio(Grade g, Vector3 o, Vector3 D) => RaioK(g, o, D, out _);
  // frente = normal geométrica (Cross) contra o raio, como na foto de raio (d < 0,2: rasante conta como parede)
  static bool Frente(Grade g, int k, Vector3 D) => Vector3.Dot(Vector3.Cross(g.V[k + 1] - g.V[k], g.V[k + 2] - g.V[k]).normalized, D) < 0.2f;
  static float RaioK(Grade g, Vector3 o, Vector3 D, out int bk, int placasDe = int.MaxValue) { float best = 1e9f; bk = -1;
    var l = g.bal[Mathf.Clamp((int)(o.y - g.mn.y), 0, g.BH - 1) * g.BW + Mathf.Clamp((int)(o[g.outro] - g.mn[g.outro]), 0, g.BW - 1)]; if (l == null) return -1f;
    foreach (var k in l) { Vector3 v0 = g.V[k], e1 = g.V[k + 1] - v0, e2 = g.V[k + 2] - v0; var h = Vector3.Cross(D, e2); float det = Vector3.Dot(e1, h);
      if (Mathf.Abs(det) < 1e-9f) continue; float f = 1 / det; var s = o - v0; float u = f * Vector3.Dot(s, h); if (u < 0 || u > 1) continue;
      var q = Vector3.Cross(s, e1); float vv = f * Vector3.Dot(D, q); if (vv < 0 || u + vv > 1) continue; float t = f * Vector3.Dot(e2, q);
      if (k >= placasDe && Vector3.Dot(Vector3.Cross(e1, e2), D) >= 0) continue;   // placa de costas: o material corta (Cull Back), não aparece
      if (t > 1e-4f && t < best) { best = t; bk = k; } }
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
      // v4: o filho da v3 fica fora das contas (Tris só lê o LOD0); no 'aplicar' ele é apagado e refeito depois da conferência
      var V = Tris(raiz, false); if (V.Count == 0) { L($"{raiz.name}: sem malha legível"); continue; }
      var b = new Bounds(V[0], Vector3.zero); foreach (var v in V) b.Encapsulate(v);
      float H = b.size.y; L($"{raiz.name}: {V.Count / 3} triângulos, caixa {b.min:F2}..{b.max:F2}");
      // 1) por fachada: grade de raios de 0,25 m → vãos → buracos → retângulos de placa
      const float PS = 0.25f; var placas = new List<Vector3>(); int nRet = 0; var fechadas = new HashSet<(int, int, int)>();
      for (int lado = 0; lado < 4; lado++) {
        int eixo = lado < 2 ? 0 : 2, outro = lado < 2 ? 2 : 0; float sin = lado % 2 == 0 ? 1 : -1; var D = Vector3.zero; D[eixo] = sin;
        float ini = sin > 0 ? b.min[eixo] - 1 : b.max[eixo] + 1; var G = Montar(V, b, lado);
        int W = Mathf.CeilToInt(b.size[outro] / PS), Hh = Mathf.CeilToInt(b.size.y / PS);
        var tt = new float[W, Hh]; var vao = new bool[W, Hh];
        for (int iy = 0; iy < Hh; iy++) for (int iw = 0; iw < W; iw++) {
          var o = Vector3.zero; o.y = b.min.y + (iy + 0.5f) * PS; o[outro] = b.min[outro] + (iw + 0.5f) * PS; o[eixo] = ini;
          float t = RaioK(G, o, D, out int k); tt[iw, iy] = t; vao[iw, iy] = t < 0 || !Frente(G, k, D); }
        var hist = new Dictionary<int, int>(); for (int iy = 0; iy < Hh; iy++) for (int iw = 0; iw < W; iw++) if (!vao[iw, iy]) { int c = Mathf.RoundToInt(tt[iw, iy] / 0.05f); hist[c] = hist.TryGetValue(c, out var nh) ? nh + 1 : 1; }
        float tModa = hist.Count > 0 ? hist.OrderByDescending(kv => kv.Value).First().Key * 0.05f : 0f;   // face da parede mais comum deste lado
        var comp = new int[W, Hh]; int nc = 0, buracos = 0, ignorados = 0, fundos = 0, cortados = 0, fundosAceitos = 0;
        for (int sy = 0; sy < Hh; sy++) for (int sw = 0; sw < W; sw++) {
          if (!vao[sw, sy] || comp[sw, sy] != 0) continue;
          nc++; var cel = new List<(int w, int y)>(); var pilha = new Stack<(int, int)>(); pilha.Push((sw, sy)); comp[sw, sy] = nc; bool borda = false;
          while (pilha.Count > 0) {
            var (cw, cy) = pilha.Pop(); cel.Add((cw, cy)); if (cw == 0 || cy == 0 || cw == W - 1 || cy == Hh - 1) borda = true;
            foreach (var (dw, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) {
              int nw = cw + dw, ny = cy + dy; if (nw < 0 || ny < 0 || nw >= W || ny >= Hh || !vao[nw, ny] || comp[nw, ny] != 0) continue;
              comp[nw, ny] = nc; pilha.Push((nw, ny)); } }
          if (borda || cel.Count * PS * PS > 16f) { ignorados++; continue; }
          // anel (8-vizinhos fora do buraco, todos com parede de frente): a parede mais funda
          float tMax = 0, tMin = 1e9f; var em = new HashSet<(int, int)>(cel);
          foreach (var (cw, cy) in cel) for (int dw = -1; dw <= 1; dw++) for (int dy = -1; dy <= 1; dy++) {
            int nw = cw + dw, ny = cy + dy; if (em.Contains((nw, ny)) || vao[nw, ny]) continue; if (tt[nw, ny] > tMax) tMax = tt[nw, ny]; if (tt[nw, ny] < tMin) tMin = tt[nw, ny]; }   // v3: só parede de frente
          float tP = tMax + 0.15f;
          if (tP > tModa + 1.5f) {   // v4: vão recuado (água-furtada da mansarda) — aceita só com anel coerente e até 6 m da moda
            if (tMax - tMin > 1f || tP > tModa + 6f) { fundos++; continue; }
            fundosAceitos++; }
          buracos++;
          // retângulos: corridas por linha, juntadas na vertical quando iguais
          var corr = new Dictionary<int, List<(int a, int z)>>();
          foreach (var gr in cel.GroupBy(c => c.y)) {
            var xs = gr.Select(c => c.w).OrderBy(x => x).ToList(); var l = new List<(int a, int z)>(); int a0 = xs[0], pr = xs[0];
            foreach (var x in xs.Skip(1)) { if (x == pr + 1) { pr = x; continue; } l.Add((a0, pr)); a0 = pr = x; }
            l.Add((a0, pr)); corr[gr.Key] = l; }
          var usado = new HashSet<(int, int, int)>();
          foreach (var y in corr.Keys.OrderBy(y => y)) foreach (var (a, z) in corr[y]) {
            if (usado.Contains((y, a, z))) continue; int y2 = y;
            while (corr.TryGetValue(y2 + 1, out var nx) && nx.Contains((a, z))) { y2++; usado.Add((y2, a, z)); }
            float w0 = b.min[outro] + a * PS - 0.125f, w1 = b.min[outro] + (z + 1) * PS + 0.125f, yy0 = b.min.y + y * PS - 0.125f, yy1 = b.min.y + (y2 + 1) * PS + 0.125f, e = ini + sin * tP;
            Vector3 C(float w, float yv) { var v = Vector3.zero; v[outro] = w; v.y = yv; v[eixo] = e; return v; }
            // v3 conservador: amostra o retângulo a cada 6,25 cm; se em algum ponto a 1ª face antiga é parede de frente atrás da placa (até 1 m),
            // a placa apareceria na frente dela → este retângulo NÃO entra (fica o vão como estava)
            bool cobre = false;
            // grade de 6,25 cm alinhada com a caixa do prédio (contém os pontos das duas grades da conferência, de 0,125 m)
            float gy0 = b.min.y + Mathf.Ceil((yy0 - b.min.y) / 0.0625f) * 0.0625f, gw0 = b.min[outro] + Mathf.Ceil((w0 - b.min[outro]) / 0.0625f) * 0.0625f;
            for (float wy = gy0; wy <= yy1 && !cobre; wy += 0.0625f) for (float ww = gw0; ww <= w1 && !cobre; ww += 0.0625f) {
              var o2 = Vector3.zero; o2.y = wy; o2[outro] = ww; o2[eixo] = ini; float t1 = RaioK(G, o2, D, out int k1);
              if (t1 > tP + 0.01f && t1 < tP + 1f && Frente(G, k1, D)) cobre = true;
              if (t1 >= 0f && t1 < tP - 0.01f && !Frente(G, k1, D)) cobre = true; }   // avesso antes da placa: ela não taparia (ficaria 'aberta')
            if (cobre) { cortados++; continue; }
            for (int cy2 = y; cy2 <= y2; cy2++) for (int cw2 = a; cw2 <= z; cw2++) fechadas.Add((lado, cw2, cy2));
            var q = new[] { C(w0, yy0), C(w0, yy1), C(w1, yy1), C(w1, yy0) };
            if (Vector3.Dot(Vector3.Cross(q[1] - q[0], q[2] - q[0]), D) > 0) System.Array.Reverse(q);   // de frente para fora (contra o raio)
            placas.AddRange(new[] { q[0], q[1], q[2], q[0], q[2], q[3] }); nRet++; } }
        L($"  lado {lado} ({(lado < 2 ? "X" : "Z")}{(sin > 0 ? "−" : "+")}): grade {W}x{Hh}, parede mais comum a {tModa:F2} m, buracos fechados {buracos}, ignorados (contorno/telhado/grandes) {ignorados}, pulados por placa funda {fundos}, fundos aceitos (anel coerente, v4) {fundosAceitos}, retângulos cortados (placa sairia na frente) {cortados}"); }
      L($"  placas: {nRet} retângulos = {nRet * 2} triângulos");
      if (nRet == 0) { L("  nada a fechar — não apliquei"); continue; }
      // 2) conferência: grade normal e grade deslocada 0,125 m — "placa na frente de parede" e "vão/avesso visível"
      var V2 = new List<Vector3>(V); V2.AddRange(placas); bool ok = true;
      for (int lado = 0; lado < 4; lado++) {
        int eixo = lado < 2 ? 0 : 2, outro = lado < 2 ? 2 : 0; float sin = lado % 2 == 0 ? 1 : -1; var D = Vector3.zero; D[eixo] = sin;
        float ini = sin > 0 ? b.min[eixo] - 1 : b.max[eixo] + 1; var G1 = Montar(V, b, lado); var G2 = Montar(V2, b, lado);
        foreach (var des in new[] { 0f, 0.125f }) {
          int tot = 0, fora = 0, a1 = 0, a2 = 0, pv1 = 0, pv2 = 0, vf = 0, vfAberto = 0;
          for (float y = b.min.y + 0.125f + des; y < b.max.y; y += PS) for (float w = b.min[outro] + 0.125f + des; w < b.max[outro]; w += PS) {
            var o = Vector3.zero; o.y = y; o[outro] = w; o[eixo] = ini; tot++;
            float t1 = RaioK(G1, o, D, out int k1), t2 = RaioK(G2, o, D, out int k2, V.Count);
            bool f1 = t1 >= 0 && Frente(G1, k1, D); if (t1 < 0) a1++; if (t2 < 0) a2++;
            if (!f1) pv1++; if (t2 < 0 || !Frente(G2, k2, D)) pv2++;
            if (des == 0f && fechadas.Contains((lado, Mathf.FloorToInt((w - b.min[outro]) / PS), Mathf.FloorToInt((y - b.min.y) / PS)))) { vf++; if (t2 < 0 || !Frente(G2, k2, D)) vfAberto++; }
            // parede/requadro tapado pela placa: o 1º toque antigo era de frente e fica até 1 m atrás da placa (raio que antes atravessava o
            // prédio pelo vão e batia na parede do outro lado, ~20 m, é justamente o que a placa deve tapar)
            if (f1 && t2 >= 0 && t2 < t1 - 0.01f && t1 - t2 < 1f) fora++; }
          if (fora > 0) ok = false;
          L($"  conferência lado {lado} (grade +{des:F3} m): raios {tot}; atravessam {a1} → {a2}; vão/avesso visível {pv1} → {pv2} (o que sobra é contorno/telhado){(des == 0f ? $"; células de vão fechadas {vf}, ainda abertas {vfAberto} (tem que ser 0)" : "")}; placa na frente de parede: {fora} (tem que ser 0)"); if (des == 0f && vfAberto > 0) ok = false; } }
      if (!ok) { L("  RECUSADO: alguma placa apareceria na frente de parede — não apliquei"); continue; }
      L("  OK: 0 placas na frente de parede");
      if (ARG != "aplicar") continue;
      // 3) grava: malha + material + filho (estático como o pai)
      if (!AssetDatabase.IsValidFolder(PASTA)) AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario/ReeloCity/PrediosCentro", "Fundo");
      var matArq = PASTA + "/Fundo_janela_escuro.mat"; var mat = AssetDatabase.LoadAssetAtPath<Material>(matArq);
      if (!mat) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); mat.name = "Fundo_janela_escuro";
        mat.SetColor("_BaseColor", new Color(0.055f, 0.05f, 0.048f)); mat.SetFloat("_Smoothness", 0.05f); mat.SetFloat("_Metallic", 0f); mat.enableInstancing = true;
        AssetDatabase.CreateAsset(mat, matArq); }
      if (velho) { Object.DestroyImmediate(velho.gameObject); L($"  {FILHO} da v3 apagado (refeito abaixo)"); }
      var arqVelho = PASTA + "/Fundo_93_" + alvos.IndexOf(raiz) + ".asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(arqVelho)) AssetDatabase.DeleteAsset(arqVelho);
      var go = new GameObject(FILHO); go.transform.SetParent(raiz, false);   // transform local identidade; a malha é escrita no espaço local
      var W2L = go.transform.worldToLocalMatrix; var mesh = new Mesh { name = "Fundo_93_" + alvos.IndexOf(raiz) };
      var vs = new List<Vector3>(); var ts = new List<int>();
      for (int i = 0; i < placas.Count; i++) { vs.Add(W2L.MultiplyPoint3x4(placas[i])); ts.Add(i); }
      if (vs.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
      mesh.SetVertices(vs); mesh.SetTriangles(ts, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
      var arq = PASTA + "/Fundo_93_" + alvos.IndexOf(raiz) + ".asset"; AssetDatabase.CreateAsset(mesh, arq);
      go.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;
      mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
      GameObjectUtility.SetStaticEditorFlags(go, GameObjectUtility.GetStaticEditorFlags(raiz.gameObject)); go.layer = raiz.gameObject.layer;
      mudou = true; L($"  APLICADO: {FILHO} ({nRet * 2} triângulos) em {arq}, material {matArq}");
    }
    if (ARG == "desfazer") { AssetDatabase.DeleteAsset(PASTA); }
    if (mudou) { AssetDatabase.SaveAssets(); var c = alvos[0].gameObject.scene; EditorSceneManager.MarkSceneDirty(c); EditorSceneManager.SaveScene(c); L("cena salva"); }
    System.IO.File.WriteAllText(SAIDA + ARG + ".txt", log.ToString());
    return log.ToString();
  }
}
