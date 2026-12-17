// T16 (19/11/2026) — LOD médio das árvores da FlorestaReelo (55–160 m), refeito a partir da árvore CHEIA aprovada.
// Causa do defeito: os *_longe.asset (07/10, floresta_tropical.cs) foram feitos por "agrupamento de vértices" numa grade de ~1 m:
// os cartões de folha viraram triângulos grandes soltos, com a UV média (miolo bege da textura) → "folhas de papel" bege/marrom.
// Até 12/11 nunca apareciam (DistanciaPerto = DistanciaImpostor = 160); o o12h (DistanciaCheia = 55 m) passou a mostrá-los.
// Novo LOD médio: os MESMOS cartões de folha da árvore cheia (mesma UV, mesma textura, mesmas normais), só que uma fração deles,
// cada cartão mantido um pouco maior (no próprio plano, em volta do centro) para a copa continuar cheia; tronco/galhos: os
// pedaços maiores da casca original (galhos finos saem). Grava NO MESMO asset *_longe (mesmo GUID): cena e setores não mudam.
// ARG: "fracao <0..1> fator <f> casca <tri> modo <foto|aplicar>" — foto = só fotos (cheia × antiga × nova), aplicar = grava.
// Só fora do Play. Câmera/luz temporárias HideAndDontSave, apagadas no fim.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.Rendering.Universal;
using System.Linq; using System.Collections.Generic;
public static class Script {
  const string ARG = "fracao 0.5 fator 1.4 casca 350 modo aplicar";
  const string EVID = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-19/t16_arvores/";
  static bool EhFolha(Material m) => m != null && ((m.HasProperty("_AlphaClip") && m.GetFloat("_AlphaClip") > 0.5f) || m.IsKeywordEnabled("_ALPHATEST_ON") || m.name.ToLower().Contains("folha") || m.name.ToLower().Contains("leaf"));

  // componentes conexos (por índice de vértice) de uma lista de triângulos
  static List<List<int>> Componentes(int[] t) {
    var pai = new Dictionary<int, int>();
    int F(int a) { if (!pai.TryGetValue(a, out var p)) { pai[a] = a; return a; } while (p != a) { var pp = pai[p]; pai[a] = pp; a = p; p = pp; } return a; }
    for (int j = 0; j < t.Length; j += 3) { int a = F(t[j]), b = F(t[j + 1]), c = F(t[j + 2]); if (b != a) pai[b] = a; c = F(c); if (c != a) pai[c] = a; }
    var grupos = new Dictionary<int, List<int>>();
    for (int j = 0; j < t.Length; j += 3) { int r = F(t[j]); if (!grupos.TryGetValue(r, out var l)) grupos[r] = l = new List<int>(); l.Add(j); }
    return grupos.Values.ToList();
  }
  static float Hash(int i) { uint x = (uint)i * 2654435761u; x ^= x >> 13; x *= 0x5bd1e995; x ^= x >> 15; return (x & 0xFFFFFF) / (float)0x1000000; }

  public static Mesh Medio(Mesh src, Material[] mats, float fracao, float fator, int cascaMax, out string log) {
    var v = src.vertices; var n = src.normals; var uv = src.uv; var tg = src.tangents; var col = src.colors;
    var nv = new List<Vector3>(); var nn = new List<Vector3>(); var nuv = new List<Vector2>(); var ntg = new List<Vector4>(); var ncol = new List<Color>();
    var subs = new List<List<int>>(); log = src.name + ":";
    for (int s = 0; s < src.subMeshCount; s++) {
      var t = src.GetTriangles(s); var comps = Componentes(t); var saida = new List<int>(); subs.Add(saida);
      bool folha = s < mats.Length && EhFolha(mats[s]);
      List<List<int>> manter; float esc = 1f;
      if (folha) {
        // cartões: fração deles, espalhados por sorteio fixo, um pouco maiores no próprio plano
        manter = new List<List<int>>();
        for (int c = 0; c < comps.Count; c++) if (Hash(c * 7 + s) < fracao) manter.Add(comps[c]);
        if (manter.Count == 0 && comps.Count > 0) manter.Add(comps[0]);
        esc = fator;
      } else {
        // casca, triângulo a triângulo: todo o tronco abaixo da copa + os triângulos de maior área acima (tronco e galhos grossos
        // dentro da copa); os galhos finos (triângulos pequenos) saem. Por pedaço não dava: a casca vem partida nas costuras da UV.
        manter = new List<List<int>>();
        float baseCopa = float.MaxValue;
        for (int s2 = 0; s2 < src.subMeshCount; s2++) if (s2 < mats.Length && EhFolha(mats[s2])) { var tf = src.GetTriangles(s2); foreach (var ix in tf) baseCopa = Mathf.Min(baseCopa, v[ix].y); }
        var ordem = new List<(int j, float a, bool tronco)>();
        for (int j = 0; j < t.Length; j += 3) { var A = v[t[j]]; var B = v[t[j + 1]]; var C = v[t[j + 2]];
          ordem.Add((j, Vector3.Cross(B - A, C - A).magnitude * 0.5f, Mathf.Max(A.y, Mathf.Max(B.y, C.y)) < baseCopa + 0.3f)); }
        int tot = 0;
        foreach (var ot in ordem.OrderByDescending(x => (x.tronco ? 1e6f : 0f) + x.a)) { if (!ot.tronco && tot >= cascaMax) break; manter.Add(new List<int> { ot.j }); tot++; }
      }
      int triAntes = t.Length / 3, triDepois = 0;
      foreach (var c in manter) {
        var mapa = new Dictionary<int, int>(); var centro = Vector3.zero; int k = 0;
        foreach (var j in c) for (int q = 0; q < 3; q++) if (!mapa.ContainsKey(t[j + q])) { mapa[t[j + q]] = -1; centro += v[t[j + q]]; k++; }
        centro /= Mathf.Max(1, k);
        foreach (var vi in mapa.Keys.ToList()) {
          mapa[vi] = nv.Count; nv.Add(centro + (v[vi] - centro) * esc);
          if (n.Length > 0) nn.Add(n[vi]); if (uv.Length > 0) nuv.Add(uv[vi]); if (tg.Length > 0) ntg.Add(tg[vi]); if (col.Length > 0) ncol.Add(col[vi]); }
        foreach (var j in c) { saida.Add(mapa[t[j]]); saida.Add(mapa[t[j + 1]]); saida.Add(mapa[t[j + 2]]); triDepois++; }
      }
      log += " s" + s + (folha ? "(folha " : "(casca ") + comps.Count + " pedaços) " + triAntes + "→" + triDepois;
    }
    var o = new Mesh(); o.indexFormat = nv.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
    o.SetVertices(nv); if (nn.Count == nv.Count) o.SetNormals(nn); if (nuv.Count == nv.Count) o.SetUVs(0, nuv); if (ntg.Count == nv.Count) o.SetTangents(ntg); if (ncol.Count == nv.Count) o.SetColors(ncol);
    o.subMeshCount = subs.Count; for (int s = 0; s < subs.Count; s++) o.SetTriangles(subs[s], s, false);
    o.bounds = src.bounds;   // mesma caixa da cheia (culling e células iguais)
    return o;
  }

  public static string Run() {
    var a = ARG.Split(' '); float fracao = 0.3f, fator = 1.5f; int casca = 400; string modo = "foto";
    for (int i = 0; i + 1 < a.Length; i += 2) { var ci = System.Globalization.CultureInfo.InvariantCulture;
      if (a[i] == "fracao") fracao = float.Parse(a[i + 1], ci); if (a[i] == "fator") fator = float.Parse(a[i + 1], ci); if (a[i] == "casca") casca = int.Parse(a[i + 1]); if (a[i] == "modo") modo = a[i + 1]; }
    bool play = EditorApplication.isPlaying; if (play) return "ERRO: em Play (aplicar só fora do Play)";
    var comp = Object.FindObjectsByType<PipaVerse.FlorestaReelo>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
    UnityEngine.SceneManagement.Scene aberta = default;
    if (comp == null && !play) { aberta = EditorSceneManager.OpenScene("Assets/PipaVerse/Gerado/Cidade/ReeloCity.unity", OpenSceneMode.Additive);
      comp = Object.FindObjectsByType<PipaVerse.FlorestaReelo>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(); }
    var log = new System.Text.StringBuilder(); System.IO.Directory.CreateDirectory(EVID);
    // luz e câmera temporárias, só na camada 31
    const int CAM = 31; Camera cam = null; GameObject camGo = null, luzGo = null; RenderTexture rt = null; const int W = 1600, H = 900;
    if (!play) {
    camGo = new GameObject("_t16_cam") { hideFlags = HideFlags.HideAndDontSave }; cam = camGo.AddComponent<Camera>(); cam.cullingMask = 1 << CAM;
    cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.55f, 0.72f, 0.92f); cam.fieldOfView = 50f; cam.nearClipPlane = 0.5f; cam.farClipPlane = 600f;
    var ucd = camGo.AddComponent<UniversalAdditionalCameraData>(); ucd.renderPostProcessing = false; ucd.renderShadows = false;
    luzGo = new GameObject("_t16_luz") { hideFlags = HideFlags.HideAndDontSave }; var luz = luzGo.AddComponent<Light>(); luz.type = LightType.Directional; luz.intensity = 1.3f; luz.cullingMask = 1 << CAM;
    luzGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
    rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 }; cam.targetTexture = rt;
    }
    var feitos = new HashSet<Mesh>(); var objs = new List<GameObject>();
    try {
      for (int i = 0; i < comp.Modelos.Length; i++) {
        var md = comp.Modelos[i]; if (md.SoPerto || md.Longe == null || md.Perto == null || feitos.Contains(md.Longe)) continue; feitos.Add(md.Longe);
        var novo = Medio(md.Perto, md.Materiais, fracao, fator, casca, out var lg);
        long tc = 0, tl = 0, tn = 0; for (int s = 0; s < md.Perto.subMeshCount; s++) tc += md.Perto.GetIndexCount(s) / 3;
        for (int s = 0; s < md.Longe.subMeshCount; s++) tl += md.Longe.GetIndexCount(s) / 3; for (int s = 0; s < novo.subMeshCount; s++) tn += novo.GetIndexCount(s) / 3;
        log.AppendLine($"m{i} {md.Longe.name}: cheia {tc} tri | antiga (agrupada) {tl} | NOVA {tn} | {lg}");
        // fotos: fileira de 3 árvores iguais (cheia | antiga | nova) a 30, 80 e 150 m, recorte em pixels nativos de 1600x900
        var b = md.Perto.bounds; float larg = Mathf.Max(b.size.x, b.size.z) * 1.15f;
        Mesh[] malhas = { md.Perto, md.Longe, novo };
        foreach (var go in objs) Object.DestroyImmediate(go); objs.Clear();
        if (!play) for (int k = 0; k < 3; k++) { var go = new GameObject("_t16_arv") { hideFlags = HideFlags.HideAndDontSave, layer = CAM };
          go.AddComponent<MeshFilter>().sharedMesh = malhas[k]; go.AddComponent<MeshRenderer>().sharedMaterials = md.Materiais;
          go.transform.position = new Vector3((k - 1) * larg, -3000f, 0f); go.transform.localScale = Vector3.one * 1.6f; objs.Add(go); }
        if (!play) foreach (var d in new[] { 30f, 80f, 150f }) {
          camGo.transform.position = new Vector3(0, -3000f + b.center.y * 1.6f, -d); camGo.transform.rotation = Quaternion.identity;
          // a 30 m as 3 não cabem na tela: foto de cada uma centrada
          var partes = new List<Texture2D>();
          for (int k = 0; k < 3; k++) {
            camGo.transform.position = new Vector3((k - 1) * larg, -3000f + b.center.y * 1.6f, -d);
            foreach (var go in objs) go.SetActive(go == objs[k]);
            cam.Render(); var ant = RenderTexture.active; RenderTexture.active = rt;
            int cw = Mathf.Clamp(Mathf.RoundToInt(H * (b.size.y * 1.6f * 1.3f) / (2f * d * Mathf.Tan(25f * Mathf.Deg2Rad))), 24, H);
            var tx = new Texture2D(cw, cw, TextureFormat.RGB24, false); tx.ReadPixels(new Rect((W - cw) / 2, (H - cw) / 2, cw, cw), 0, 0); tx.Apply(); RenderTexture.active = ant; partes.Add(tx);
          }
          foreach (var go in objs) go.SetActive(true);
          // amplia cada recorte para 360 px (vizinho mais próximo: mostra os pixels como o jogador vê)
          const int S = 360; var folha = new Texture2D(S * 3 + 8, S, TextureFormat.RGB24, false); var px = new Color[folha.width * S]; for (int p = 0; p < px.Length; p++) px[p] = Color.white;
          for (int k = 0; k < 3; k++) { var tx = partes[k]; for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) px[y * folha.width + k * (S + 4) + x] = tx.GetPixel(x * tx.width / S, y * tx.height / S); Object.DestroyImmediate(tx); }
          folha.SetPixels(px); folha.Apply();
          System.IO.File.WriteAllBytes(EVID + $"m{i}_{md.Longe.name}_{d:F0}m_cheia_antiga_nova.png", folha.EncodeToPNG()); Object.DestroyImmediate(folha);
        }
        if (modo == "aplicar") {
          var alvo = md.Longe; alvo.Clear(); alvo.indexFormat = novo.indexFormat; alvo.SetVertices(novo.vertices);
          if (novo.normals.Length > 0) alvo.SetNormals(novo.normals); if (novo.uv.Length > 0) alvo.SetUVs(0, novo.uv); if (novo.tangents.Length > 0) alvo.SetTangents(novo.tangents); if (novo.colors.Length > 0) alvo.SetColors(novo.colors);
          alvo.subMeshCount = novo.subMeshCount; for (int s = 0; s < novo.subMeshCount; s++) alvo.SetTriangles(novo.GetTriangles(s), s, false);
          alvo.bounds = novo.bounds; EditorUtility.SetDirty(alvo); log.AppendLine("   gravado em " + AssetDatabase.GetAssetPath(alvo));
        }
        Object.DestroyImmediate(novo);
      }
      if (modo == "aplicar") AssetDatabase.SaveAssets();
    } finally {
      foreach (var go in objs) Object.DestroyImmediate(go);
      if (cam) { cam.targetTexture = null; rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(camGo); Object.DestroyImmediate(luzGo); }
      if (aberta.IsValid()) EditorSceneManager.CloseScene(aberta, true);
    }
    System.IO.File.AppendAllText(EVID + "lod_medio_log.txt", System.DateTime.Now + " " + ARG + "\n" + log + "\n");
    return log.ToString();
  }
}
