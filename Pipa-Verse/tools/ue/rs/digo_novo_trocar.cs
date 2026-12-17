// Troca o modelo do Digo na cena ReeloCity pelo Digo novo (11/10/2026): tira a instância do digo2 de dentro do objeto
// "Digo" (desativa e guarda em "Digo_antigo_desligado", não apaga), põe a instância do digo_novo.glb, os 13 clipes
// aprovados e o meta. Personagem.semAjusteBracos = true (as poses de braço já foram medidas no Blender).
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using System.Collections.Generic; using System.Linq;
public static class Script {
    public static string Run() {
        if (EditorApplication.isPlaying) return "ERRO: em Play";
        const string GLB = "Assets/PipaVerse/Personagens/digo_novo/digo_novo.glb";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GLB);
        if (prefab == null) return "ERRO: glb não importado";
        var digo = GameObject.Find("Moradores/Digo") ?? GameObject.Find("Digo");
        if (digo == null) return "ERRO: Digo não achado";
        var p = digo.GetComponent<PipaVerse.Personagem>();
        var log = new List<string>();
        foreach (Transform ch in digo.transform.Cast<Transform>().ToList()) {
            if (ch.name.StartsWith("digo_novo")) { Object.DestroyImmediate(ch.gameObject); continue; }
            ch.gameObject.SetActive(false); ch.name = "Digo_antigo_desligado_" + ch.name;
            log.Add("desligado " + ch.name);
        }
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        inst.transform.SetParent(digo.transform, false); inst.transform.localPosition = Vector3.zero; inst.transform.localRotation = Quaternion.identity;
        inst.name = "digo_novo";
        foreach (var r in inst.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; r.receiveShadows = true; if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = false; }
        var clips = AssetDatabase.LoadAllAssetsAtPath(GLB).OfType<AnimationClip>().ToArray();
        p.clipes = clips; p.animacaoInicial = "idle_peso"; p.semAjusteBracos = true;
        p.metaJson = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/PipaVerse/Personagens/digo_novo/digo_novo.json");
        EditorUtility.SetDirty(p);
        EditorSceneManager.MarkSceneDirty(digo.scene); EditorSceneManager.SaveScene(digo.scene);
        var an = inst.GetComponentInChildren<Animator>(true);
        return $"ok: clipes [{string.Join(",", clips.Select(c => c.name + ":" + c.length.ToString("0.00")))}] animator={(an != null ? an.gameObject.name : "nenhum")} " + string.Join("; ", log);
    }
}
