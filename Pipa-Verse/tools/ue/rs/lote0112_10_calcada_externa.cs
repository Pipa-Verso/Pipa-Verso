using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Text; using System.Collections.Generic;
// Lote 01/12/2026, item 10 (colisão fantasma), 02/12. ARG (arquivo lote0112_10_modo.txt ao lado): simular | aplicar
// Apaga os 10 "membros esvaziados" do i07b no Bairro_Parque (Calcada_externa + 9 Calcada_saida_*): visual com 0 triângulo
// (a peça foi absorvida pelo Piso_quarteiroes no i07b, que tem visual e colisão próprios). O Calcada_externa ainda colidia com
// Colisao_T14/Calcada_externa_colisao.asset (2.068 triângulos SEM nenhum visual = colisor órfão). Lei "substituído = apagado":
// sai o GameObject, sai a malha vazia dele e sai a colisão órfã. Só apaga se o visual tiver MESMO 0 triângulo.
public static class Script {
  const string CENA = "Assets/PipaVerse/Cenas/ReeloCity.unity";
  const string REC = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/";
  const string COL_ORFA = "Assets/PipaVerse/Cenario/Colisao_T14/Calcada_externa_colisao.asset";
  static readonly string[] NOMES = { "Calcada_externa", "Calcada_saida_S1", "Calcada_saida_S2", "Calcada_saida_E5", "Calcada_saida_E6",
    "Calcada_saida_N7", "Calcada_saida_N8", "Calcada_saida_N9", "Calcada_saida_W3", "Calcada_saida_W4" };
  public static string Run() {
    string modo = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/rs/lote0112_10_modo.txt").Trim();
    if (EditorApplication.isPlaying) return "RECUSADO: editor em Play";
    if (System.IO.Directory.Exists("D:/Pipa Verse/Pipa-Verse/tools/.PARAR_MEMORIA") || System.IO.File.Exists("D:/Pipa Verse/Pipa-Verse/tools/.PARAR_MEMORIA")) return "RECUSADO: .PARAR_MEMORIA";
    var dono = "D:/Pipa Verse/Pipa-Verse/tools/.trava_unity/dono.txt";
    if (modo == "aplicar" && (!System.IO.File.Exists(dono) || !System.IO.File.ReadAllText(dono).Contains("item10"))) return "RECUSADO: trava do editor não é do item10";
    for (int i = 0; i < EditorSceneManager.sceneCount; i++) { var sc = EditorSceneManager.GetSceneAt(i); if (sc.isDirty) return $"RECUSADO: cena aberta com mudança não salva ({sc.path}) — de outro agente, não descarto"; }
    var antes = EditorSceneManager.GetActiveScene().path;
    var cena = EditorSceneManager.OpenScene(CENA, OpenSceneMode.Single);
    var sb = new StringBuilder($"modo={modo} cena={cena.path}\n");
    var parque = cena.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).FirstOrDefault(t => t.name == "Bairro_Parque");
    if (parque == null) return "ERRO: Bairro_Parque não achado";
    var apagar = new List<GameObject>(); var malhas = new List<string>(); bool ok = true;
    foreach (var n in NOMES) {
      var t = parque.Find(n);
      if (t == null) { sb.AppendLine($"  {n}: não existe (já apagado?)"); continue; }
      var mf = t.GetComponent<MeshFilter>(); var mc = t.GetComponent<MeshCollider>();
      int triV = mf && mf.sharedMesh ? (int)Enumerable.Range(0, mf.sharedMesh.subMeshCount).Sum(k => (long)mf.sharedMesh.GetIndexCount(k)) / 3 : -1;
      int triC = mc && mc.sharedMesh ? (int)Enumerable.Range(0, mc.sharedMesh.subMeshCount).Sum(k => (long)mc.sharedMesh.GetIndexCount(k)) / 3 : -1;
      string pV = mf && mf.sharedMesh ? AssetDatabase.GetAssetPath(mf.sharedMesh) : "", pC = mc && mc.sharedMesh ? AssetDatabase.GetAssetPath(mc.sharedMesh) : "";
      bool filhos = t.childCount > 0;
      sb.AppendLine($"  {n}: ativo={t.gameObject.activeSelf} visual={pV} tri={triV} | colisão={pC} tri={triC} | filhos={t.childCount}");
      if (triV != 0 || filhos || (pV != REC + "Bairro_Parque_" + n + ".asset")) { sb.AppendLine("    RECUSA: visual não vazio, com filhos ou malha inesperada"); ok = false; continue; }
      if (pC != pV && pC != COL_ORFA) { sb.AppendLine("    RECUSA: colisão inesperada"); ok = false; continue; }
      apagar.Add(t.gameObject); malhas.Add(pV);
    }
    if (!ok) return sb + "RECUSADO (nada apagado)";
    if (modo != "aplicar") return sb + $"SIMULAR: apagaria {apagar.Count} objetos, {malhas.Count} malhas vazias e {COL_ORFA}";
    foreach (var g in apagar) Object.DestroyImmediate(g);
    EditorSceneManager.MarkSceneDirty(cena);
    bool salvou = EditorSceneManager.SaveScene(cena);
    int del = 0; foreach (var p in malhas.Concat(new[] { COL_ORFA })) if (AssetDatabase.LoadAssetAtPath<Object>(p) != null && AssetDatabase.DeleteAsset(p)) del++;
    AssetDatabase.SaveAssets();
    sb.AppendLine($"APLICADO: {apagar.Count} objetos apagados, cena salva={salvou}, {del} assets apagados");
    if (!string.IsNullOrEmpty(antes) && antes != CENA) EditorSceneManager.OpenScene(antes, OpenSceneMode.Single);
    return sb.ToString();
  }
}
