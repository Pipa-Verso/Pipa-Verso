// T22 integração 22/10 (aprovado pelo Eduardo 08h no Blender: Barbearia_Interior_APROVAR_2026-10-21.blend, coleção T22_Novos).
// UMA chamada, termina com SaveScene:
//  1) PREFAB PF_Shop_BarbeariaDaQuebrada: SM_Interior_Detalhes (100% peças trocadas) é APAGADO; SM_Interior_Estrutura recebe a malha
//     recortada (só paredes/teto/piso/janela que continuam no blend) -> Shared/MalhasCortadas/SM_Interior_Estrutura_..._T22.asset.
//     LODGroup da loja limpo (sem renderer apagado). Cópia do prefab e do FBX originais em antes_integracao/.
//  2) CENA: Lojas_Reelo/Barbearia_Interior_T22 = os 3 .glb (LOD0/1/2) desempacotados, raiz girada 180° em Y (Blender X,Y,Z = Unity x,z,y);
//     cada malha ganha LODGroup (6/15/40 m, some depois); malha igual entre níveis não é duplicada.
//  3) Cadeira do corte (Interiores/Interior_barbearia/cadeira_barbeiro): renderers antigos APAGADOS (o MeshCollider antigo fica como
//     colisão, mesma forma), cadeira nova aprovada (T22_Cadeira_Modelo) entra no lugar dentro dela.
//  4) Colisores Interior_barbearia/colisao: bancadas, cadeira_0, cadeira_1, expositor, sofa, mesinha recalculados pelas peças novas; + planta (vaso).
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic; using System.IO; using System.Globalization; using System.Text;
public static class Script {
  const string T22 = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T22_barbearia_lowpoly/integracao/";
  const string PF = "Assets/PipaVerse/Environment/Shops/BarbeariaDaQuebrada/Prefabs/PF_Shop_BarbeariaDaQuebrada.prefab";
  const string GLB = "Assets/PipaVerse/Environment/Shops/BarbeariaDaQuebrada/Models/T22/T22_Barbearia_LOD";
  const string CORTE = "Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/";
  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO: play/compilando";
    var CI = CultureInfo.InvariantCulture; var s = new StringBuilder();
    var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
    if (GameObject.Find("/ReeloCityBairros/Bairro_Vila/Lojas_Reelo/Barbearia_Interior_T22")) return "ERRO: já aplicado";
    var shop = GameObject.Find("/ReeloCityBairros/Bairro_Vila/Lojas_Reelo/PF_Shop_BarbeariaDaQuebrada"); if (!shop) return "ERRO sem shop";
    var todos = Resources.FindObjectsOfTypeAll<Transform>().Where(t => t.gameObject.scene == cena).ToList();
    Transform Achar(string cam) => todos.FirstOrDefault(t => Cam(t) == cam);
    var sala = Achar("Interiores/Interior_barbearia"); var cadeira = Achar("Interiores/Interior_barbearia/cadeira_barbeiro"); var colisao = Achar("Interiores/Interior_barbearia/colisao");
    if (!sala || !cadeira || !colisao) return "ERRO: Interior_barbearia/cadeira/colisao não achados";
    var glbs = Enumerable.Range(0, 3).Select(n => AssetDatabase.LoadAssetAtPath<GameObject>(GLB + n + ".glb")).ToArray(); if (glbs.Any(g => !g)) return "ERRO glb";

    // ---------- 1) malha recortada (classificação no mundo, pela instância da cena) ----------
    var cx = new List<(string n, string[] mats, Vector3 a, Vector3 b)>();
    foreach (var l in File.ReadAllLines(T22 + "caixas_manter_unity.txt")) { var p = l.Split(';'); var f = p.Skip(2).Select(x => float.Parse(x, CI)).ToArray(); cx.Add((p[0], p[1].Split('|'), new Vector3(f[0], f[1], f[2]), new Vector3(f[3], f[4], f[5]))); }
    var estr = shop.GetComponentsInChildren<Transform>(true).First(t => t.name == "SM_Interior_Estrutura_BarbeariaDaQuebrada");
    var meE = estr.GetComponent<MeshFilter>().sharedMesh; var matsE = estr.GetComponent<MeshRenderer>().sharedMaterials; var v = meE.vertices; var vw = v.Select(x => estr.TransformPoint(x)).ToArray();
    const float TOL = 0.015f; var subs = new List<int[]>(); var matsNovos = new List<Material>(); var usados = new List<int>(); var mapa = new Dictionary<int, int>(); int triFica = 0, triSai = 0;
    for (int sm = 0; sm < meE.subMeshCount; sm++) {
      var tri = meE.GetTriangles(sm); var fica = new List<int>(); var mn = matsE[sm] ? matsE[sm].name : "?";
      for (int i = 0; i < tri.Length; i += 3) {
        var tb = new Bounds(vw[tri[i]], Vector3.zero); tb.Encapsulate(vw[tri[i + 1]]); tb.Encapsulate(vw[tri[i + 2]]);
        bool ok = cx.Any(c => c.mats.Any(m => mn.StartsWith(m)) && tb.min.x >= c.a.x - TOL && tb.min.y >= c.a.y - TOL && tb.min.z >= c.a.z - TOL && tb.max.x <= c.b.x + TOL && tb.max.y <= c.b.y + TOL && tb.max.z <= c.b.z + TOL);
        if (ok) { fica.AddRange(new[] { tri[i], tri[i + 1], tri[i + 2] }); triFica++; } else triSai++; }
      if (fica.Count == 0) continue;
      subs.Add(fica.Select(ix => { if (!mapa.TryGetValue(ix, out var j)) { j = usados.Count; mapa[ix] = j; usados.Add(ix); } return j; }).ToArray()); matsNovos.Add(matsE[sm]); }
    var nm = new Mesh { name = "SM_Interior_Estrutura_BarbeariaDaQuebrada_T22" };
    nm.SetVertices(usados.Select(i => v[i]).ToList());
    if (meE.normals.Length == v.Length) nm.SetNormals(usados.Select(i => meE.normals[i]).ToList());
    if (meE.tangents.Length == v.Length) nm.SetTangents(usados.Select(i => meE.tangents[i]).ToList());
    if (meE.colors.Length == v.Length) nm.SetColors(usados.Select(i => meE.colors[i]).ToList());
    for (int ch = 0; ch < 4; ch++) { var uv = new List<Vector2>(); meE.GetUVs(ch, uv); if (uv.Count == v.Length) nm.SetUVs(ch, usados.Select(i => uv[i]).ToList()); }
    nm.subMeshCount = subs.Count; for (int k = 0; k < subs.Count; k++) nm.SetTriangles(subs[k], k, false); nm.RecalculateBounds();
    var apM = CORTE + nm.name + ".asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(apM)) AssetDatabase.DeleteAsset(apM); AssetDatabase.CreateAsset(nm, apM);
    s.Append("Estrutura: fica " + triFica + " tris, sai " + triSai + " -> " + apM + "\n");

    // ---------- prefab ----------
    var conteudo = PrefabUtility.LoadPrefabContents(PF);
    try {
      var det = conteudo.GetComponentsInChildren<Transform>(true).First(t => t.name == "SM_Interior_Detalhes_BarbeariaDaQuebrada");
      var est = conteudo.GetComponentsInChildren<Transform>(true).First(t => t.name == "SM_Interior_Estrutura_BarbeariaDaQuebrada");
      var rDet = det.GetComponent<Renderer>();
      foreach (var lgp in conteudo.GetComponentsInChildren<LODGroup>(true)) {
        var lods = lgp.GetLODs(); for (int i = 0; i < lods.Length; i++) lods[i].renderers = lods[i].renderers.Where(r => r && r != rDet).ToArray(); lgp.SetLODs(lods); }
      var mcE = est.GetComponent<MeshCollider>(); if (mcE && mcE.sharedMesh == meE) mcE.sharedMesh = nm;
      est.GetComponent<MeshFilter>().sharedMesh = nm; est.GetComponent<MeshRenderer>().sharedMaterials = matsNovos.ToArray();
      Object.DestroyImmediate(det.gameObject);
      PrefabUtility.SaveAsPrefabAsset(conteudo, PF); s.Append("prefab salvo: Detalhes apagado, Estrutura recortada\n");
    } finally { PrefabUtility.UnloadPrefabContents(conteudo); }

    // ---------- 2) peças novas na cena ----------
    var lojas = shop.transform.parent;
    var raiz = new GameObject("Barbearia_Interior_T22"); raiz.transform.SetParent(lojas, false);
    raiz.transform.position = Vector3.zero; raiz.transform.rotation = Quaternion.Euler(0, 180, 0);
    s.Append("Lojas_Reelo escala=" + lojas.lossyScale.ToString("F3") + "\n");
    var inst = new GameObject[3];
    for (int n = 0; n < 3; n++) {
      inst[n] = (GameObject)PrefabUtility.InstantiatePrefab(glbs[n], cena); inst[n].transform.SetParent(raiz.transform, false);
      inst[n].transform.localPosition = Vector3.zero; inst[n].transform.localRotation = Quaternion.identity; inst[n].transform.localScale = Vector3.one;
      PrefabUtility.UnpackPrefabInstance(inst[n], PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); }
    inst[0].name = "T22_Novos";
    var d1 = inst[1].GetComponentsInChildren<MeshRenderer>(true).ToDictionary(r => Rel(r.transform, inst[1].transform), r => r);
    var d2 = inst[2].GetComponentsInChildren<MeshRenderer>(true).ToDictionary(r => Rel(r.transform, inst[2].transform), r => r);
    int grupos = 0, copias = 0; var dist = new[] { 6f, 15f, 40f };
    var renderers0 = inst[0].GetComponentsInChildren<MeshRenderer>(true).ToList();
    foreach (var r0 in renderers0) {
      var p = Rel(r0.transform, inst[0].transform); var niveis = new List<(Renderer r, float d)> { (r0, dist[0]) };
      int t0 = Tris(r0);
      foreach (var (dd, n) in new[] { (d1, 1), (d2, 2) }) {
        Renderer rn = r0;
        if (dd.TryGetValue(p, out var rx) && Tris(rx) != t0 && Tris(rx) > 0) {
          var g = new GameObject(r0.name + "_LOD" + n); g.transform.SetParent(r0.transform, false);
          g.transform.position = rx.transform.position; g.transform.rotation = rx.transform.rotation; g.transform.localScale = Vector3.one;
          var esc = rx.transform.lossyScale; var e0 = r0.transform.lossyScale; g.transform.localScale = new Vector3(esc.x / e0.x, esc.y / e0.y, esc.z / e0.z);
          g.AddComponent<MeshFilter>().sharedMesh = rx.GetComponent<MeshFilter>().sharedMesh; var rr = g.AddComponent<MeshRenderer>(); rr.sharedMaterials = rx.sharedMaterials;
          rr.shadowCastingMode = r0.shadowCastingMode; rn = rr; copias++; }
        if (niveis.Last().r == rn) niveis[niveis.Count - 1] = (rn, dist[n]); else niveis.Add((rn, dist[n])); }
      var lg = r0.gameObject.AddComponent<LODGroup>(); var lods = niveis.Select(x => new LOD(0.5f, new[] { x.r })).ToArray(); lg.SetLODs(lods); lg.RecalculateBounds();
      for (int i = 0; i < lods.Length; i++) lods[i].screenRelativeTransitionHeight = Mathf.Max(0.0002f, lg.size / (2f * niveis[i].d * Mathf.Tan(30f * Mathf.Deg2Rad))) * (1f - i * 0.0001f);
      lg.SetLODs(lods); lg.fadeMode = LODFadeMode.None; grupos++; }
    Object.DestroyImmediate(inst[1]); Object.DestroyImmediate(inst[2]);
    // flags: como a loja, sem lightmap (não está no bake) e sem static batching nas malhas pesadas
    foreach (var t in inst[0].GetComponentsInChildren<Transform>(true)) {
      var f = StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic; var mf = t.GetComponent<MeshFilter>();
      if (mf && mf.sharedMesh && mf.sharedMesh.vertexCount < 4000) f |= StaticEditorFlags.BatchingStatic;
      GameObjectUtility.SetStaticEditorFlags(t.gameObject, f); t.gameObject.layer = shop.layer; }
    GameObjectUtility.SetStaticEditorFlags(raiz, StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic); raiz.layer = shop.layer;
    s.Append("peças: " + renderers0.Count + " renderers, " + grupos + " LODGroups, " + copias + " malhas de LOD1/LOD2\n");

    // ---------- 3) cadeira do corte ----------
    var cadNova = inst[0].GetComponentsInChildren<Transform>(true).First(t => t.name == "T22_Cadeira_Modelo");
    var flagsCad = GameObjectUtility.GetStaticEditorFlags(cadeira.gameObject);
    if (PrefabUtility.IsPartOfPrefabInstance(cadeira)) {   // a cadeira é instância do cadeira_barbeiro.gltf (raiz = ela mesma): desempacota para poder apagar os renderers
      var rz = PrefabUtility.GetOutermostPrefabInstanceRoot(cadeira); if (rz != cadeira.gameObject) return "ERRO: raiz do prefab da cadeira inesperada: " + rz.name;
      PrefabUtility.UnpackPrefabInstance(cadeira.gameObject, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction); }
    cadNova.SetParent(cadeira, true);
    foreach (var t in cadNova.GetComponentsInChildren<Transform>(true)) { GameObjectUtility.SetStaticEditorFlags(t.gameObject, flagsCad & ~StaticEditorFlags.ContributeGI & ~StaticEditorFlags.BatchingStatic); t.gameObject.layer = cadeira.gameObject.layer; }
    int apagR = 0;
    foreach (var r in cadeira.GetComponentsInChildren<MeshRenderer>(true).Where(r => !r.transform.IsChildOf(cadNova)).ToList()) {
      var mf = r.GetComponent<MeshFilter>(); Object.DestroyImmediate(r, true); if (mf) Object.DestroyImmediate(mf, true); apagR++; }
    s.Append("cadeira do corte: " + apagR + " renderers antigos apagados (MeshCollider antigo mantido como colisão), nova em " + Cam(cadNova) + "\n");

    // ---------- 4) colisores ----------
    Bounds? B(string pre, Transform onde) { Bounds? b = null;
      foreach (var r in onde.GetComponentsInChildren<MeshRenderer>(true)) { if (r.name.Contains("_LOD1") || r.name.Contains("_LOD2")) continue;
        bool ok = false; for (var t = r.transform; t && t != onde; t = t.parent) if (t.name.StartsWith(pre)) { ok = true; break; }
        if (!ok) continue; if (b == null) b = r.bounds; else { var x = b.Value; x.Encapsulate(r.bounds); b = x; } } return b; }
    void Caixa(string nome, Bounds? b) { if (b == null) { s.Append("colisor " + nome + ": SEM PEÇA\n"); return; }
      var t = colisao.Find(nome); if (!t) { t = new GameObject(nome).transform; t.SetParent(colisao, false); t.gameObject.layer = colisao.Find("sofa") ? colisao.Find("sofa").gameObject.layer : colisao.gameObject.layer; t.gameObject.AddComponent<BoxCollider>(); }
      var bc = t.GetComponent<BoxCollider>(); var antes = bc.center.ToString("F2") + "/" + bc.size.ToString("F2");
      bc.center = t.InverseTransformPoint(b.Value.center); bc.size = b.Value.size; s.Append("colisor " + nome + ": " + antes + " -> " + bc.center.ToString("F2") + "/" + bc.size.ToString("F2") + "\n"); }
    Caixa("bancadas", B("T22_Bancada_", inst[0].transform)); Caixa("cadeira_0", B("T22_Cadeira_0", inst[0].transform)); Caixa("cadeira_1", B("T22_Cadeira_1", inst[0].transform));
    Caixa("expositor", B("T22_Expositor_", inst[0].transform)); Caixa("sofa", B("T22_Sofa", inst[0].transform)); Caixa("mesinha", B("T22_Mesinha_", inst[0].transform));
    // vaso da yucca: vértices abaixo de 0,5 m
    Bounds? vaso = null; var yuc = inst[0].GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "T22_Planta_Yucca");
    if (yuc) foreach (var mf in yuc.GetComponentsInChildren<MeshFilter>(true)) { if (mf.name.Contains("_LOD")) continue; foreach (var vv in mf.sharedMesh.vertices) { var w = mf.transform.TransformPoint(vv); if (w.y > 0.5f) continue; if (vaso == null) vaso = new Bounds(w, Vector3.zero); else { var x = vaso.Value; x.Encapsulate(w); vaso = x; } } }
    Caixa("planta", vaso);
    EditorSceneManager.MarkSceneDirty(cena); bool salvo = EditorSceneManager.SaveScene(cena); AssetDatabase.SaveAssets();
    s.Append("salvo=" + salvo);
    File.WriteAllText(T22 + "aplicar_resultado.txt", s.ToString());
    return s.ToString();
  }
  static int Tris(Renderer r) { var m = r.GetComponent<MeshFilter>()?.sharedMesh; if (!m) return 0; long t = 0; for (int i = 0; i < m.subMeshCount; i++) t += m.GetIndexCount(i); return (int)(t / 3); }
  static string Rel(Transform t, Transform raiz) { var l = new List<string>(); for (; t && t != raiz; t = t.parent) l.Insert(0, t.name + "#" + t.GetSiblingIndex()); return string.Join("/", l); }
  static string Cam(Transform t) { var l = new List<string>(); for (; t; t = t.parent) l.Insert(0, t.name); return string.Join("/", l); }
}
