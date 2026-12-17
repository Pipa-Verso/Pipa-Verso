// [19/10/2026] Eduardo: "em vez de substituir os prédios antigos que faltaram, melhore eles, tá muito low poly": troca os 45
// Predio_Q* que ficaram pelos prédios REFEITOS no Blender (tools/predios_centro/b_predio_real.py: vãos reais, esquadria,
// peitoril, grade, ar-condicionado, sacada com guarda-corpo, porta de aço, platibanda, caixa-d'água) no MESMO lote/altura/frente.
// Plano: tools/predios_centro/unity_reais.txt ("lote|x|y|z|giro"). .glb em Assets/PipaVerse/Cenario/ReeloCity/PrediosCentro/Reais.
// O antigo é APAGADO; o novo fica em Bairro_Centro/PrediosReais com o mesmo nome do lote. Fora do Play; cópia da cena antes;
// colisor de malha; estático; salva e conta blocos !u!115.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO: em Play/compilando";
    const string PASTA = "Assets/PipaVerse/Cenario/ReeloCity/PrediosCentro/Reais/";
    string raizProj = "D:/Pipa Verse/Pipa-Verse/";
    var centro = GameObject.Find("ReeloCityBairros")?.transform.Find("Bairro_Centro"); if (!centro) return "ERRO: sem Bairro_Centro";
    var cena = centro.gameObject.scene;
    if (cena.isDirty) return "ERRO: cena suja ao entrar — não salvo nada";
    var bk = raizProj + "Backups/cena_antes_predios_reais_1910.unity";
    if (!System.IO.File.Exists(bk)) System.IO.File.Copy(System.IO.Path.GetFullPath(cena.path), bk);
    var I = System.Globalization.CultureInfo.InvariantCulture;
    var plano = System.IO.File.ReadAllLines(raizProj + "tools/predios_centro/unity_reais.txt").Where(l => l.Contains("|")).Select(l => l.Split('|')).ToList();
    AssetDatabase.StartAssetEditing();
    try { foreach (var p in plano) AssetDatabase.ImportAsset(PASTA + p[0] + ".glb", ImportAssetOptions.ForceSynchronousImport); }
    finally { AssetDatabase.StopAssetEditing(); }
    var faltam = plano.Where(p => !AssetDatabase.LoadAssetAtPath<GameObject>(PASTA + p[0] + ".glb")).Select(p => p[0]).ToList();
    if (faltam.Count > 0) return "ERRO: não importados: " + string.Join(", ", faltam) + " — nada mudou na cena";
    var pai = centro.Find("PrediosReais"); if (!pai) { pai = new GameObject("PrediosReais").transform; pai.SetParent(centro, false); }
    int ok = 0, apagados = 0;
    foreach (var p in plano) {
      var velho = centro.Find(p[0]); if (velho) { Object.DestroyImmediate(velho.gameObject); apagados++; }
      var ja = pai.Find(p[0]); if (ja) Object.DestroyImmediate(ja.gameObject);
      var pre = AssetDatabase.LoadAssetAtPath<GameObject>(PASTA + p[0] + ".glb");
      var go = (GameObject)PrefabUtility.InstantiatePrefab(pre, pai) ?? Object.Instantiate(pre, pai);
      go.name = p[0];
      go.transform.SetPositionAndRotation(new Vector3(float.Parse(p[1], I), float.Parse(p[2], I), float.Parse(p[3], I)), Quaternion.Euler(0, float.Parse(p[4], I), 0));
      foreach (var t in go.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
      foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh && !mf.GetComponent<Collider>()) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
      ok++;
    }
    EditorSceneManager.MarkSceneDirty(cena);
    bool salvo = EditorSceneManager.SaveScene(cena);
    int u115 = System.Text.RegularExpressions.Regex.Matches(System.IO.File.ReadAllText(System.IO.Path.GetFullPath(cena.path)), @"--- !u!115 ").Count;
    return $"refeitos {ok}, antigos apagados {apagados}, salvo={salvo}, blocos !u!115={u115}";
  }
}
