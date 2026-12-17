// [07/10/2026] Corrige z-fighting achado na auditoria: no par, se um é da MalhaViaria o outro desce 2 cm; senão o de menor área
// (o detalhe por cima: faixa, piso de pátio, passeio) sobe 1 cm. Cada objeto só é mexido uma vez. Desfazer: zfight_desfazer.json.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    Physics.SyncTransforms(); var mov = new Dictionary<Transform, float>(); var cont = new Dictionary<(Transform, Transform), int>();
    for (float x = -240; x <= 1030; x += 2f) for (float y = -160; y <= 590; y += 2f) {
        var hs = Physics.RaycastAll(new Vector3(x, 200, y), Vector3.down, 400f, ~0, QueryTriggerInteraction.Ignore); if (hs.Length < 2) continue;
        System.Array.Sort(hs, (a, b) => a.distance.CompareTo(b.distance));
        for (int i = 0; i + 1 < hs.Length && i < 3; i++) { var a = hs[i]; var b = hs[i + 1];
            if (a.collider == b.collider || Mathf.Abs(a.distance - b.distance) > 0.015f || Vector3.Dot(a.normal, b.normal) < 0.95f) continue;
            var k = (a.collider.transform, b.collider.transform); cont[k] = cont.TryGetValue(k, out var c) ? c + 1 : 1; } }
    float Area(Transform t) { var r = t.GetComponent<Renderer>(); return r ? r.bounds.size.x * r.bounds.size.z : 1e9f; }
    bool Viaria(Transform t) => t.parent && t.parent.name == "MalhaViaria";
    foreach (var kv in cont.Where(c => c.Value >= 2)) {
        var (a, b) = kv.Key;
        if (Viaria(a) && Viaria(b)) continue;
        if (Viaria(a) || Viaria(b)) { var o = Viaria(a) ? b : a; if (!mov.ContainsKey(o)) mov[o] = -0.02f; continue; }
        var menor = Area(a) <= Area(b) ? a : b; if (!mov.ContainsKey(menor) && !mov.ContainsKey(menor == a ? b : a)) mov[menor] = 0.01f;
    }
    var d = new JObject();
    foreach (var kv in mov) { Undo.RecordObject(kv.Key, "zfight"); kv.Key.position += Vector3.up * kv.Value; d[Cam(kv.Key)] = kv.Value; }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/malha/unity/zfight_desfazer.json", d.ToString());
    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    return $"pares {cont.Count}; objetos mexidos {mov.Count} (descidos {mov.Count(m => m.Value < 0)}, subidos {mov.Count(m => m.Value > 0)})";
}
static string Cam(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
}
