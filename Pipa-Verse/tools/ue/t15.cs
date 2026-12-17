string F(string nome, float near, float far, bool post) {
  var go = new UnityEngine.GameObject("CamFoto"); var cam = go.AddComponent<UnityEngine.Camera>();
  cam.transform.position = new UnityEngine.Vector3(0, 1.5f, 95); cam.transform.LookAt(new UnityEngine.Vector3(0, 0, 105)); cam.fieldOfView = 55; cam.nearClipPlane = near; cam.farClipPlane = far;
  var ad = go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); ad.renderPostProcessing = post;
  var rt = new UnityEngine.RenderTexture(640, 400, 24); cam.targetTexture = rt; var prev = UnityEngine.RenderTexture.active;
  cam.Render(); UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(640, 400, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0, 0, 640, 400), 0, 0); tex.Apply();
  System.IO.File.WriteAllBytes("C:/Users/BREDA/Documents/Pipa Verse/production/qa/" + nome + ".png", tex.EncodeToPNG());
  UnityEngine.RenderTexture.active = prev; cam.targetTexture = null; rt.Release(); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(go); return nome;
}
F("X_near03", 0.3f, 1000f, true); F("X_nopost", 0.03f, 400f, false); F("X_near03_nopost", 0.3f, 1000f, false);
return "ok";
