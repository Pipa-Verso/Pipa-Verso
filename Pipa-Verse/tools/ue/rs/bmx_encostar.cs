using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Text; using System.Linq;
// Encosta o pneu no chão (2 mm de folga) medindo os vértices das rodas: nem enterrado, nem flutuando.
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "ABORTADO: em Play";
    Physics.SyncTransforms(); var sb = new StringBuilder();
    foreach (var b in Object.FindObjectsByType<PipaVerse.Bicicleta>(FindObjectsSortMode.None)) {
        float folga = 99f;
        foreach (var r in b.GetComponentsInChildren<Renderer>().Where(r => r.name.Contains("Wheel"))) {
            var M = r.transform.localToWorldMatrix; float minY = 99f; Vector3 pt = Vector3.zero;
            foreach (var v in r.GetComponent<MeshFilter>().sharedMesh.vertices) { var w = M.MultiplyPoint3x4(v); if (w.y < minY) { minY = w.y; pt = w; } }
            float chao = float.MinValue; foreach (var h in Physics.RaycastAll(pt + Vector3.up * 0.5f, Vector3.down, 1.5f, ~0, QueryTriggerInteraction.Ignore)) if (h.collider.GetComponentInParent<PipaVerse.Bicicleta>() == null) chao = Mathf.Max(chao, h.point.y);
            folga = Mathf.Min(folga, minY - chao);
        }
        b.transform.position -= Vector3.up * (folga - 0.002f); EditorUtility.SetDirty(b.transform);
        sb.AppendLine($"{b.name}: folga {folga * 100f:F1} cm → 0,2 cm (desceu {(folga - 0.002f) * 100f:F1} cm)");
    }
    var cena = EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena);
    return sb.ToString() + "cena salva";
} }
