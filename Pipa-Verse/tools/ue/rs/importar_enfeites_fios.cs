// [19/10/2026] Enfeites nos fios (aprovados no Blender: Enfeites_Fios.blend): tênis pendurados (Vila/Laje Nova) e 26 rabiolas.
// ReeloCityBairros/RedeEletrica/{RE_Tenis, RE_Rabiolas}, girados 180° em Y como o resto da rede, static, sem colisor.
// Desfazer: apagar os dois objetos.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement;
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    const string A = "Assets/PipaVerse/Cenario/RedeEletrica/";
    var raiz = GameObject.Find("ReeloCityBairros/RedeEletrica"); if (!raiz) return "ERRO: sem ReeloCityBairros/RedeEletrica";
    var s = new System.Text.StringBuilder();
    foreach (var n in new[] { "RE_Tenis", "RE_Rabiolas" }) {
        var velho = raiz.transform.Find(n); if (velho) Object.DestroyImmediate(velho.gameObject);
        AssetDatabase.ImportAsset(A + n + ".glb", ImportAssetOptions.ForceUpdate);
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>(A + n + ".glb"); if (!pf) { s.Append(n + ": NÃO importou; "); continue; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, raiz.transform); go.name = n;
        go.transform.localPosition = Vector3.zero; go.transform.localRotation = Quaternion.Euler(0, 180, 0);
        foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = true;
        var b = new Bounds(); bool tem = false;
        foreach (var r in go.GetComponentsInChildren<Renderer>()) { if (!tem) { b = r.bounds; tem = true; } else b.Encapsulate(r.bounds); }
        s.Append($"{n}: {go.GetComponentsInChildren<Renderer>().Length} malhas, caixa {b.min.ToString("F0")}..{b.max.ToString("F0")}; ");
    }
    EditorSceneManager.MarkSceneDirty(raiz.scene); EditorSceneManager.SaveScene(raiz.scene);
    return s + "cena salva";
} }
