using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Text; using System.Linq;
// Corrige as 4 BMX (viraram no assentar em modo de edição: NoChao usa zFrente/zTras, que só existem com o jogo rodando).
// Assenta pela posição real das rodas (Back Wheel / Front Wheel da própria bike): chão embaixo de cada uma, caimento, 2° de lado.
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "ABORTADO: em Play";
    Physics.SyncTransforms(); var sb = new StringBuilder();
    float Chao(Vector3 q, PipaVerse.Bicicleta b) { float y = float.MinValue;
        foreach (var h in Physics.RaycastAll(q + Vector3.up * 0.9f, Vector3.down, 2.2f, ~0, QueryTriggerInteraction.Ignore))
            if (h.collider.GetComponentInParent<PipaVerse.Bicicleta>() == null) y = Mathf.Max(y, h.point.y);
        return y; }
    foreach (var b in Object.FindObjectsByType<PipaVerse.Bicicleta>(FindObjectsSortMode.None)) {
        var t = b.transform; var f = t.forward; f.y = 0f; f.Normalize(); float yaw = PipaVerse.Tri.YawDe(f);
        var rodaT = t.Cast<Transform>().First(c => c.name.StartsWith("Back Wheel")); var rodaF = t.Cast<Transform>().First(c => c.name.StartsWith("Front Wheel"));
        float zT = rodaT.localPosition.z, zF = rodaF.localPosition.z, R = rodaT.localPosition.y;      // eixo das rodas (local) e raio
        var p = t.position; var rot0 = PipaVerse.Tri.Rot(yaw);
        float yT = Chao(p + rot0 * new Vector3(0, 0, zT), b), yF = Chao(p + rot0 * new Vector3(0, 0, zF), b);
        if (yT == float.MinValue) yT = yF; if (yF == float.MinValue) yF = yT;
        float k = -zT / (zF - zT); p.y = Mathf.Lerp(yT, yF, k);
        float ang = Mathf.Atan2(yF - yT, zF - zT) * Mathf.Rad2Deg;
        t.SetPositionAndRotation(p, Quaternion.AngleAxis(-ang, rot0 * Vector3.right) * rot0 * Quaternion.Euler(0f, 0f, 2f));
        EditorUtility.SetDirty(t);
        sb.AppendLine($"{b.name}: pos {p} rot {t.eulerAngles} caimento {ang:F1}° (rodas z {zT:F2}/{zF:F2}, raio {R:F3})");
    }
    var cena = EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena);
    return sb.ToString() + "cena salva";
} }
