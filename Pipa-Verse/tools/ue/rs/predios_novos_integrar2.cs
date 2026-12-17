// [19/10/2026] 2ª PASSADA (cópia de predios_novos_integrar.cs): +6 prédios grandes de distribuicao2.json (agente, terreno livre das quadras) e −8 Predio_Q*; não refaz os 32.
// [19/10/2026] Ordem do Eduardo ("leve esses prédios para o unity e termine a substituição"): coloca os 32 prédios do
// Sketchfab (limpos no Blender, aprovados em Centro_predios_novos.blend) no Bairro_Centro/PrediosNovos e APAGA os 42
// Predio_Q* que eles substituem. Plano: tools/predios_centro/unity_plano2.txt ("modelo|x|y|z|giro" + "#TIRAR" + nomes).
// Os .glb já estão em Assets/PipaVerse/Cenario/ReeloCity/PrediosCentro (glTFast; frente = +Z). Fora do Play; cópia da cena
// em Backups antes; colisor de malha em cada peça; estático; salva e conta blocos !u!115 (tem que ser 0).
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO: em Play/compilando";
    const string PASTA = "Assets/PipaVerse/Cenario/ReeloCity/PrediosCentro/";
    string raizProj = "D:/Pipa Verse/Pipa-Verse/";
    var centro = GameObject.Find("ReeloCityBairros")?.transform.Find("Bairro_Centro"); if (!centro) return "ERRO: sem Bairro_Centro";
    var cena = centro.gameObject.scene;
    // 19/10: a 65 entregou a cena limpa; a única sujeira possível é a PrediosNovos da 1ª tentativa (refeita abaixo)
    var bk = raizProj + "Backups/cena_antes_predios_centro2_1910.unity";
    if (!System.IO.File.Exists(bk)) System.IO.File.Copy(System.IO.Path.GetFullPath(cena.path), bk);
    var txt = System.IO.File.ReadAllLines(raizProj + "tools/predios_centro/unity_plano2.txt");
    int corte = System.Array.IndexOf(txt, "#TIRAR");
    var plano = txt.Take(corte).Where(l => l.Contains("|")).Select(l => l.Split('|')).ToList();
    var tirar = txt.Skip(corte + 1).Where(l => l.Trim().Length > 0).Select(l => l.Trim()).ToList();
    AssetDatabase.Refresh();
    var log = new System.Text.StringBuilder(); var I = System.Globalization.CultureInfo.InvariantCulture;
    var pai = centro.Find("PrediosNovos"); if (!pai) return "ERRO: sem PrediosNovos (rodar a 1ª passada antes)";
    foreach (var p in plano) { var velho = pai.Find("Predio_" + p[0]); if (velho) Object.DestroyImmediate(velho.gameObject); }   // 2ª passada: só os 6 novos
    int ok = 0; var faltam = new List<string>();
    foreach (var p in plano) {
      var pre = AssetDatabase.LoadAssetAtPath<GameObject>(PASTA + p[0] + ".glb");
      if (!pre) { faltam.Add(p[0]); continue; }
      var go = (GameObject)PrefabUtility.InstantiatePrefab(pre, pai) ?? Object.Instantiate(pre, pai);   // glTFast: o .glb não é prefab
      go.name = "Predio_" + p[0];
      go.transform.SetPositionAndRotation(new Vector3(float.Parse(p[1], I), float.Parse(p[2], I), float.Parse(p[3], I)), Quaternion.Euler(0, float.Parse(p[4], I), 0));
      foreach (var t in go.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
      foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh && !mf.GetComponent<Collider>()) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
      ok++;
    }
    if (faltam.Count > 0) { return "ERRO: .glb não importados: " + string.Join(", ", faltam) + " — nada foi apagado"; }
    int apagados = 0;
    foreach (var n in tirar) { var t = centro.Find(n); if (t) { Object.DestroyImmediate(t.gameObject); apagados++; } else log.Append(" (não achei " + n + ")"); }
    EditorSceneManager.MarkSceneDirty(cena);
    bool salvo = EditorSceneManager.SaveScene(cena);
    int u115 = System.Text.RegularExpressions.Regex.Matches(System.IO.File.ReadAllText(System.IO.Path.GetFullPath(cena.path)), @"--- !u!115 ").Count;
    return $"colocados {ok}, apagados {apagados}/{tirar.Count}, salvo={salvo}, blocos !u!115={u115}" + log;
  }
}
