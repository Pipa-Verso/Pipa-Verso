// Pedido 11/12 item 9 (guia nova): fotos em MODO DE EDIÇÃO (fora do Play), câmera temporária destruída no fim de cada foto.
// Lista guia_nova/fotos_editor.txt (nome;olho x;y;z;alvo x;y;z;fov) -> production/qa/evidence/pedido-2026-12-11/guia_nova/editor_<nome>.png
using UnityEngine; using UnityEditor; using System.IO; using System.Linq; using System.Globalization;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var dir = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedido-2026-12-11/guia_nova/"; Directory.CreateDirectory(dir); var ci = CultureInfo.InvariantCulture; int n = 0;
  foreach (var l in File.ReadAllLines("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-11/corretor/guia_nova/fotos_editor.txt")) { var a = l.Split(';'); if (a.Length < 8) continue; float F(int i) => float.Parse(a[i], ci);
    var go = new GameObject("_guia_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var cam = go.AddComponent<Camera>(); var eye = new Vector3(F(1), F(2), F(3)); var alvo = new Vector3(F(4), F(5), F(6));
    go.transform.position = eye; go.transform.rotation = Quaternion.LookRotation(alvo - eye, Mathf.Abs((alvo - eye).normalized.y) > 0.99f ? Vector3.forward : Vector3.up); cam.fieldOfView = F(7); cam.nearClipPlane = 0.02f; cam.farClipPlane = 2500; cam.clearFlags = CameraClearFlags.Skybox;
    int W = 1920, H = 1080; var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32); rt.antiAliasing = 4; cam.targetTexture = rt; cam.Render();
    RenderTexture.active = rt; var tx = new Texture2D(W, H, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, W, H), 0, 0); tx.Apply(); RenderTexture.active = null;
    File.WriteAllBytes(dir + "editor_" + a[0] + ".png", tx.EncodeToPNG()); cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tx); Object.DestroyImmediate(go); n++; }
  return "fotos " + n; } }
