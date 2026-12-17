using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "RECUSADO";
  var go = new GameObject("t13_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var c = go.AddComponent<Camera>();
  c.fieldOfView = 50; c.nearClipPlane = 0.1f; c.farClipPlane = 1500;
  string s = "";
  var pts = new Vector3[] { new Vector3(3,40,-90), new Vector3(771,40,40) };
  int k = 0;
  foreach (var p0 in pts) {
    float y = Physics.Raycast(p0, Vector3.down, out var h, 100f) ? h.point.y : -99; s += $"p{k} chao={y:F2} col={(h.collider? h.collider.name:"-")}\n";
    for (int d = 0; d < 4; d++) {
      go.transform.position = new Vector3(p0.x, y + 1.6f, p0.z); go.transform.rotation = Quaternion.Euler(5, d * 90, 0);
      var rt = RenderTexture.GetTemporary(800, 450, 24); c.targetTexture = rt; c.Render();
      RenderTexture.active = rt; var t = new Texture2D(800, 450, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 800, 450), 0, 0); t.Apply();
      System.IO.File.WriteAllBytes($"D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T13_hall_fotos/fotos/expl_{k}_{d}.png", t.EncodeToPNG());
      RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t);
    }
    k++;
  }
  Object.DestroyImmediate(go); return s;
}}
