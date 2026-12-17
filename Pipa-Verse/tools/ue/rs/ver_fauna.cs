using UnityEngine; using UnityEditor;
public static class Script {
    public static string Run() {
        string alvo = System.IO.File.ReadAllText("C:/Users/USURIO~2/AppData/Local/Temp/alvo_fauna.txt").Trim();
        var partes = alvo.Split('|'); var g = GameObject.Find(partes[0]); if (g == null) return "nao achei " + partes[0];
        Vector3 c = Vector3.zero; int n = 0; foreach (Transform t in g.GetComponentsInChildren<Transform>()) { if (t.GetComponent<Renderer>()) { c += t.position; n++; } }
        if (n > 0) c /= n; else c = g.transform.position;
        var sv = SceneView.lastActiveSceneView ?? EditorWindow.GetWindow<SceneView>(); sv.Focus();
        var dir = new Vector3(float.Parse(partes[2], System.Globalization.CultureInfo.InvariantCulture), float.Parse(partes[3], System.Globalization.CultureInfo.InvariantCulture), 1f);
        sv.LookAt(c, Quaternion.LookRotation(dir), float.Parse(partes[1], System.Globalization.CultureInfo.InvariantCulture), false, true); sv.Repaint();
        return $"{partes[0]} centro {c:F1} ({n} bichos)";
    }
}
