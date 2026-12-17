// 03/11/2026: fotos do céu em Play — para cada hora em foto_ceu.txt ("nome;hora;modo" modo = astro | alto | rua) a câmera fica na
// cabeça do jogador e olha para o sol/lua (astro), para o alto a 55° (alto) ou para a rua com o céu (rua).
using UnityEngine; using System.IO; using System.Text; using System.Globalization;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "ERRO: fora do Play";
  var ci = CultureInfo.InvariantCulture; var sb = new StringBuilder();
  var dir = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/build-otimizada-2026-11-03/"; Directory.CreateDirectory(dir);
  var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var main = Camera.main;
  var sol = RenderSettings.sun;
  foreach (var l in File.ReadAllLines("D:/Pipa Verse/Pipa-Verse/tools/ue/rs/foto_ceu.txt")) {
    var a = l.Split(';'); if (a.Length < 3) continue;
    PipaVerse.CicloDiaNoite.DefinirHora(float.Parse(a[1], ci));
    var olho = j.transform.position + Vector3.up * 1.6f;
    var astro = sol != null ? -sol.transform.forward : Vector3.up;
    var olhar = a[2] == "astro" ? astro : a[2] == "alto" ? Quaternion.AngleAxis(-55f, main.transform.right) * Vector3.ProjectOnPlane(main.transform.forward, Vector3.up).normalized
              : Quaternion.AngleAxis(-12f, main.transform.right) * Vector3.ProjectOnPlane(main.transform.forward, Vector3.up).normalized;
    var go = new GameObject("_foto_ceu_tmp"); var cam = go.AddComponent<Camera>();
    go.transform.position = olho; go.transform.rotation = Quaternion.LookRotation(olhar, Vector3.up);
    cam.fieldOfView = a[2] == "astro" ? 35f : 60f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 3000f; cam.cullingMask = main.cullingMask & ~(1 << 9); cam.clearFlags = CameraClearFlags.Skybox;
    var uc = UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam); uc.renderPostProcessing = true;
    int W = 1280, H = 720; var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 2 }; cam.targetTexture = rt; cam.Render();
    RenderTexture.active = rt; var tx = new Texture2D(W, H, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, W, H), 0, 0); tx.Apply(); RenderTexture.active = null;
    File.WriteAllBytes(dir + a[0] + ".png", tx.EncodeToPNG()); cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tx); Object.DestroyImmediate(go);
    sb.AppendLine($"{a[0]}: hora {a[1]}, astro elev {Mathf.Asin(astro.y) * Mathf.Rad2Deg:F0}°, céu '{(RenderSettings.skybox != null ? RenderSettings.skybox.shader.name : "-")}', noite {Shader.GetGlobalFloat("_PV_Noite"):F2}");
  }
  PipaVerse.CicloDiaNoite.DefinirHora(9f);
  return sb.ToString();
} }
