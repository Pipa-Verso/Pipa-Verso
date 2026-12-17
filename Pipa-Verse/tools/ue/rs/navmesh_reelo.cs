// [Reelo City, 05/10/2026] Refaz o NavMesh dos moradores com a geometria do mapa novo, so na area da Vila (+ arredores), onde os NPCs vivem.
// Mesmas regras de MontarTudo.AssarNavMesh (colisores fisicos, MascaraCenario, voxel 0,12, height mesh), mas por Volume.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement;
public static class Script {
    public static string Run() {
        if (EditorApplication.isPlaying) return "ERRO: em Play";
        var t0 = System.Diagnostics.Stopwatch.StartNew();
        var go = GameObject.Find("Navegacao"); var surf = go.GetComponent<Unity.AI.Navigation.NavMeshSurface>();
        surf.collectObjects = Unity.AI.Navigation.CollectObjects.Volume;
        surf.center = new Vector3(0f, 40f, -60f); surf.size = new Vector3(400f, 140f, 440f);
        surf.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
        surf.layerMask = PipaVerse.Tri.MascaraCenario;
        var mor = GameObject.Find("Moradores"); if (mor != null) mor.SetActive(false);
        Physics.SyncTransforms();
        surf.BuildNavMesh();
        if (mor != null) mor.SetActive(true);
        string navPath = "Assets/PipaVerse/Cenas/NavMesh_ReeloCity_Novo.asset"; if (AssetDatabase.LoadAssetAtPath<Object>(navPath) != null) AssetDatabase.DeleteAsset(navPath);
        AssetDatabase.CreateAsset(surf.navMeshData, navPath);
        var tri = UnityEngine.AI.NavMesh.CalculateTriangulation();
        EditorUtility.SetDirty(surf); EditorSceneManager.MarkSceneDirty(go.scene); EditorSceneManager.SaveScene(go.scene);
        return $"navmesh: {tri.vertices.Length} vertices, {tri.indices.Length / 3} tris ({t0.Elapsed.TotalSeconds:F0}s); cena salva";
    }
}
