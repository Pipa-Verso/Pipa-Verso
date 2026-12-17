using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq;
public static class Script {
    public static string Run() {
        if (EditorApplication.isPlaying) return "ERRO: em Play";
        var sb = new System.Text.StringBuilder();
        foreach (var t in GameObject.Find("ReeloCityBairros").GetComponentsInChildren<Transform>(true).Where(x => x.name == "Lago_agua" || x.name == "Riacho_agua")) {
            var f = GameObjectUtility.GetStaticEditorFlags(t.gameObject); GameObjectUtility.SetStaticEditorFlags(t.gameObject, f & ~StaticEditorFlags.BatchingStatic);
            sb.Append($"{t.name}: batching tirado (antes {f}); mesh legivel={t.GetComponent<MeshFilter>().sharedMesh.isReadable}; ");
        }
        var cena = GameObject.Find("ReeloCityBairros").scene; EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena);
        return sb + "cena salva";
    }
}
