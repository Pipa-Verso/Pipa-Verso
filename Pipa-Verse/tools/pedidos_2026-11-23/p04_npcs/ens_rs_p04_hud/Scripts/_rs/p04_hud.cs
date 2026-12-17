// 25/11/2026 (P04 final2): esconde/mostra o HUD para as fotos de perto. esconder = "esconder" | "mostrar". Desligar Canvas.enabled não bastou (a foto
// das 16:16 saiu com HUD e balão: algo religa o Canvas a cada quadro); agora o Canvas em sobreposição passa a "mundo", longe da câmera, e volta.
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { const string ARG = "esconder";
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    int n = 0;
    if (ARG == "esconder") {
      foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) {
        if (!c.isRootCanvas || c.renderMode != RenderMode.ScreenSpaceOverlay) continue;
        SessionState.SetBool("p04_hud_" + c.GetInstanceID(), true); c.renderMode = RenderMode.WorldSpace;
        c.transform.position = new Vector3(0f, -5000f, 0f); n++; }
      return $"HUD escondido ({n} Canvas)"; }
    foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
      if (SessionState.GetBool("p04_hud_" + c.GetInstanceID(), false)) { c.renderMode = RenderMode.ScreenSpaceOverlay; SessionState.EraseBool("p04_hud_" + c.GetInstanceID()); n++; }
    return $"HUD de volta ({n} Canvas)";
  }
}
