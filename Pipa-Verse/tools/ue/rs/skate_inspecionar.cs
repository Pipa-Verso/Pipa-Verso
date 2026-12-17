// 14/10/2026: inspeciona o prefab SkateBoard_01 (Skateboard Animated, SR Studios): hierarquia, malhas, tamanho e rodas.
using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "em Play: não mexo";
    var pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/SkateBoard/Prefabs/SkateBoard_01.prefab");
    if (pf == null) return "prefab não achado";
    var go = (GameObject)PrefabUtility.InstantiatePrefab(pf);
    var sb = new System.Text.StringBuilder();
    var b = new Bounds(go.transform.position, Vector3.zero); bool first = true;
    foreach (var r in go.GetComponentsInChildren<Renderer>()) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); sb.AppendLine($"renderer {r.GetType().Name} {r.name} bounds c={r.bounds.center:F3} s={r.bounds.size:F3} mat={r.sharedMaterial?.name} shader={r.sharedMaterial?.shader?.name}"); }
    sb.AppendLine($"TOTAL bounds c={b.center:F3} s={b.size:F3}");
    foreach (var t in go.GetComponentsInChildren<Transform>()) {
        string comps = ""; foreach (var c in t.GetComponents<Component>()) if (!(c is Transform)) comps += c.GetType().Name + " ";
        sb.AppendLine($"{new string(' ', Nivel(t, go.transform) * 2)}{t.name} pos={t.position:F3} locEuler={t.localEulerAngles:F0} scale={t.lossyScale:F3} [{comps}]");
    }
    var smr = go.GetComponentInChildren<SkinnedMeshRenderer>();
    if (smr != null) { sb.AppendLine($"skinned bones={smr.bones.Length} root={smr.rootBone?.name} mesh verts={smr.sharedMesh.vertexCount} sub={smr.sharedMesh.subMeshCount}"); }
    Object.DestroyImmediate(go);
    return sb.ToString();
}
static int Nivel(Transform t, Transform raiz) { int n = 0; while (t != raiz && t != null) { n++; t = t.parent; } return n; } }
