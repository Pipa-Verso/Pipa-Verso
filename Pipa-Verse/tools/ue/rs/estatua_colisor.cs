using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement;
public static class Script {
    public static string Run() {
        if (EditorApplication.isPlaying) return "ERRO: em Play";
        var e = GameObject.Find("ReeloCityBairros/Bairro_Arena/Estatua_Digo"); var sb = new System.Text.StringBuilder();
        foreach (var mc in e.GetComponentsInChildren<MeshCollider>()) { mc.cookingOptions &= ~MeshColliderCookingOptions.UseFastMidphase; sb.Append($"{mc.name} tris={mc.sharedMesh.triangles.Length / 3} opcoes={mc.cookingOptions}; "); }
        EditorSceneManager.MarkSceneDirty(e.scene); EditorSceneManager.SaveScene(e.scene); return sb + " cena salva";
    }
}
