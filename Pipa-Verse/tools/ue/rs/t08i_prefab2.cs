// T08 integração 22/10 — CORREÇÃO dos prefabs (achado na foto de depois, arbustos escuros):
//  1) o glTFast separa cada primitiva do .glb em uma malha própria (folha e casca dos arbustos viraram 2 malhas por LOD) — o passo 1
//     pegava só uma malha por LOD (LOD0 sem galhos; LOD1/LOD2 só galhos). Agora cada LOD leva TODAS as malhas do nó <nome>_LODn.
//  2) as folhas dos arbustos vieram com as normais para DENTRO da copa (8% para fora): o Blender ilumina a face de trás invertendo a
//     normal, a URP não -> copa escura. Malha copiada (Assets/.../PlantasPraca/malhas) com normal invertida (e tangente.w) quando
//     menos de 30% das normais apontam para fora do centro. Forma/triângulos idênticos.
//  3) flags de static/layer no próprio prefab; as instâncias da cena recebem as flags de novo e perdem overrides órfãos. Salva a cena.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.IO; using System.Linq; using System.Collections.Generic; using System.Globalization;
public static class Script {
  const string DEST = "Assets/PipaVerse/Cenario/PlantasPraca";
  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO: play/compilando";
    var CI = CultureInfo.InvariantCulture; var log = new System.Text.StringBuilder();
    if (!AssetDatabase.IsValidFolder(DEST + "/malhas")) AssetDatabase.CreateFolder(DEST, "malhas");
    Material M(string n) => AssetDatabase.LoadAssetAtPath<Material>(DEST + "/" + n + ".mat");
    var mats = new Dictionary<string, Material>();
    foreach (var cor in new[] { "vermelha", "rosa", "branca" }) { mats["Vinca_" + cor] = M("Vinca_" + cor); mats["Vinca_" + cor + "_LOD3_mat"] = M("Vinca_" + cor + "_impostor"); }
    mats["Arbusto_folha"] = M("Arbusto_folha"); mats["Arbusto_casca"] = M("Arbusto_casca");
    foreach (var a in new[] { "Arbusto_A", "Arbusto_B" }) mats[a + "_LOD3_mat"] = M(a + "_impostor");
    if (mats.Values.Any(m => m == null)) return "ERRO: material faltando";
    var faixa = new Dictionary<string, float[]> { { "Vinca", new[] { 8f, 18f, 35f, 80f } }, { "Arbusto", new[] { 12f, 25f, 45f, 150f } } };
    const StaticEditorFlags FLAGS = StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic;   // = as 1172 antigas
    var nomes = new[] { "Vinca_vermelha", "Vinca_rosa", "Vinca_branca", "Arbusto_A", "Arbusto_B" };
    foreach (var nome in nomes) {
      var glb = AssetDatabase.LoadAssetAtPath<GameObject>(DEST + "/" + nome + ".glb"); if (!glb) return "ERRO glb " + nome;
      var raiz = new GameObject(nome); var lods = new LOD[4]; var tris = new int[4]; var info = new List<string>();
      for (int n = 0; n < 4; n++) {
        var no = glb.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == nome + "_LOD" + n); if (!no) return "ERRO no " + nome + "_LOD" + n;
        var rs = new List<Renderer>(); int k = 0;
        foreach (var r0 in no.GetComponentsInChildren<MeshRenderer>(true)) {
          var me = r0.GetComponent<MeshFilter>().sharedMesh; var v = me.vertices; var nn = me.normals; var c = me.bounds.center; int fora = 0;
          for (int i = 0; i < v.Length; i++) if (Vector3.Dot(nn[i], new Vector3(v[i].x - c.x, 0, v[i].z - c.z) + (v[i].y - c.y) * Vector3.up) > 0) fora++;
          float pct = 100f * fora / Mathf.Max(1, v.Length); var nomeMat = r0.sharedMaterial ? r0.sharedMaterial.name : "";
          bool folha = nomeMat == "Arbusto_folha"; Mesh usar = me;
          if (folha && pct < 30f && n < 3) {
            var ap = DEST + "/malhas/" + me.name + "_normal_fora.asset"; var cp = Object.Instantiate(me); cp.name = me.name + "_normal_fora";
            cp.normals = nn.Select(x => -x).ToArray(); var tg = cp.tangents; if (tg.Length == v.Length) cp.tangents = tg.Select(t => new Vector4(t.x, t.y, t.z, -t.w)).ToArray();
            var velho = AssetDatabase.LoadAssetAtPath<Mesh>(ap); if (velho) { EditorUtility.CopySerialized(cp, velho); usar = velho; Object.DestroyImmediate(cp); } else { AssetDatabase.CreateAsset(cp, ap); usar = cp; } }
          var go = new GameObject(nome + "_LOD" + n + (k > 0 ? "_" + k : "")); go.transform.SetParent(raiz.transform, false);
          go.transform.localPosition = glb.transform.InverseTransformPoint(r0.transform.position); go.transform.localRotation = Quaternion.Inverse(glb.transform.rotation) * r0.transform.rotation; go.transform.localScale = r0.transform.lossyScale;
          go.AddComponent<MeshFilter>().sharedMesh = usar; var r = go.AddComponent<MeshRenderer>();
          r.sharedMaterials = r0.sharedMaterials.Select(m => mats.TryGetValue(m.name, out var mm) ? mm : null).ToArray();
          if (r.sharedMaterials.Any(m => m == null)) return "ERRO mat " + nome + " " + string.Join(",", r0.sharedMaterials.Select(m => m.name));
          r.shadowCastingMode = n == 3 ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On; r.receiveShadows = true;
          r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.BlendProbes; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.BlendProbes;
          rs.Add(r); tris[n] += me.triangles.Length / 3; info.Add("LOD" + n + ":" + nomeMat + " " + me.triangles.Length / 3 + "tri fora=" + pct.ToString("F0", CI) + "%" + (usar != me ? "->invertida" : "")); k++; }
        lods[n] = new LOD(0.5f / (n + 1), rs.ToArray()); }
      var lg = raiz.AddComponent<LODGroup>(); lg.SetLODs(lods); lg.RecalculateBounds();
      float tam = lg.size; var fx = faixa[nome.StartsWith("Vinca") ? "Vinca" : "Arbusto"];
      for (int n = 0; n < 4; n++) lods[n].screenRelativeTransitionHeight = tam / (2f * fx[n] * Mathf.Tan(30f * Mathf.Deg2Rad));
      lg.SetLODs(lods); lg.fadeMode = LODFadeMode.CrossFade; lg.animateCrossFading = true;
      foreach (var t in raiz.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, FLAGS);
      PrefabUtility.SaveAsPrefabAsset(raiz, DEST + "/" + nome + ".prefab"); Object.DestroyImmediate(raiz);
      log.Append("\n" + nome + " tris=" + string.Join("/", tris) + " | " + string.Join(" ; ", info)); }
    AssetDatabase.SaveAssets();
    // instâncias da cena
    var pfs = nomes.Select(n => AssetDatabase.LoadAssetAtPath<GameObject>(DEST + "/" + n + ".prefab")).ToList(); int inst = 0, semFlag = 0; var maiorBase = 0f;
    foreach (var lg in Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      var go = lg.gameObject; var src = PrefabUtility.GetCorrespondingObjectFromSource(go); if (!src || !pfs.Contains(src)) continue;
      PrefabUtility.RemoveUnusedOverrides(new[] { go }, InteractionMode.AutomatedAction);
      foreach (var t in go.GetComponentsInChildren<Transform>(true)) if (GameObjectUtility.GetStaticEditorFlags(t.gameObject) != FLAGS) { GameObjectUtility.SetStaticEditorFlags(t.gameObject, FLAGS); semFlag++; }
      inst++; }
    var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(cena); bool salvo = EditorSceneManager.SaveScene(cena);
    return "instancias=" + inst + " flagsReaplicadas=" + semFlag + " salvo=" + salvo + log;
  }
}
