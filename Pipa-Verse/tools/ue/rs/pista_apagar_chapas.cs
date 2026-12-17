// 19/10/2026 (Eduardo: "tira aquela porra da frente da rampa, o skate vai tropeçar ali"): a chapa xadrez do pé das rampas é a
// submalha do material MAT_Pista_ChapaXadrez dentro de SM_Metal_PISTA_SkateReelo (coping, corrimãos e chapa juntos), nas 3 pistas.
// Fora do Play: cria SM_Metal_PISTA_SkateReelo_semChapa.asset (a mesma malha SEM essa submalha), troca no MeshFilter e no
// MeshCollider (se usar a mesma malha) das 3 pistas, tira o material da lista e grava UMA CÓPIA da cena para conferir o diff.
// SALVAR = true salva a cena de verdade (só depois de conferir o diff da cópia).
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Text; using System.Collections.Generic;
public static class Script {
  const bool SALVAR = false;
  const string PASTA = "Assets/PipaVerse/Environment/SkateParks/PISTA_SkateReelo/Models/";
  public static string Run() {
    if (EditorApplication.isPlaying) return "em Play: não";
    var sb = new StringBuilder(); Mesh nova = null; Mesh velha = null; int trocados = 0;
    foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
      var ms = r.sharedMaterials; int ic = -1; for (int i = 0; i < ms.Length; i++) if (ms[i] != null && ms[i].name.Contains("Chapa")) ic = i;
      if (ic < 0) continue;
      var m = mf.sharedMesh;
      if (nova == null || velha != m) {
        velha = m;
        var caminho = PASTA + m.name + "_semChapa.asset";
        nova = AssetDatabase.LoadAssetAtPath<Mesh>(caminho);
        if (nova == null) {
          nova = Object.Instantiate(m); nova.name = m.name + "_semChapa";
          var subs = new List<int[]>(); for (int s = 0; s < m.subMeshCount; s++) if (s != ic) subs.Add(m.GetTriangles(s));
          nova.subMeshCount = subs.Count; for (int s = 0; s < subs.Count; s++) nova.SetTriangles(subs[s], s);
          nova.RecalculateBounds(); AssetDatabase.CreateAsset(nova, caminho); AssetDatabase.SaveAssets();
          sb.AppendLine($"malha nova {caminho}: {m.subMeshCount} → {nova.subMeshCount} submalhas (tirada a {ic}, {m.GetTriangles(ic).Length / 3} triângulos da chapa)");
        }
      }
      Undo.RecordObject(mf, "sem chapa"); Undo.RecordObject(r, "sem chapa");
      mf.sharedMesh = nova; var lista = new List<Material>(ms); lista.RemoveAt(ic); r.sharedMaterials = lista.ToArray();
      var mc = r.GetComponent<MeshCollider>(); if (mc != null && mc.sharedMesh == m) { Undo.RecordObject(mc, "sem chapa"); mc.sharedMesh = nova; sb.Append(" (colisor trocado)"); }
      EditorUtility.SetDirty(mf); EditorUtility.SetDirty(r); trocados++;
      var t = r.transform; var c = t.name; var p = t; while (p.parent != null) { p = p.parent; c = p.name + "/" + c; }
      sb.AppendLine($"trocado: {c} | colisor de malha: {(mc != null ? mc.sharedMesh.name : "nenhum")}");
    }
    var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
    if (trocados > 0) EditorSceneManager.MarkSceneDirty(cena);
    string copia = "Assets/_copia_reelocity_sem_chapa.unity";
    if (!SALVAR) { EditorSceneManager.SaveScene(cena, copia, true); sb.AppendLine($"cópia para conferir: {copia} (cena original NÃO salva)"); }
    else { EditorSceneManager.SaveScene(cena); AssetDatabase.DeleteAsset(copia); sb.AppendLine("cena salva; cópia apagada"); }
    return $"{trocados} pistas trocadas\n" + sb;
  }
}
