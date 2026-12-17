// 23/11/2026 (P02, Eduardo: "o chão da pista de skate é de terra e tem que ser concreto"). FORA DO PLAY, com a trava do Unity.
// Causa (medida no Play 23/11 15:11, raios de cima, e no disco):
//  • o piso que se vê na pista inteira (1920,9 m²) é o Bairro_Praca/Praca_piso (y 0,10, material Piso_intertravado), porque o
//    Skate_deck (concreto, y 0,12) está SEM malha (MeshFilter/MeshCollider fileID 0) desde ≤13/10. O zfight_fix2 (07/10) tinha
//    trocado o deck por Recortes/Skate_deck_zf (tirou 844 m² do topo onde o Praca_piso ficava 2 cm abaixo); essa malha _zf não é
//    usada por nenhuma cena hoje (guid c3580ec3… em 0 cenas).
//  • o T10 de 12/11 (commit da O12, 18/11) passou o Piso_intertravado.mat para o shader ChaoNatural no modo TERRA (terra batida em
//    volta do campão) → a pista virou terra laranja. O mesmo material segue certo em volta do campão; não é mexido aqui.
//  • o terreno da cidade (Chao_grama_cidade, y −0,08, visual e colisor) passa por cima do bowl (tampa).
// Este script (sem duas superfícies no mesmo plano — o que piscava em 07/10):
//  1) religa a malha INTEIRA "Skate_deck" (Pista_skate.asset) no MeshFilter/MeshCollider do Skate_deck no setor Perto_13_1 e na fonte
//     (se a fonte estiver aberta; senão a fonte é acertada no texto da cena pelo p02_fonte.py com a trava) e cria Skate_deck_medio no Medio_6_0;
//  2) tira do Praca_piso (fonte Recortes/Bairro_Praca_Praca_piso.asset e os pedaços por célula 35e672ab*) os triângulos sob o deck
//     (contorno convexo do deck recuado 5 cm: o deck cobre a emenda com a lateral de 7 cm);
//  3) fura o terreno só embaixo do bowl (retângulo x 648,3..665,7 / z 99,5..112,5, todo dentro do deck), visual e colisão.
// Recorte = triângulo menos polígono convexo, por meios-planos, atributos interpolados. Log: tools/pedidos_2026-11-23/p02_pista_concreto/aplicar_log.txt.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
using System.Collections.Generic; using System.Linq;
public static class Script {
  const string LOG = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p02_pista_concreto/aplicar_log.txt";
  const string MALHAS = "Assets/PipaVerse/Cenario/ReeloCity/Malhas/Pista_skate.asset";
  const string FONTE = "Assets/PipaVerse/Cenas/ReeloCity.unity";
  const string PERTO = "Assets/PipaVerse/Gerado/Cidade/Setores/Perto_13_1.unity";
  const string MEDIO = "Assets/PipaVerse/Gerado/Cidade/Setores/Medio_6_0.unity";
  static readonly Vector2 DECK_POS = new Vector2(665.5f, 95f);     // Pista_skate (mundo)
  static readonly Vector2 PRACA_POS = new Vector2(771f, 40f);      // Bairro_Praca (pivô das malhas do Praca_piso)
  static readonly string[] CHAO = {
    "Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/Chao_grama_cidade_subestacao.asset",
    "Assets/PipaVerse/Gerado/PisosCelula/27e194455554c2040b939659f5f9de83_Chao_grama_cidade_subestacao_13_1_28.asset",
    "Assets/PipaVerse/Gerado/PisosCelula/27e194455554c2040b939659f5f9de83_Chao_grama_cidade_subestacao_13_2_28.asset",
    "Assets/PipaVerse/Gerado/PisosCelula/27e194455554c2040b939659f5f9de83_Chao_grama_cidade_subestacao_12_1_28.asset",
    "Assets/PipaVerse/Gerado/PisosCelula/27e194455554c2040b939659f5f9de83_Chao_grama_cidade_subestacao_12_2_28.asset",
    "Assets/PipaVerse/Otimizado/ColisaoO12A/4f331792061ffa040a624cd82244d489_5215323628744088916.asset",
    "Assets/PipaVerse/Gerado/ColisorSo/6ada081ee303ec34397618abf53deee4_4300000_col.asset" };
  static System.Text.StringBuilder log = new System.Text.StringBuilder();
  static void L(string s) { log.AppendLine(s); }

  // 24/11/2026 (P02, foto do P01 no bowl: dentes laranja de intertravado na borda): o Preenchimento_frestas (submalha 12 = Piso_intertravado,
  // y 0,05–0,10) tem triângulos sob o deck e no anel da borda do bowl (e ≈ 1,0–1,08), que aparecem por dentro da parede do bowl.
  // Tira do preenchimento os triângulos dentro do contorno do deck (mesmo recorte do Praca_piso, recuado 5 cm), na fonte, nos pedaços
  // por célula e nos 2 colisores. Fora do Play, com a trava. Log: tools/pedidos_2026-11-23/p02_pista_concreto/frestas_log.txt
  public static string Run() {
    if (EditorApplication.isPlayingOrWillChangePlaymode) return "ERRO: em Play";
    log.Clear(); L("P02 frestas " + System.DateTime.Now);
    var deck = AssetDatabase.LoadAllAssetsAtPath(MALHAS).OfType<Mesh>().FirstOrDefault(m => m.name == "Skate_deck");
    var cont = Recuar(Casco(deck.vertices.Select(v => new Vector2(v.x + DECK_POS.x, v.z + DECK_POS.y)).ToList()), 0.05f);
    var lista = new List<string> { "Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/Preenchimento_frestas_t18.asset",
      AssetDatabase.GUIDToAssetPath("afa7614b0f8153746be30a22b90080fb"), AssetDatabase.GUIDToAssetPath("fdd6370028cdf6d4a91ad67d5a6ca599") };
    lista.AddRange(System.IO.Directory.GetFiles("Assets/PipaVerse/Gerado/PisosCelula", "5d6ff9339af4b7c42a7567a5c0678aba_*.asset").Select(p => p.Replace(System.IO.Path.DirectorySeparatorChar, '/')));
    int n = 0; foreach (var p in lista) { if (string.IsNullOrEmpty(p)) continue; var r = Furar(p, cont); if (!r.Contains("nada dentro")) { L(r); n++; } }
    L($"frestas: {lista.Count} malhas olhadas, {n} recortadas");
    AssetDatabase.SaveAssets(); System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p02_pista_concreto/frestas_log.txt", log.ToString());
    return log.ToString().Replace((char)10, ' ');
  }

  // ---------- cenas
  static Scene Abrir(string path, out bool abriu) {
    abriu = false;
    for (int i = 0; i < SceneManager.sceneCount; i++) { var s = SceneManager.GetSceneAt(i); if (s.path == path) return s; }
    abriu = true; return EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
  }
  static void Fechar(Scene s, bool abriu) { if (abriu) EditorSceneManager.CloseScene(s, true); }
  static IEnumerable<Transform> Todos(Scene s) { foreach (var r in s.GetRootGameObjects()) foreach (var t in r.GetComponentsInChildren<Transform>(true)) yield return t; }

  static string Religar(string path, bool fonte, Mesh deck) {
    if (fonte) {
      bool aberta = false; for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).path == path) aberta = true;
      if (!aberta) return "FONTE fechada no editor: acertada pelo texto (p02_fonte.py), não abro 150 MB aqui";
    }
    var s = Abrir(path, out bool abriu);
    if (fonte && s.isDirty) return "FONTE aberta com mudança não salva de outro — NADA feito";
    var t = Todos(s).FirstOrDefault(x => x.name == "Skate_deck" && x.parent != null && x.parent.name == "Pista_skate");
    if (t == null) { Fechar(s, abriu); return path + ": Skate_deck não achado"; }
    var mf = t.GetComponent<MeshFilter>(); var mc = t.GetComponent<MeshCollider>();
    string antes = $"mf={(mf && mf.sharedMesh ? mf.sharedMesh.name : "null")} mc={(mc && mc.sharedMesh ? mc.sharedMesh.name : "null")}";
    if (mf) mf.sharedMesh = deck; if (mc) { mc.sharedMesh = null; mc.sharedMesh = deck; }
    var lod = t.GetComponent<LODGroup>(); if (lod) lod.RecalculateBounds();
    EditorSceneManager.MarkSceneDirty(s); bool ok = EditorSceneManager.SaveScene(s);
    var r = t.GetComponent<Renderer>();
    string res = $"{path}: Skate_deck {antes} -> mf={mf?.sharedMesh?.name} mc={mc?.sharedMesh?.name} mat={r?.sharedMaterial?.name} bounds {r?.bounds} salvo={ok}";
    Fechar(s, abriu); return res;
  }

  static string Medio(Mesh deck) {
    var s = Abrir(MEDIO, out bool abriu);
    Transform bowl = null, ja = null;
    foreach (var t in Todos(s)) { if (t.name == "Skate_bowl_medio") bowl = t; if (t.name == "Skate_deck_medio") ja = t; }
    if (bowl == null) { Fechar(s, abriu); return "Medio_6_0: Skate_bowl_medio não achado"; }
    Transform d = ja;
    if (d == null) { var go = Object.Instantiate(bowl.gameObject, bowl.parent); go.name = "Skate_deck_medio"; d = go.transform; }
    d.position = new Vector3(665.5f, 0.1f, 95f); d.rotation = Quaternion.identity; d.localScale = Vector3.one;
    d.GetComponent<MeshFilter>().sharedMesh = deck;
    var mr = d.GetComponent<MeshRenderer>(); mr.sharedMaterials = new[] { bowl.GetComponent<MeshRenderer>().sharedMaterials[0] };
    var lod = d.GetComponent<LODGroup>(); if (lod) { var ls = lod.GetLODs(); if (ls.Length > 0) { ls[0].renderers = new Renderer[] { mr }; lod.SetLODs(ls); } lod.RecalculateBounds(); }
    EditorSceneManager.MarkSceneDirty(s); bool ok = EditorSceneManager.SaveScene(s);
    string res = $"Medio_6_0: Skate_deck_medio {(ja ? "já existia, acertado" : "criado")} em {d.position} mat={mr.sharedMaterial.name} bounds {mr.bounds} salvo={ok}";
    Fechar(s, abriu); return res;
  }

  // ---------- polígono convexo
  static List<Vector2> Casco(List<Vector2> p) {   // Andrew, anti-horário
    p = p.Distinct().OrderBy(a => a.x).ThenBy(a => a.y).ToList(); if (p.Count < 3) return p;
    var h = new List<Vector2>();
    for (int pass = 0; pass < 2; pass++) {
      int ini = h.Count;
      foreach (var q in (pass == 0 ? p : Enumerable.Reverse(p))) {
        while (h.Count >= ini + 2 && Cruz(h[h.Count - 2], h[h.Count - 1], q) <= 1e-7f) h.RemoveAt(h.Count - 1);
        h.Add(q);
      }
      h.RemoveAt(h.Count - 1);
    }
    return h;
  }
  static float Cruz(Vector2 o, Vector2 a, Vector2 b) => (a.x - o.x) * (b.y - o.y) - (a.y - o.y) * (b.x - o.x);
  static float Area(List<Vector2> p) { float s = 0; for (int i = 0; i < p.Count; i++) { var a = p[i]; var b = p[(i + 1) % p.Count]; s += a.x * b.y - b.x * a.y; } return s * 0.5f; }
  static List<Vector2> Recuar(List<Vector2> p, float d) {   // desloca cada aresta para dentro e intersecta as vizinhas
    int n = p.Count; var o = new List<Vector2>();
    for (int i = 0; i < n; i++) {
      Vector2 a0 = p[(i - 1 + n) % n], a1 = p[i], b1 = p[(i + 1) % n];
      Vector2 na = Normal(a0, a1) * d, nb = Normal(a1, b1) * d;
      Vector2 P = a0 + na, r = a1 - a0, Q = a1 + nb, s = b1 - a1;
      float den = r.x * s.y - r.y * s.x;
      if (Mathf.Abs(den) < 1e-9f) { o.Add(a1 + na); continue; }
      float t = ((Q.x - P.x) * s.y - (Q.y - P.y) * s.x) / den; o.Add(P + r * t);
    }
    return o;
  }
  static Vector2 Normal(Vector2 a, Vector2 b) { var e = (b - a).normalized; return new Vector2(-e.y, e.x); }   // para dentro (anti-horário)

  // ---------- recorte: triângulo menos polígono convexo (pedaços = dentro das arestas 0..i-1 e fora da aresta i)
  static Vector3 p0, p1, p2;
  static Vector2 XZ(Vector3 bar) { var p = p0 * bar.x + p1 * bar.y + p2 * bar.z; return new Vector2(p.x, p.z); }
  static List<Vector3> Clip(List<Vector3> poly, Vector2 a, Vector2 nrm, bool manterDentro) {
    var o = new List<Vector3>(); int n = poly.Count; if (n == 0) return o;
    for (int i = 0; i < n; i++) {
      var A = poly[i]; var B = poly[(i + 1) % n];
      float da = -Vector2.Dot(XZ(A) - a, nrm), db = -Vector2.Dot(XZ(B) - a, nrm);   // <= 0: dentro
      if (!manterDentro) { da = -da; db = -db; }
      bool ina = da <= 0, inb = db <= 0;
      if (ina) o.Add(A);
      if (ina != inb) { float t = da / (da - db); o.Add(Vector3.Lerp(A, B, t)); }
    }
    return o;
  }
  static bool Dentro(Vector2 q, List<Vector2> pol) { for (int i = 0; i < pol.Count; i++) if (Cruz(pol[i], pol[(i + 1) % pol.Count], q) < 0) return false; return true; }

  static string Furar(string path, List<Vector2> pol) {
    var m = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (m == null) return path + ": NÃO ACHADO";
    float minx = pol.Min(p => p.x), maxx = pol.Max(p => p.x), minz = pol.Min(p => p.y), maxz = pol.Max(p => p.y);
    var b = m.bounds; if (b.max.x <= minx || b.min.x >= maxx || b.max.z <= minz || b.min.z >= maxz) return path + ": nada dentro (fora da caixa)";
    bool eraLegivel = m.isReadable;
    if (!eraLegivel) { var so = new SerializedObject(m); so.FindProperty("m_IsReadable").boolValue = true; so.ApplyModifiedPropertiesWithoutUndo(); }
    if (!m.isReadable) return path + ": malha não legível (m_IsReadable não mudou)";
    var V = m.vertices; var N = m.normals; var T = m.tangents; var C = m.colors;
    var uvs = new List<List<Vector2>>(); for (int k = 0; k < 4; k++) { var l = new List<Vector2>(); m.GetUVs(k, l); uvs.Add(l.Count == V.Length ? l : null); }
    var nv = new List<Vector3>(V); var nn = N.Length == V.Length ? new List<Vector3>(N) : null; var nt = T.Length == V.Length ? new List<Vector4>(T) : null;
    var nc = C.Length == V.Length ? new List<Color>(C) : null; var nuv = uvs.Select(l => l == null ? null : new List<Vector2>(l)).ToList();
    int sub = m.subMeshCount; var novasSub = new List<int[]>(); int cortados = 0, removidos = 0, criados = 0; float areaAntes = 0, areaDepois = 0;
    var nrms = new List<Vector2>(); for (int e = 0; e < pol.Count; e++) nrms.Add(Normal(pol[e], pol[(e + 1) % pol.Count]));
    for (int s = 0; s < sub; s++) {
      var tri = m.GetTriangles(s); var o = new List<int>(tri.Length);
      for (int i = 0; i < tri.Length; i += 3) {
        int a = tri[i], bb = tri[i + 1], c = tri[i + 2]; p0 = V[a]; p1 = V[bb]; p2 = V[c];
        float mnx = Mathf.Min(p0.x, Mathf.Min(p1.x, p2.x)), mxx = Mathf.Max(p0.x, Mathf.Max(p1.x, p2.x));
        float mnz = Mathf.Min(p0.z, Mathf.Min(p1.z, p2.z)), mxz = Mathf.Max(p0.z, Mathf.Max(p1.z, p2.z));
        if (mxx <= minx || mnx >= maxx || mxz <= minz || mnz >= maxz) { o.Add(a); o.Add(bb); o.Add(c); continue; }
        // fora do polígono de vez (uma aresta separa)? fica
        bool separa = false;
        for (int e = 0; e < pol.Count && !separa; e++) {
          float d0 = Vector2.Dot(new Vector2(p0.x, p0.z) - pol[e], nrms[e]), d1 = Vector2.Dot(new Vector2(p1.x, p1.z) - pol[e], nrms[e]), d2 = Vector2.Dot(new Vector2(p2.x, p2.z) - pol[e], nrms[e]);
          if (d0 <= 0 && d1 <= 0 && d2 <= 0) separa = true; }
        if (separa) { o.Add(a); o.Add(bb); o.Add(c); continue; }
        areaAntes += AreaXZ(p0, p1, p2);
        bool todoDentro = Dentro(new Vector2(p0.x, p0.z), pol) && Dentro(new Vector2(p1.x, p1.z), pol) && Dentro(new Vector2(p2.x, p2.z), pol);
        if (todoDentro) { removidos++; continue; }
        cortados++;
        var resto = new List<Vector3> { new Vector3(1, 0, 0), new Vector3(0, 1, 0), new Vector3(0, 0, 1) };
        for (int e = 0; e < pol.Count && resto.Count >= 3; e++) {
          var fora = Clip(resto, pol[e], nrms[e], false);
          if (fora.Count >= 3) {
            var idx = new List<int>();
            foreach (var w in fora) {
              int k = nv.Count; nv.Add(V[a] * w.x + V[bb] * w.y + V[c] * w.z);
              if (nn != null) nn.Add((N[a] * w.x + N[bb] * w.y + N[c] * w.z).normalized);
              if (nt != null) { var tt = T[a] * w.x + T[bb] * w.y + T[c] * w.z; var t3 = new Vector3(tt.x, tt.y, tt.z).normalized; nt.Add(new Vector4(t3.x, t3.y, t3.z, T[a].w)); }
              if (nc != null) nc.Add(C[a] * w.x + C[bb] * w.y + C[c] * w.z);
              for (int u = 0; u < 4; u++) if (nuv[u] != null) nuv[u].Add(uvs[u][a] * w.x + uvs[u][bb] * w.y + uvs[u][c] * w.z);
              idx.Add(k); criados++;
            }
            for (int f = 1; f + 1 < idx.Count; f++) {
              float ar = AreaXZ(nv[idx[0]], nv[idx[f]], nv[idx[f + 1]]); if (ar < 1e-6f) continue;
              areaDepois += ar; o.Add(idx[0]); o.Add(idx[f]); o.Add(idx[f + 1]);
            }
          }
          resto = Clip(resto, pol[e], nrms[e], true);
        }
      }
      novasSub.Add(o.ToArray());
    }
    if (cortados + removidos == 0) { if (!eraLegivel) { var so0 = new SerializedObject(m); so0.FindProperty("m_IsReadable").boolValue = false; so0.ApplyModifiedPropertiesWithoutUndo(); } return path + ": nada dentro do furo"; }
    if (nv.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
    m.SetVertices(nv); if (nn != null) m.SetNormals(nn); if (nt != null) m.SetTangents(nt); if (nc != null) m.SetColors(nc);
    for (int u = 0; u < 4; u++) if (nuv[u] != null) m.SetUVs(u, nuv[u]);
    m.subMeshCount = sub; for (int s = 0; s < sub; s++) m.SetTriangles(novasSub[s], s, false);
    m.RecalculateBounds(); EditorUtility.SetDirty(m);
    int dentro = 0; var vv = m.vertices;
    var enc = Recuar(pol, 0.02f);
    for (int s = 0; s < sub; s++) { var tr = m.GetTriangles(s); for (int i = 0; i < tr.Length; i += 3) { var ce = (vv[tr[i]] + vv[tr[i + 1]] + vv[tr[i + 2]]) / 3f; if (Dentro(new Vector2(ce.x, ce.z), enc)) dentro++; } }
    // fica legível (m_IsReadable 1): voltar a 0 aqui poderia descartar a cópia em CPU antes do SaveAssets
    return $"{System.IO.Path.GetFileName(path)}: legível antes={eraLegivel}; {removidos} triângulos removidos, {cortados} recortados ({criados} vért novos); área tirada {areaAntes - areaDepois:F2} m² (polígono = {Mathf.Abs(Area(pol)):F2} m²); triângulos que sobraram dentro: {dentro}";
  }
  static float AreaXZ(Vector3 a, Vector3 b, Vector3 c) => Mathf.Abs((b.x - a.x) * (c.z - a.z) - (c.x - a.x) * (b.z - a.z)) * 0.5f;
}
