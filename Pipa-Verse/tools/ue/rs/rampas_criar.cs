using UnityEngine; using System.Collections.Generic;
// Rampas nas duas ruas que chegam na Laje Nova (o bairro ficou 0,25 m acima na montagem da cidade; o jogador e a bike
// só sobem 0,20 m). Cada rampa: faixas (asfalto / calçada) com topo inclinado da altura da rua até o chão da Laje Nova,
// lados e fundo fechados, MeshCollider, UV em metros. Borda do bairro achada por raio. Salva a cena.
public static class Script {
    const float COMP = 3.5f;
    static Material Mat(string parte) { foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) foreach (var m in r.sharedMaterials) if (m && m.name.ToLower().Contains(parte)) return m; return null; }
    // faixa: de 'ini' (na rua) andando 'dir' COMP metros até a borda; largura ao longo de 'lado' de a..b; alturas y0 (rua) → y1 (laje)
    static void Faixa(Transform pai, string nome, Vector3 ini, Vector3 dir, Vector3 lado, float a, float b, float y0, float y1, Material mat)
    {
        var p0 = ini + lado * a; var p1 = ini + lado * b; var p2 = p1 + dir * COMP; var p3 = p0 + dir * COMP;
        Vector3 T(Vector3 p, float y) => new Vector3(p.x, y, p.z);
        var v = new List<Vector3> { T(p0, y0), T(p1, y0), T(p2, y1), T(p3, y1), T(p0, 0f), T(p1, 0f), T(p2, 0f), T(p3, 0f) };
        int[][] faces = { new[] { 0, 3, 2, 1 }, new[] { 4, 5, 6, 7 }, new[] { 0, 1, 5, 4 }, new[] { 1, 2, 6, 5 }, new[] { 2, 3, 7, 6 }, new[] { 3, 0, 4, 7 } };
        var vs = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
        foreach (var f in faces) { int k = vs.Count; foreach (var i in f) { vs.Add(v[i]); uv.Add(new Vector2(v[i].x + v[i].y, v[i].z + v[i].y) * 0.25f); } tri.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 }); }
        var me = new Mesh { name = nome }; me.SetVertices(vs); me.SetUVs(0, uv); me.SetTriangles(tri, 0); me.RecalculateNormals(); me.RecalculateBounds();
        // normais para fora: se o topo apontar para baixo, inverte tudo
        if (Vector3.Dot(me.normals[0], Vector3.up) < 0) { for (int i = 0; i < tri.Count; i += 3) { (tri[i + 1], tri[i + 2]) = (tri[i + 2], tri[i + 1]); } me.SetTriangles(tri, 0); me.RecalculateNormals(); }
        var go = new GameObject(nome); go.transform.SetParent(pai, true); go.layer = pai.gameObject.layer;
        go.AddComponent<MeshFilter>().sharedMesh = me; go.AddComponent<MeshRenderer>().sharedMaterial = mat; go.AddComponent<MeshCollider>().sharedMesh = me;
        UnityEditor.AssetDatabase.CreateAsset(me, "Assets/PipaVerse/Cenas/ReeloCity/" + nome + ".asset");
    }
    // borda: anda de 'p' na direção 'dir' até o chão passar de 0,2 (primeiro ponto da Laje Nova)
    static Vector3 Borda(Vector3 p, Vector3 dir) { for (float d = 0; d < 10; d += 0.05f) { var q = p + dir * d; if (Physics.Raycast(q + Vector3.up * 20, Vector3.down, out var h, 40f) && h.point.y > 0.2f) return q; } return p; }
    public static string Run() {
        if (UnityEditor.EditorApplication.isPlaying) return "em Play: não mexer";
        var cidade = GameObject.Find("ReeloCityBairros").transform;
        var velho = cidade.Find("Rampas_LajeNova"); if (velho) Object.DestroyImmediate(velho.gameObject);
        var raiz = new GameObject("Rampas_LajeNova").transform; raiz.SetParent(cidade, false); raiz.gameObject.layer = GameObject.Find("Rua_Vila_Laje").layer;
        var asf = GameObject.Find("Rua_Vila_Laje").GetComponent<Renderer>().sharedMaterial; var calc = Mat("calcada") ?? asf;
        System.IO.Directory.CreateDirectory("Assets/PipaVerse/Cenas/ReeloCity");
        // SUL — Rua Vila–Laje: borda medida em x −60; rampa termina na borda e começa 3,5 m antes (para o sul)
        var bS = Borda(new Vector3(-60f, 0, 172f), Vector3.forward); var iniS = new Vector3(0, 0, bS.z - COMP);
        Faixa(raiz, "Rampa_LN_Sul_CalcadaO", iniS, Vector3.forward, Vector3.right, -66.9f, -64.9f, 0.14f, 0.25f, calc);
        Faixa(raiz, "Rampa_LN_Sul_Asfalto", iniS, Vector3.forward, Vector3.right, -64.9f, -55.4f, 0.002f, 0.25f, asf);
        Faixa(raiz, "Rampa_LN_Sul_CalcadaL", iniS, Vector3.forward, Vector3.right, -55.4f, -53.0f, 0.14f, 0.25f, calc);
        // LESTE — Rua Laje–Centro: borda medida em z 231; rampa vem de leste para oeste
        var bL = Borda(new Vector3(163f, 0, 231f), Vector3.left); var iniL = new Vector3(bL.x + COMP, 0, 0);
        Faixa(raiz, "Rampa_LN_Leste_Asfalto", iniL, Vector3.left, Vector3.forward, 226.5f, 236.0f, 0.01f, 0.25f, asf);
        UnityEditor.AssetDatabase.SaveAssets();
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(raiz.gameObject.scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(raiz.gameObject.scene);
        return $"rampas criadas: sul borda z {bS.z:F2} (de z {iniS.z:F2}), leste borda x {bL.x:F2} (de x {iniL.x:F2}); materiais {asf.name} / {calc.name}; cena salva";
    }
}
