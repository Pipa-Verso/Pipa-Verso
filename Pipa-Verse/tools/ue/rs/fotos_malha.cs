// [07/10/2026] Fotos de conferência da malha viária no Unity (FORA do Play; câmera temporária apagada no fim).
using UnityEngine; using UnityEditor; using UnityEngine.Rendering.Universal;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var pasta = "D:/Pipa Verse/Pipa-Verse/tools/malha/qa_unity/"; System.IO.Directory.CreateDirectory(pasta);
  var V = new (string n, Vector3 p, Vector3 rot, float orto)[] {
    ("r_casas", new Vector3(-168, 3, 2), new Vector3(8, 265, 0), 0), ("r_alto", new Vector3(-160, 25, -10), new Vector3(30, 300, 0), 0),
    ("r_vila", new Vector3(0, 20, 110), new Vector3(25, 180, 0), 0), ("r_parque", new Vector3(778, 3, 252), new Vector3(3, 180, 0), 0) };
  bool fog = RenderSettings.fog; RenderSettings.fog = false;
  var go = new GameObject("_foto_temp"); var cam = go.AddComponent<Camera>(); cam.farClipPlane = 3000; cam.nearClipPlane = 0.3f; var ucd = go.AddComponent<UniversalAdditionalCameraData>(); ucd.renderPostProcessing = true; ucd.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; ucd.antialiasingQuality = AntialiasingQuality.High;
  try {
    foreach (var v in V) {
      int W = 1600, H = 1000; var rt = new RenderTexture(W, H, 24) { antiAliasing = 4 }; cam.targetTexture = rt;
      cam.orthographic = v.orto > 0; if (cam.orthographic) { cam.orthographicSize = v.orto; } else cam.fieldOfView = 60;
      go.transform.position = v.p; go.transform.rotation = Quaternion.Euler(v.rot);
      var req = new UniversalRenderPipeline.SingleCameraRequest { destination = rt };
      if (UnityEngine.Rendering.RenderPipeline.SupportsRenderRequest(cam, req)) UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam, req); else cam.Render();
      var ant = RenderTexture.active; RenderTexture.active = rt; var tex = new Texture2D(W, H, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
      RenderTexture.active = ant; cam.targetTexture = null; System.IO.File.WriteAllBytes(pasta + v.n + ".png", tex.EncodeToPNG()); Object.DestroyImmediate(tex); rt.Release(); Object.DestroyImmediate(rt);
    }
  } finally { Object.DestroyImmediate(go); RenderSettings.fog = fog; }
  return "ok";
} }
