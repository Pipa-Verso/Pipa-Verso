// T11 (20/10) cópia do t7_topo: foto de cima (ortográfica) FORA DO PLAY — câmera temporária só no editor, destruída no fim. ARG: nome;cx;cz;meia;altura;px;dir(0=cima,1=obliqua)
using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var a = "@ARG@".Split(';'); string nome = a[0]; float cx = float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture), cz = float.Parse(a[2], System.Globalization.CultureInfo.InvariantCulture), meia = float.Parse(a[3], System.Globalization.CultureInfo.InvariantCulture), alt = float.Parse(a[4], System.Globalization.CultureInfo.InvariantCulture); int px = int.Parse(a[5]);
  var go = new GameObject("_t11_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var cam = go.AddComponent<Camera>();
  if (a.Length > 6 && a[6] == "1") { cam.orthographic = false; cam.fieldOfView = 60; go.transform.position = new Vector3(cx, alt, cz); go.transform.rotation = Quaternion.Euler(float.Parse(a[7], System.Globalization.CultureInfo.InvariantCulture), float.Parse(a[8], System.Globalization.CultureInfo.InvariantCulture), 0); }
  else { cam.orthographic = true; cam.orthographicSize = meia; go.transform.position = new Vector3(cx, alt, cz); go.transform.rotation = Quaternion.Euler(90, 0, 0); }
  cam.nearClipPlane = 0.1f; cam.farClipPlane = 2000; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.magenta;
  var rt = new RenderTexture(px, px, 24); cam.targetTexture = rt; cam.Render();
  RenderTexture.active = rt; var tx = new Texture2D(px, px, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, px, px), 0, 0); tx.Apply(); RenderTexture.active = null;
  var dir = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T11/fotos/"; System.IO.Directory.CreateDirectory(dir);
  System.IO.File.WriteAllBytes(dir + nome + ".png", tx.EncodeToPNG());
  cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tx); Object.DestroyImmediate(go);
  return "ok " + dir + nome + ".png";
} }
