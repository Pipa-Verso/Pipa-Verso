// [Arena Reelo, 05/10/2026] Estatua do Digo (Meshy GLB) com 25 m de altura ATRAS da Plataforma_Fundo (no chao, z 135, entre os canteiros e a Entrada Norte), de frente para o campo (sul).
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq;
public static class Script {
    const string GLB = "Assets/PipaVerse/Cenario/ReeloCity/Estatuas/EstatuaDigo.glb";
    public static string Run() {
        if (EditorApplication.isPlaying) return "ERRO: em Play";
        var modelo = AssetDatabase.LoadAssetAtPath<GameObject>(GLB); if (modelo == null) return "ERRO: glb nao importado";
        var arena = GameObject.Find("ReeloCityBairros/Bairro_Arena"); var plat = arena.GetComponentsInChildren<Transform>(true).First(t => t.name == "Plataforma_Fundo");
        var rs = plat.GetComponentsInChildren<Renderer>(true); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        var velho = arena.transform.Find("Estatua_Digo"); if (velho != null) Object.DestroyImmediate(velho.gameObject);
        Physics.SyncTransforms();
        var c = new Vector3(b.center.x, 40f, 135f);
        float topo = Physics.Raycast(c, Vector3.down, out var h, 60f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore) ? h.point.y : b.max.y;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(modelo); go.name = "Estatua_Digo"; go.transform.SetParent(arena.transform, true);
        go.transform.rotation = Quaternion.Euler(0f, 180f, 0f); go.transform.localScale = Vector3.one;
        var mb = go.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((x, y) => { x.Encapsulate(y); return x; });
        float esc = 25f / mb.size.y; go.transform.localScale = Vector3.one * esc;
        mb = go.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((x, y) => { x.Encapsulate(y); return x; });
        go.transform.position += new Vector3(c.x - mb.center.x, topo - mb.min.y, c.z - mb.center.z);
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>()) { var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.cookingOptions &= ~MeshColliderCookingOptions.UseFastMidphase; mc.sharedMesh = mf.sharedMesh; }
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.OccludeeStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.ReflectionProbeStatic);
        foreach (Transform t in go.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.OccludeeStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.ReflectionProbeStatic);
        mb = go.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((x, y) => { x.Encapsulate(y); return x; });
        EditorSceneManager.MarkSceneDirty(go.scene); EditorSceneManager.SaveScene(go.scene);
        return $"plataforma min={b.min:F1} max={b.max:F1} topo={topo:F2}; estatua escala {esc:F2} min={mb.min:F1} max={mb.max:F1}; cena salva";
    }
}
