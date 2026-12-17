using UnityEngine; using UnityEditor;
// 21/10/2026: foto ortográfica de cima (modo de edição) para achar o piso escuro
public static class Script { public static string Run() {
  var go = new GameObject("p31_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var c = go.AddComponent<Camera>();
  c.orthographic = true; c.nearClipPlane = 1; c.farClipPlane = 400; string s = "";
  var areas = new (string, float, float, float)[] { ("ln", -40, 330, 230), ("vila", 0, 0, 200), ("centro", 380, 360, 200) };
  foreach (var (n, x, z, h) in areas) {
    c.orthographicSize = h; go.transform.position = new Vector3(x, 200, z); go.transform.rotation = Quaternion.Euler(90, 0, 0);
    var rt = RenderTexture.GetTemporary(2048, 2048, 24); c.targetTexture = rt; c.aspect = 1; c.Render(); RenderTexture.active = rt;
    var t = new Texture2D(2048, 2048, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 2048, 2048), 0, 0); t.Apply();
    var f = "C:/Users/USURIO~2/AppData/Local/Temp/claude/C--Users-Usu-rio-Documents-Pipa-Verse/5894d25d-fa38-48b8-839b-009b7b876bb8/scratchpad/topo_" + n + ".png";
    System.IO.File.WriteAllBytes(f, t.EncodeToJPG(85)); s += f + "\n"; RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t); }
  Object.DestroyImmediate(go); return s; }}
