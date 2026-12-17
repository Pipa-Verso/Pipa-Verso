using UnityEngine; using UnityEditor; using System.Linq;
public static class Script {
    public static string Run() {
        var partes = System.IO.File.ReadAllText("C:/Users/USURIO~2/AppData/Local/Temp/alvo_fauna.txt").Trim().Split('|');
        var g = GameObject.Find(partes[0]); var r = g.GetComponentsInChildren<Renderer>().OrderBy(x => x.transform.position.y).Skip(int.Parse(partes[4])).First();
        var sv = SceneView.lastActiveSceneView ?? EditorWindow.GetWindow<SceneView>(); sv.Focus();
        var dir = new Vector3(float.Parse(partes[2], System.Globalization.CultureInfo.InvariantCulture), float.Parse(partes[3], System.Globalization.CultureInfo.InvariantCulture), 1f);
        sv.LookAt(r.bounds.center, Quaternion.LookRotation(dir), float.Parse(partes[1], System.Globalization.CultureInfo.InvariantCulture), false, true); sv.Repaint();
        return $"{r.name} em {r.bounds.center:F2} tamanho {r.bounds.size:F2}";
    }
}
