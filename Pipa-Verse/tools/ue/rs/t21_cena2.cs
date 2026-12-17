// 12/11/2026 t21 CENA2 (Eduardo: "objeto estranho em cima do asfalto, limpar e deixar só o asfalto"). Fora do Play.
// A 1ª passada (t21_apagar_aplicar.cs, 21:25) apagou só os 5 LOD1; os 5 LOD0 visíveis estão dentro da instância de prefab
// (modelo FBX do Sketchfab) do prédio. Aqui: relê a ReeloCity (abre aditiva se não estiver aberta), acha cada placa LOD0;
// se já não existe (o t24 apagou peças do 99 e do B154), só registra. Mesma checagem de chão: só apaga com ≤ 15% da área sem
// outro chão até 0,6 m embaixo. Se for parte de prefab: desempacota SÓ a instância daquele prédio (raiz mais externa,
// que tem que ficar dentro de um Predio_*), depois apaga, ajusta LODGroups, SaveScene e fecha o que abriu.
// Saída: tools/agentes_12-11/t21_asfalto/cena2.txt
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic; using System.Text;
public static class Script {
  static string Cam(Transform t){ var s=t.name; while(t.parent!=null){t=t.parent; s=t.name+"/"+s;} return s; }
  public static string Run() {
    if (EditorApplication.isPlaying) return "em Play — não mexi";
    const string caminho = "Assets/PipaVerse/Cenas/ReeloCity.unity";
    var alvos = new[] {
      "Predio_residencial_a_beira-mar/Sketchfab_model/Project Name.fbx/RootNode/Group/Sketchfab_model.001/Apartment /AB17_OBJ12/3DSMeshMatrix.006/Object_16/Object_16_Material7_0",
      "Predio_99_tower_residential_modern_apartment_build/*/RootNode/Plane002/Plane002_Material #2_0",
      "Predio_99_tower_residential_modern_apartment_build/*/RootNode/Line196/Line196_23 - Default_0",
      "Predio_72_high_rise_office_building/*/RootNode/Office Building/Office Building_Material.004_0",
      "Predio_B154_predio_2/*/RootNode/pCube21/pCube21_cal*" };
    var cena = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(caminho); bool ja = cena.IsValid() && cena.isLoaded;
    if (ja && cena.isDirty) return "ReeloCity aberta com mudança não salva (não mexi)";
    if (!ja) cena = EditorSceneManager.OpenScene(caminho, OpenSceneMode.Additive);
    var todos = cena.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).Select(t => (t, c: Cam(t))).ToList();
    bool Casa(string c, string a) { // "*" no meio = qualquer trecho; "*" no fim = prefixo do nome
      var partes = a.Split('*'); if (partes.Length == 1) return c.EndsWith(a);
      int i = c.IndexOf(partes[0]); if (i < 0) return false; i += partes[0].Length;
      for (int k = 1; k < partes.Length; k++) { if (partes[k].Length == 0) return true; int j = c.IndexOf(partes[k], i); if (j < 0) return false; i = j + partes[k].Length; }
      return i == c.Length; }
    var sb = new StringBuilder(); var apagar = new List<GameObject>(); int desemp = 0;
    Physics.SyncTransforms(); bool bf = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true;
    foreach (var a in alvos) {
      var ls = todos.Where(x => Casa(x.c, a) && !x.c.Contains("/LOD1/")).ToList();
      if (ls.Count == 0) { sb.AppendLine("JÁ NÃO EXISTE (nada a fazer): " + a); continue; }
      if (ls.Count > 1) { sb.AppendLine($"AMBÍGUO ({ls.Count}) — não apago: " + a + " -> " + string.Join(" ; ", ls.Select(x => x.c))); continue; }
      var t = ls[0].t; var go = t.gameObject; var r = go.GetComponent<MeshRenderer>(); var mf = go.GetComponent<MeshFilter>();
      if (t.childCount > 0) { sb.AppendLine("TEM FILHOS — não apago: " + ls[0].c); continue; }
      float fr = 0; string med = "sem malha";
      if (r && mf && mf.sharedMesh) {
        var m = mf.sharedMesh; var M = t.localToWorldMatrix; var v = new List<Vector3>(); m.GetVertices(v); var idx = m.triangles;
        int amos = 0, sem = 0; float area = 0; var meus = go.GetComponents<Collider>();
        for (int k = 0; k + 2 < idx.Length; k += 3) {
          var p0 = M.MultiplyPoint3x4(v[idx[k]]); var p1 = M.MultiplyPoint3x4(v[idx[k+1]]); var p2 = M.MultiplyPoint3x4(v[idx[k+2]]);
          var n = Vector3.Cross(p1 - p0, p2 - p0); if (n.magnitude < 1e-6f || Mathf.Abs(n.normalized.y) < 0.85f) continue; area += n.magnitude / 2;
          foreach (var (u, w) in new[] { (1/3f, 1/3f), (0.7f, 0.15f), (0.15f, 0.7f), (0.15f, 0.15f) }) {
            var q = p0 + u * (p1 - p0) + w * (p2 - p0); amos++;
            var hs = Physics.RaycastAll(q + Vector3.up * 0.05f, Vector3.down, 0.65f, ~0, QueryTriggerInteraction.Ignore);
            if (!hs.Any(h => !meus.Contains(h.collider) && h.collider.transform != t && !h.collider.attachedRigidbody)) sem++; } }
        fr = amos > 0 ? sem / (float)amos : 0; var bb = r.bounds;
        med = $"caixa c=({bb.center.x:F1},{bb.center.y:F2},{bb.center.z:F1}) s=({bb.size.x:F1},{bb.size.y:F2},{bb.size.z:F1}) área p/ cima {area:F1} m², sem chão {sem}/{amos}";
      }
      if (fr > 0.15f) { sb.AppendLine($"MAIS DE 15% SEM CHÃO — não apago (abriria buraco): {ls[0].c} | {med}"); continue; }
      if (PrefabUtility.IsPartOfPrefabInstance(go)) {
        var raiz = PrefabUtility.GetOutermostPrefabInstanceRoot(go); var cr = Cam(raiz.transform);
        if (!cr.Contains("/Predio_") || raiz.transform.parent == null) { sb.AppendLine($"PREFAB fora de um prédio ({cr}) — não desempacotei/apaguei: {ls[0].c}"); continue; }
        PrefabUtility.UnpackPrefabInstance(raiz, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); desemp++;
        sb.AppendLine("desempacotado (só este prédio): " + cr);
      }
      sb.AppendLine($"APAGAR: {Cam(t)} | {med}"); apagar.Add(go);
    }
    Physics.queriesHitBackfaces = bf;
    var lods = apagar.SelectMany(g => g.GetComponentsInParent<LODGroup>(true)).Distinct().ToList();
    foreach (var g in apagar) Object.DestroyImmediate(g);
    int lodFix = 0;
    foreach (var lg in lods) { if (!lg) continue; var L = lg.GetLODs(); bool mud = false;
      for (int i = 0; i < L.Length; i++) { var rs = L[i].renderers.Where(x => x != null).ToArray(); if (rs.Length != L[i].renderers.Length) { L[i].renderers = rs; mud = true; } }
      if (mud) { lg.SetLODs(L); lg.RecalculateBounds(); lodFix++; } }
    bool ok = true;
    if (apagar.Count > 0 || desemp > 0) { EditorSceneManager.MarkSceneDirty(cena); ok = EditorSceneManager.SaveScene(cena); }
    sb.AppendLine($"APAGADOS {apagar.Count}, prédios desempacotados {desemp}, LODGroups ajustados {lodFix}, salvo {ok}");
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t21_asfalto/cena2.txt", sb.ToString());
    if (!ja) EditorSceneManager.CloseScene(cena, true);
    return $"t21 cena2: apagados {apagar.Count}, desempacotados {desemp}, LOD {lodFix}, salvo {ok} (detalhe em t21_asfalto/cena2.txt)";
  }
}
