// [19/10/2026] Rede elétrica: aplaina o morro sob a Subestação Reelo (x 780..840, z 588..632, pátio a 0,8 m) com talude de 6 m.
// Só abaixa. Malha nova: MalhaViaria/Chao_grama_cidade_subestacao.asset (a anterior continua no disco). Atualiza o MeshCollider.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement;
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var go = GameObject.Find("ReeloCityBairros/Chao_grama_cidade"); var mf = go.GetComponent<MeshFilter>(); var orig = mf.sharedMesh;
    var m = Object.Instantiate(orig); m.name = "Chao_grama_cidade_subestacao";
    var v = m.vertices; int n = 0; var tr = go.transform;
    for (int i = 0; i < v.Length; i++) {
        var w = tr.TransformPoint(v[i]);
        float dx = Mathf.Max(0, Mathf.Max(778f - w.x, w.x - 842f)), dz = Mathf.Max(0, Mathf.Max(586f - w.z, w.z - 634f));
        float d = Mathf.Sqrt(dx * dx + dz * dz); if (d > 6f) continue;
        float alvo = 0.75f + d * 1.2f;                                  // talude 1:0,8 a partir da borda do pátio
        if (w.y > alvo) { w.y = alvo; v[i] = tr.InverseTransformPoint(w); n++; }
    }
    m.vertices = v; m.RecalculateNormals(); m.RecalculateBounds();
    var arq = "Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/Chao_grama_cidade_subestacao.asset";
    AssetDatabase.CreateAsset(m, arq); AssetDatabase.SaveAssets();
    mf.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(arq);
    var mc = go.GetComponent<MeshCollider>(); if (mc) mc.sharedMesh = mf.sharedMesh;
    EditorSceneManager.MarkSceneDirty(go.scene); EditorSceneManager.SaveScene(go.scene);
    return $"vértices abaixados: {n}; malha {arq}; cena salva";
} }
