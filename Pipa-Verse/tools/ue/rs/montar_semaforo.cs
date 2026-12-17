// [06/10/2026] Prefab do semáforo (aprovado no Blender, tools/carros/semaforo.py): Assets/PipaVerse/Veiculos/Semaforo/Semaforo.glb
// -> Resources/Trafego/Semaforo.prefab (focos olhando para +Z; coluna com cápsula de colisão). Roda: bash tools/rs.sh montar_semaforo.cs
using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var glb = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PipaVerse/Veiculos/Semaforo/Semaforo.glb"); if (glb == null) return "glb nao importado";
    var raiz = new GameObject("Semaforo"); var mod = (GameObject)PrefabUtility.InstantiatePrefab(glb); mod.name = "Modelo"; mod.transform.SetParent(raiz.transform, false);
    var b = new Bounds(); bool p = true; string nomes = "";
    foreach (var r in mod.GetComponentsInChildren<Renderer>(true)) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; nomes += r.name + " "; if (p) { b = r.bounds; p = false; } else b.Encapsulate(r.bounds); }
    var cap = raiz.AddComponent<CapsuleCollider>(); cap.radius = 0.08f; cap.height = 3.2f; cap.center = new Vector3(0f, 1.6f, 0f);
    PrefabUtility.SaveAsPrefabAsset(raiz, "Assets/PipaVerse/Resources/Trafego/Semaforo.prefab"); Object.DestroyImmediate(raiz); AssetDatabase.SaveAssets();
    return $"Semaforo.prefab: caixa {b.min:F2}..{b.max:F2}; peças: {nomes}";
} }
