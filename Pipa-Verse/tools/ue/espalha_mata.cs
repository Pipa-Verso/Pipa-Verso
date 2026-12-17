string P = "Assets/BluBlu Games/Low Poly Forest Mini Pack/Prefabs/"; string D = "Assets/PipaVerse/Cenario/MataEncosta/";
var casca = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(D + "mata_casca.mat");
var fa = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(D + "mata_folha_A.mat");
var fb = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(D + "mata_folha_B.mat");
foreach (var n in new[] { "MataTeste", "MataEncosta" }) { var v = UnityEngine.GameObject.Find(n); if (v) UnityEngine.Object.DestroyImmediate(v); }
var raiz = new UnityEngine.GameObject("MataEncosta"); raiz.isStatic = true;
var chao = UnityEngine.GameObject.Find("ChaoIrregular");
var cols = new System.Collections.Generic.HashSet<UnityEngine.Collider>(chao.GetComponentsInChildren<UnityEngine.Collider>(true));
(string pf, float peso, float e0, float e1)[] tipos = { ("SM_Tree_Green", 25, 0.9f, 1.5f), ("SM_Tree_Color", 25, 0.9f, 1.5f), ("SM_Tree_Color_2", 20, 0.9f, 1.4f), ("SM_Bush_01", 15, 0.8f, 1.6f), ("SM_FoliageBush_01", 15, 0.8f, 1.6f) };
var pfs = new UnityEngine.GameObject[tipos.Length]; float total = 0; for (int i = 0; i < tipos.Length; i++) { pfs[i] = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(P + tipos[i].pf + ".prefab"); total += tipos[i].peso; }
var rnd = new System.Random(1461); float R() => (float)rnd.NextDouble();
int n0 = 0; var cont = new int[tipos.Length];
for (float x = -170f; x <= 170f; x += 4.5f)
    for (float z = -240f; z <= -112f; z += 4.5f)
    {
        var p = new UnityEngine.Vector3(x + (R() - 0.5f) * 3.8f, 300f, z + (R() - 0.5f) * 3.8f);
        float y = -999f; foreach (var h in UnityEngine.Physics.RaycastAll(p, UnityEngine.Vector3.down, 600f)) if (cols.Contains(h.collider) && h.point.y > y) y = h.point.y;
        if (y < -900f) continue;
        // nada encostado na cidade: algum colisor que não é terreno logo ao redor -> pula
        bool perto = false; foreach (var c in UnityEngine.Physics.OverlapSphere(new UnityEngine.Vector3(p.x, y + 2f, p.z), 2.5f)) if (!cols.Contains(c) && !c.name.StartsWith("Cuboid_12")) { perto = true; break; }
        if (perto) continue;
        float sorteio = R() * total; int t = 0; while (sorteio > tipos[t].peso) { sorteio -= tipos[t].peso; t++; }
        var go = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(pfs[t]); go.transform.SetParent(raiz.transform);
        go.transform.position = new UnityEngine.Vector3(p.x, y - 0.15f, p.z);
        go.transform.rotation = UnityEngine.Quaternion.Euler(0, R() * 360f, 0);
        go.transform.localScale *= UnityEngine.Mathf.Lerp(tipos[t].e0, tipos[t].e1, R());
        foreach (var r in go.GetComponentsInChildren<UnityEngine.Renderer>(true))
        {
            var ms = r.sharedMaterials;
            for (int k = 0; k < ms.Length; k++) { string nm = ms[k] ? ms[k].name : ""; if (nm.Contains("Bark")) ms[k] = casca; else if (nm.Contains("Leaves_A") || nm.Contains("Bush")) ms[k] = (R() < 0.5f ? fa : fb); else if (nm.Contains("Leaves_B") || nm.Contains("Willow")) ms[k] = fb; }
            r.sharedMaterials = ms;
        }
        foreach (var c in go.GetComponentsInChildren<UnityEngine.Collider>(true)) UnityEngine.Object.DestroyImmediate(c);   // fundo do mapa: sem colisão (leve)
        UnityEditor.GameObjectUtility.SetStaticEditorFlags(go, UnityEditor.StaticEditorFlags.BatchingStatic | UnityEditor.StaticEditorFlags.OccludeeStatic);
        n0++; cont[t]++;
    }
var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(cena); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(cena);
var s = "plantas=" + n0 + " :"; for (int i = 0; i < tipos.Length; i++) s += " " + tipos[i].pf + "=" + cont[i]; return s;
