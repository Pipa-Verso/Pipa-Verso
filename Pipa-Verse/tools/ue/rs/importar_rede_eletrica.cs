// [19/10/2026] Rede elétrica (aprovada no Blender: cenarios/Mapa Relo City/Rede Eletrica/Rede_Eletrica.blend) -> cena.
// ReeloCityBairros/RedeEletrica/{RE_Postes, RE_Fiacao, RE_Ramais, RE_Linha_Transmissao, RE_Subestacao}: prefab .glb girado 180° em Y
// (glTF + glTFast trocam x e z de sinal), static. Colisores: cápsula em cada poste; MeshCollider nas torres, muro, casa,
// trafos e pátio da subestação. "LuzLED" = ponto da luminária (o CicloDiaNoite acende uma lâmpada em cada).
// Desfazer: apagar ReeloCityBairros/RedeEletrica (backup da cena: Backups/cena_antes_rede_eletrica_1910).
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement;
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    const string A = "Assets/PipaVerse/Cenario/RedeEletrica/";
    var cidade = GameObject.Find("ReeloCityBairros");
    var velho = cidade.transform.Find("RedeEletrica"); if (velho) Object.DestroyImmediate(velho.gameObject);
    var raiz = new GameObject("RedeEletrica"); raiz.transform.SetParent(cidade.transform, false);
    var s = new System.Text.StringBuilder(); int luzes = 0, caps = 0, mcs = 0;
    foreach (var n in new[] { "RE_Postes", "RE_Fiacao", "RE_Ramais", "RE_Linha_Transmissao", "RE_Subestacao" }) {
        AssetDatabase.ImportAsset(A + n + ".glb", ImportAssetOptions.ForceUpdate);
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>(A + n + ".glb");
        if (!pf) { s.Append($"{n}: NÃO importou; "); continue; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, raiz.transform);
        go.name = n; go.transform.localPosition = Vector3.zero; go.transform.localRotation = Quaternion.Euler(0, 180, 0); go.transform.localScale = Vector3.one;
        foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = true;
        int filhos = go.transform.childCount;
        if (n == "RE_Postes") {
            foreach (Transform p in go.transform) {
                var c = p.gameObject.AddComponent<CapsuleCollider>(); c.radius = 0.2f; c.height = 9.3f; c.center = new Vector3(0, 4.65f, 0); caps++;
                var mf = p.GetComponentInChildren<MeshFilter>(); var nm = mf ? mf.sharedMesh.name : "";
                bool canteiro = nm.Contains("canteiro");
                foreach (var lado in canteiro ? new[] { 1f, -1f } : new[] { 1f }) {
                    var l = new GameObject("LuzLED").transform; l.SetParent(p, false); l.localPosition = new Vector3(0, 8.5f, -2.99f * lado); luzes++;
                }
            }
        }
        if (n == "RE_Linha_Transmissao" || n == "RE_Subestacao") {
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>()) {
                var nm = mf.transform.name;
                if (nm.StartsWith("Cabos") || nm.StartsWith("Esferas") || nm.Contains("Setor") || nm.Contains("Iluminacao")) continue;
                var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; mcs++;
            }
        }
        var b = new Bounds(); bool tem = false;
        foreach (var r in go.GetComponentsInChildren<Renderer>()) { if (!tem) { b = r.bounds; tem = true; } else b.Encapsulate(r.bounds); }
        s.Append($"{n}: {filhos} objetos, caixa {b.min.ToString("F0")}..{b.max.ToString("F0")}; ");
    }
    EditorSceneManager.MarkSceneDirty(cidade.scene); EditorSceneManager.SaveScene(cidade.scene);
    return s + $" cápsulas {caps}, MeshColliders {mcs}, LuzLED {luzes}; cena salva";
} }
