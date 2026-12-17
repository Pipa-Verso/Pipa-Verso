// 03/11/2026: fotos em Play de posições fixas. Pedido em foto_pos.txt: "nome;olhoX;olhoY;olhoZ;alvoX;alvoY;alvoZ;fov;hora(-1 = não muda)"
using UnityEngine; using System.IO; using System.Text; using System.Globalization;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "ERRO: fora do Play";
  var ci = CultureInfo.InvariantCulture; var sb = new StringBuilder();
  var dir = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/build-otimizada-2026-11-03/"; Directory.CreateDirectory(dir);
  var main = Camera.main;
  foreach (var l in File.ReadAllLines("D:/Pipa Verse/Pipa-Verse/tools/ue/rs/foto_pos.txt")) {
    var a = l.Split(';'); if (a.Length < 9 || l.StartsWith("#")) continue;
    float F(int i) => float.Parse(a[i], ci);
    if (F(8) >= 0f) PipaVerse.CicloDiaNoite.DefinirHora(F(8));
    var olho = new Vector3(F(1), F(2), F(3)); var alvo = new Vector3(F(4), F(5), F(6));
    var go = new GameObject("_foto_pos_tmp"); var cam = go.AddComponent<Camera>();
    go.transform.position = olho; go.transform.rotation = Quaternion.LookRotation(alvo - olho, Vector3.up);
    cam.fieldOfView = F(7); cam.nearClipPlane = 0.05f; cam.farClipPlane = 3000f;
    if (main != null) { cam.cullingMask = main.cullingMask; cam.clearFlags = main.clearFlags; }
    var uc = UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam); uc.renderPostProcessing = true;
    int W = 1280, H = 720; var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; cam.targetTexture = rt; cam.Render();
    RenderTexture.active = rt; var tx = new Texture2D(W, H, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, W, H), 0, 0); tx.Apply(); RenderTexture.active = null;
    File.WriteAllBytes(dir + a[0] + ".png", tx.EncodeToPNG()); cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tx); Object.DestroyImmediate(go);
    sb.AppendLine(a[0] + " ok");
  }
  return sb.ToString();
} }
