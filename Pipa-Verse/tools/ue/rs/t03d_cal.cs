using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  if (EditorApplication.isPlayingOrWillChangePlaymode) return "em Play";
  var o = new System.Text.StringBuilder(); const string BASE = "C:/Users/USURIO~2/AppData/Local/Temp/claude/C--Users-Usu-rio-Documents-Pipa-Verse/5894d25d-fa38-48b8-839b-009b7b876bb8/scratchpad/";
  var go = new GameObject("t03_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var c = go.AddComponent<Camera>(); c.nearClipPlane = 0.05f; c.farClipPlane = 800;
  try {
  var vistas = new (string, Vector3, Vector3, float)[] {
    ("c1", new Vector3(3.5f, 7.2f, 21f), new Vector3(6f, 3f, 31f), 40),
    ("c2", new Vector3(3.0f, 7.0f, 22f), new Vector3(5.5f, 3f, 31f), 42),
    ("c3", new Vector3(4.0f, 6.8f, 22.5f), new Vector3(6.5f, 3f, 31f), 45),
    ("c4", new Vector3(2.5f, 7.5f, 20.5f), new Vector3(5.5f, 3f, 30f), 38) };
  foreach (var (n, p, a, fov) in vistas) { go.transform.position = p; go.transform.LookAt(a); c.fieldOfView = fov;
    var rt = RenderTexture.GetTemporary(1000, 400, 24); c.targetTexture = rt; c.Render(); RenderTexture.active = rt;
    var t = new Texture2D(1000, 400, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1000, 400), 0, 0); t.Apply();
    System.IO.File.WriteAllBytes(BASE + "cal_" + n + ".png", t.EncodeToPNG()); RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t); o.AppendLine(n); }
  } finally { Object.DestroyImmediate(go); }
  return o.ToString(); }}
