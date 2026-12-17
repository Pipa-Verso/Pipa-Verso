using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
    var sb = new System.Text.StringBuilder();
    var pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/SimpleBikeControl/Prefabs/BikeTest.prefab");
    void Dump(Transform t, int d) {
        var comps = string.Join(",", System.Array.ConvertAll(t.GetComponents<Component>(), c => c.GetType().Name));
        var r = t.GetComponent<Renderer>();
        sb.AppendLine($"{new string(' ', d * 2)}{t.name} lp={t.localPosition:F3} le={t.localEulerAngles:F0} ls={t.localScale:F2} [{comps}]" + (r != null ? $" b={r.bounds.size:F2}" : ""));
        foreach (Transform c in t) Dump(c, d + 1);
    }
    Dump(pf.transform, 0);
    return sb.ToString();
} }
