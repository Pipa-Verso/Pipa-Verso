// 21/10/2026 T26: foto de cima (ortográfica) em modo de edição — câmera temporária apagada no fim. ARG = nome;x;z;meia_largura[;altura_cam]
using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
  var A = "depois_topo_patio;40;325;30;200".Split(';'); var I = System.Globalization.CultureInfo.InvariantCulture;
  string nome = A[0]; float x = float.Parse(A[1], I), z = float.Parse(A[2], I), h = float.Parse(A[3], I); float y = A.Length > 4 ? float.Parse(A[4], I) : 150;
  var go = new GameObject("t26_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var c = go.AddComponent<Camera>();
  c.orthographic = true; c.orthographicSize = h; c.nearClipPlane = 0.3f; c.farClipPlane = 400; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.magenta;
  go.transform.position = new Vector3(x, y, z); go.transform.rotation = Quaternion.Euler(90, 0, 0);
  int W = 1600, H = 1600; var rt = RenderTexture.GetTemporary(W, H, 24); c.targetTexture = rt; c.Render();
  RenderTexture.active = rt; var t = new Texture2D(W, H, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, W, H), 0, 0); t.Apply();
  var f = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T26_calcadas_malfeitas/fotos/" + nome + ".png";
  System.IO.File.WriteAllBytes(f, t.EncodeToJPG(88) is byte[] _ ? t.EncodeToPNG() : null);
  RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t); Object.DestroyImmediate(go);
  return f; } }
