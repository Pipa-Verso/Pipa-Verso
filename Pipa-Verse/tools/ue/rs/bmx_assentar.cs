using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Text; using System.Linq;
// Assenta as BMX estacionadas no chão real (Bicicleta.Estacionar novo, 08/10) e mede a roda mais baixa x chão antes/depois.
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "ABORTADO: em Play";
    Physics.SyncTransforms(); var sb = new StringBuilder();
    float Folga(PipaVerse.Bicicleta b) {      // menor (malha da roda - chão embaixo dela), em cm; − = enterrada
        float pior = 99f;
        foreach (var r in b.GetComponentsInChildren<Renderer>().Where(r => r.name.Contains("Wheel"))) {
            var c = r.bounds.center; float chao = float.MinValue;
            foreach (var h in Physics.RaycastAll(c + Vector3.up * 1f, Vector3.down, 2.5f, ~0, QueryTriggerInteraction.Ignore))
                if (h.collider.GetComponentInParent<PipaVerse.Bicicleta>() == null) chao = Mathf.Max(chao, h.point.y);
            if (chao > float.MinValue) pior = Mathf.Min(pior, (r.bounds.min.y - chao) * 100f);
        }
        return pior;
    }
    foreach (var b in Object.FindObjectsByType<PipaVerse.Bicicleta>(FindObjectsSortMode.None)) {
        float antes = Folga(b); var y0 = b.transform.position.y;
        var f = b.transform.forward; f.y = 0f; b.Estacionar(b.transform.position, PipaVerse.Tri.YawDe(f.normalized)); Physics.SyncTransforms();
        sb.AppendLine($"{b.name}: y {y0:F3} → {b.transform.position.y:F3}; roda x chão {antes:F1} cm → {Folga(b):F1} cm");
        EditorUtility.SetDirty(b.transform);
    }
    var cena = EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena);
    return sb.ToString() + "cena salva";
} }
