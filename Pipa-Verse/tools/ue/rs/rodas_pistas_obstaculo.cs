// 17/10/2026 (pistas): moradores não atravessam as pistas de skate — NavMeshObstacle com recorte (parado) no tamanho de cada
// pista (32 × 22 m, 2 m de altura) em PF_pista_*; o NavMesh da cidade (05/10) não é refeito. Salva a cena.
using UnityEngine; using UnityEngine.AI; using UnityEditor; using UnityEditor.SceneManagement; using System.Text;
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "ABORTADO: Unity em Play";
    var sb = new StringBuilder(); var raiz = GameObject.Find("Lojas_Rodas");
    foreach (Transform pf in raiz.transform) {
        if (!pf.name.StartsWith("PF_pista_")) continue;
        var velho = pf.Find("Obstaculo_Moradores"); if (velho) Object.DestroyImmediate(velho.gameObject);
        var g = new GameObject("Obstaculo_Moradores"); g.transform.SetParent(pf, false); g.transform.localPosition = new Vector3(0f, 1f, 0f);
        var o = g.AddComponent<NavMeshObstacle>(); o.shape = NavMeshObstacleShape.Box; o.size = new Vector3(32.5f, 2f, 22.5f); o.carving = true; o.carveOnlyStationary = true;
        sb.AppendLine($"{pf.name}: obstáculo {o.size} em {g.transform.position}");
    }
    EditorSceneManager.MarkSceneDirty(raiz.scene); EditorSceneManager.SaveScene(raiz.scene);
    return sb.ToString();
} }
