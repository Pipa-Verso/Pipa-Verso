// [07/10/2026] O morro em volta (Chao_grama_cidade) cobria a perimetral (leste a 10–16 m, ondulações de 3–7 cm no sul).
// Rebaixa o terreno: dentro da faixa da cidade (perimetral + avenida + calçada + 17 m) fica em −0,08 (abaixo do asfalto 0,02);
// fora sobe em talude de 0,35 (≈19°) até encontrar o morro original. Só ABAIXA, nunca levanta. Malha nova salva à parte
// (a original fica como asset: Malhas/..., desfazer = trocar de volta).
using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var go = GameObject.Find("ReeloCityBairros/Chao_grama_cidade"); var mf = go.GetComponent<MeshFilter>(); var orig = mf.sharedMesh;
    var m = Object.Instantiate(orig); m.name = "Chao_grama_cidade_rebaixado";
    var W = go.transform.localToWorldMatrix; var Wi = go.transform.worldToLocalMatrix; var V = m.vertices; int n = 0; float maxDesce = 0;
    var ROTS = new[] { new Vector2(-205, 188), new Vector2(999, 188), new Vector2(180, -130), new Vector2(562, -130), new Vector2(180, 559), new Vector2(562, 559) };
    const float X0 = -222, X1 = 1016, Z0 = -147, Z1 = 576, BASE = -0.08f, TALUDE = 0.35f;
    for (int i = 0; i < V.Length; i++) {
        var p = W.MultiplyPoint3x4(V[i]);
        float dx = Mathf.Max(X0 - p.x, 0, p.x - X1), dz = Mathf.Max(Z0 - p.z, 0, p.z - Z1); float d = Mathf.Sqrt(dx * dx + dz * dz);
        foreach (var r in ROTS) d = Mathf.Min(d, Mathf.Max(0, Vector2.Distance(new Vector2(p.x, p.z), r) - 36f));   // rotatórias da borda (r 20 + 2 + calçada 5 + folga)
        float teto = BASE + d * TALUDE;
        if (p.y > teto) { maxDesce = Mathf.Max(maxDesce, p.y - teto); p.y = teto; V[i] = Wi.MultiplyPoint3x4(p); n++; }
    }
    m.vertices = V; m.RecalculateNormals(); m.RecalculateBounds(); m.RecalculateTangents();
    var arq = "Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/Chao_grama_cidade_rebaixado_" + System.DateTime.Now.ToString("HHmmss") + ".asset";
    AssetDatabase.CreateAsset(m, arq);
    mf.sharedMesh = m; var mc = go.GetComponent<MeshCollider>(); if (mc) mc.sharedMesh = m;
    AssetDatabase.SaveAssets(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(go.scene);
    return $"vértices rebaixados {n} de {V.Length}; maior descida {maxDesce:F1} m; original: {AssetDatabase.GetAssetPath(orig)}#{orig.name}";
} }
