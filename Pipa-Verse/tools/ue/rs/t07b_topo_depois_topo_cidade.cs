using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO play";
  // depois_cidade_topo;395;215;610;3000;1.75 = nome;cx;cz;meiaLargura(m);pxLargura
  var a = "depois_topo_cidade;395;215;610;3000;1.75".Split(';'); string nome = a[0]; float cx = float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture), cz = float.Parse(a[2], System.Globalization.CultureInfo.InvariantCulture), hw = float.Parse(a[3], System.Globalization.CultureInfo.InvariantCulture); int W = int.Parse(a[4]); float asp = a.Length > 5 ? float.Parse(a[5], System.Globalization.CultureInfo.InvariantCulture) : 1f;
  int H = Mathf.RoundToInt(W / asp);
  var go = new GameObject("t07_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var c = go.AddComponent<Camera>();
  c.orthographic = true; c.orthographicSize = hw / asp; c.aspect = asp; c.nearClipPlane = 1; c.farClipPlane = 600;
  go.transform.position = new Vector3(cx, 300, cz); go.transform.rotation = Quaternion.Euler(90, 0, 0);
  var rt = RenderTexture.GetTemporary(W, H, 24); float lb = QualitySettings.lodBias; QualitySettings.lodBias = 100f; float sd = QualitySettings.shadowDistance; QualitySettings.shadowDistance = 0f; c.targetTexture = rt; c.Render(); QualitySettings.lodBias = lb; QualitySettings.shadowDistance = sd;
  RenderTexture.active = rt; var t = new Texture2D(W, H, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, W, H), 0, 0); t.Apply();
  var f = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T07_quadra_vazia/v2/provas/" + nome + ".jpg";
  System.IO.File.WriteAllBytes(f, t.EncodeToJPG(90)); 
  RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t); Object.DestroyImmediate(go);
  return f;
}}
