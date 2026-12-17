// 20/10/2026 (Eduardo: "o LOD dos prédios imediatamente"): LOD nos prédios do Centro (instâncias de .glb de PrediosCentro).
// Cada prédio ganha um LODGroup na raiz: LOD0 = o modelo ORIGINAL intacto (de perto, como foi aprovado); LOD1 = filho "LOD1" com cópias
// dos renderers GRANDES (≥ 1,5 m: paredes, laje, telhado; janelas/batentes/detalhes só de perto, onde se veem) com a malha
// simplificada (UnityMeshSimplifier, MIT), mesmos materiais e posição; abaixo de 0,6% da tela o
// prédio some (o mesmo corte que o CortePorTamanho já fazia). Malha simplificada uma vez por malha de origem, gravada em
// PrediosCentro/LOD/<glb>_LOD1.asset. desfazer = apagar o filho LOD1 e o LODGroup. ARG = quantos prédios (sem LOD) fazer agora; "desfazer" = tira de todos.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using UnityMeshSimplifier;
public static class Script {
  const string ARG = "@ARG@";
  static string ORIGEM = "/PrediosCentro/", PASTA = "Assets/PipaVerse/Cenario/ReeloCity/PrediosCentro/LOD";
  const float QUALIDADE = 0.2f, TELA_LOD0 = 0.30f, TELA_CORTE = 0.006f, MIN_PECA = 1.5f;
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    // ARG "N|Cenario/CasasNovas": outra pasta de origem (20/10: casas novas — grade de ferro da Praca_Casa1 com 37 mil triângulos)
    var argN = ARG; if (ARG.Contains("|")) { var pp = ARG.Split('|'); argN = pp[0]; ORIGEM = "/" + pp[1].Trim('/') + "/"; PASTA = "Assets/PipaVerse/" + pp[1].Trim('/') + "/LOD"; }
    if (argN == "desfazer") { int n = 0;
      foreach (var lgx in Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { var l1 = lgx.transform.Find("LOD1"); if (l1 == null) continue;
        if (!AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(lgx.gameObject)).Contains(ORIGEM)) continue;   // só prédios (nunca as pipas)
        Object.DestroyImmediate(l1.gameObject); Object.DestroyImmediate(lgx); n++; }
      var c0 = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(c0); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(c0);
      return $"LOD desfeito em {n} prédios"; }
    int quer = int.Parse(argN);
    if (!AssetDatabase.IsValidFolder(PASTA)) AssetDatabase.CreateFolder(PASTA.Substring(0, PASTA.LastIndexOf('/')), "LOD");
    // raízes de prédio: instância de prefab (glb) de PrediosCentro, sem LODGroup na raiz
    var raizes = new List<GameObject>();
    foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      var raiz = PrefabUtility.GetOutermostPrefabInstanceRoot(r.gameObject); if (raiz == null || raizes.Contains(raiz)) continue;
      var src = AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(raiz));
      if (!src.Contains(ORIGEM) || raiz.GetComponent<LODGroup>() != null) continue;
      raizes.Add(raiz); }
    int faltam = raizes.Count; var cache = new Dictionary<Mesh, Mesh>(); long triAntes = 0, triDepois = 0; int feitos = 0;
    // malhas já simplificadas antes (em rodadas anteriores): reaproveita pelo nome "<id da malha de origem>"
    foreach (var a in AssetDatabase.FindAssets("t:Mesh", new[] { PASTA }))
      foreach (var m in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(a)).OfType<Mesh>()) cache[m] = m;
    var porNome = cache.Values.GroupBy(m => m.name).ToDictionary(g => g.Key, g => g.First());
    foreach (var raiz in raizes.Take(quer)) {
      var src = AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(raiz));
      var arqLod = $"{PASTA}/{System.IO.Path.GetFileNameWithoutExtension(src)}_LOD1.asset";
      var rends = raiz.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh != null).ToArray();
      if (rends.Length == 0) continue;
      var lod1 = new GameObject("LOD1"); lod1.transform.SetParent(raiz.transform, false);
      var novos = new List<Renderer>();
      foreach (var r0 in rends) triAntes += r0.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3;
      foreach (var r in rends) {
        if (r.bounds.size.magnitude < MIN_PECA) continue;                // peça pequena: só no LOD0
        var orig = r.GetComponent<MeshFilter>().sharedMesh; int t0 = (int)(orig.triangles.LongCount() / 3);
        var chave = $"{orig.GetInstanceID()}_{orig.name}";
        Mesh simp;
        if (t0 < 300) simp = orig;                                         // peça pequena: fica a mesma
        else if (!porNome.TryGetValue(SafeName(src, orig), out simp)) {
          var s = new MeshSimplifier(); s.SimplificationOptions = new SimplificationOptions { PreserveBorderEdges = false, PreserveUVSeamEdges = false, PreserveUVFoldoverEdges = true, PreserveSurfaceCurvature = false, EnableSmartLink = true, VertexLinkDistance = 0.0001, MaxIterationCount = 100, Agressiveness = 7.0, ManualUVComponentCount = false, UVComponentCount = 2 };
          s.Initialize(orig); s.SimplifyMesh(QUALIDADE); simp = s.ToMesh(); simp.name = SafeName(src, orig);
          if (AssetDatabase.LoadMainAssetAtPath(arqLod) == null) AssetDatabase.CreateAsset(simp, arqLod); else AssetDatabase.AddObjectToAsset(simp, arqLod);
          porNome[simp.name] = simp; }
        triDepois += simp.triangles.Length / 3;
        var go = new GameObject(r.name + "_LOD1"); go.layer = r.gameObject.layer; go.isStatic = r.gameObject.isStatic;
        go.transform.SetParent(lod1.transform, false); go.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
        go.transform.localScale = Vector3.Scale(r.transform.lossyScale, new Vector3(1f / raiz.transform.lossyScale.x, 1f / raiz.transform.lossyScale.y, 1f / raiz.transform.lossyScale.z));
        go.AddComponent<MeshFilter>().sharedMesh = simp;
        var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterials = r.sharedMaterials; mr.shadowCastingMode = r.shadowCastingMode; mr.receiveShadows = r.receiveShadows;
        mr.enabled = r.enabled; novos.Add(mr); }
      var lg = raiz.AddComponent<LODGroup>();
      lg.SetLODs(new[] { new LOD(TELA_LOD0, rends.Cast<Renderer>().ToArray()), new LOD(TELA_CORTE, novos.ToArray()) });
      lg.RecalculateBounds(); feitos++; }
    AssetDatabase.SaveAssets();
    var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(cena); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(cena);
    return $"prédios sem LOD: {faltam}; feitos agora {feitos}; triângulos (soma das peças) {triAntes / 1000}k → LOD1 {triDepois / 1000}k; salvo";
  }
  static string SafeName(string src, Mesh m) => System.IO.Path.GetFileNameWithoutExtension(src) + "__" + m.name + "__" + m.vertexCount + "__q20";
}
