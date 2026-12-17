// Item 11 do lote 01/12/2026 (02/12, autorizado pelo Eduardo: "Ta autorizado"): a parede Corpo_elev das torres passa a ser a malha
// cortada (sem o pedaço escondido atrás do vidro) gravada por v11_torres.cs em Environment/Centro/Elevadores/MalhasCortadas/.
// Só o MeshFilter (o desenho) troca; o MeshCollider continua com a malha inteira (a colisão da fachada não muda).
// Abre a cena Assets/PipaVerse/Gerado/Cidade/ReeloCity.unity, troca e grava. Mexe só nos MeshFilters que hoje desenham Corpo_elev.001 de uma Torre_Tn.fbx.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  const string CENA = "Assets/PipaVerse/Gerado/Cidade/ReeloCity.unity";
  const string FBX = "Assets/PipaVerse/Environment/Centro/Elevadores/Models/Torre_T";
  const string CORTE = "Assets/PipaVerse/Environment/Centro/Elevadores/MalhasCortadas/Torre_T";
  public static string Run() {
    if (EditorApplication.isPlaying) return "em play";
    for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return "ERRO: cena suja aberta: " + SceneManager.GetSceneAt(i).path;
    var troca = new Dictionary<Mesh, Mesh>(); var sb = new StringBuilder();
    for (int n = 1; n <= 12; n++) {
      var nova = AssetDatabase.LoadAssetAtPath<Mesh>($"{CORTE}{n}_Corpo_elev.001.asset"); if (!nova) continue;
      var velha = AssetDatabase.LoadAllAssetsAtPath($"{FBX}{n}.fbx").OfType<Mesh>().FirstOrDefault(m => m.name == "Corpo_elev.001");
      if (!velha) { sb.Append($"T{n}: Corpo_elev.001 não achado no fbx; "); continue; }
      troca[velha] = nova;
    }
    var setup = EditorSceneManager.GetSceneManagerSetup();
    var cena = EditorSceneManager.OpenScene(CENA, OpenSceneMode.Single);
    int trocados = 0, colisores = 0;
    foreach (var mf in cena.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MeshFilter>(true))) {
      if (!mf.sharedMesh || !troca.TryGetValue(mf.sharedMesh, out var nova)) continue;
      string p = mf.name; var t = mf.transform; while (t.parent) { t = t.parent; p = t.name + "/" + p; }
      mf.sharedMesh = nova; EditorUtility.SetDirty(mf); trocados++;
      var mc = mf.GetComponent<MeshCollider>(); if (mc && mc.sharedMesh && troca.ContainsKey(mc.sharedMesh)) colisores++;
      sb.Append($"{p} -> {nova.name}; ");
    }
    if (trocados > 0) EditorSceneManager.SaveScene(cena);
    int resto = cena.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MeshFilter>(true)).Count(mf => mf.sharedMesh && troca.ContainsKey(mf.sharedMesh));
    if (setup != null && setup.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(setup);
    return $"{CENA}: {troca.Count} malhas cortadas, {trocados} MeshFilters trocados, {colisores} colisores mantidos na malha inteira, sobram desenhando a velha: {resto} | {sb}";
  }
}
