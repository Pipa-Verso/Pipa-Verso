// Modo edição: aponta a Scene view para o campinho, de cima (ortográfica), para a foto de tela. Sem câmera nova.
using UnityEngine; using UnityEditor;
public static class Script {
  public static string Run(){
    if (EditorApplication.isPlayingOrWillChangePlaymode) return "em Play: nada feito";
    var sv = SceneView.lastActiveSceneView ?? (SceneView.sceneViews.Count > 0 ? (SceneView)SceneView.sceneViews[0] : null);
    if (sv == null) return "sem Scene view";
    sv.orthographic = true; sv.isRotationLocked = false;
    sv.LookAt(new Vector3(37f, 3.04f, 7.93f), Quaternion.Euler(90f, 90f, 0f), 18f, true, true);
    sv.drawGizmos = false; sv.sceneViewState.alwaysRefresh = true;
    sv.Show(); sv.Focus(); sv.Repaint();
    var p = sv.position; return $"sceneview {p.x},{p.y},{p.width},{p.height}";
  }
}
