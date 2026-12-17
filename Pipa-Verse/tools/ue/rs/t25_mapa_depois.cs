// T25 (21/10): mapa de alturas (raios, passo 0,5 m) da junção Rua do Muro x Rua Média (Laje Nova) + fotos em modo de edição
using UnityEngine; using UnityEditor; using System.Text;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  Physics.SyncTransforms(); var D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T25_rampa/";
  var ci = System.Globalization.CultureInfo.InvariantCulture; var sb = new StringBuilder("x;z;y;ny;obj\n");
  for (float x = 55; x <= 112; x += 0.5f) for (float z = 290; z <= 340; z += 0.5f) {
    if (!Physics.Raycast(new Vector3(x, 60, z), Vector3.down, out var h, 120f, ~0, QueryTriggerInteraction.Ignore)) { sb.Append(string.Format(ci, "{0};{1};nan;nan;-\n", x, z)); continue; }
    sb.Append(string.Format(ci, "{0};{1};{2:F3};{3:F4};{4}\n", x, z, h.point.y, h.normal.y, (h.collider.transform.parent ? h.collider.transform.parent.name + "/" : "") + h.collider.name));
  }
  System.IO.File.WriteAllText(D + "mapa_alturas_depois.csv", sb.ToString());
  var go = new GameObject("t25_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var c = go.AddComponent<Camera>();
  c.fieldOfView = 60; c.nearClipPlane = 0.2f; c.farClipPlane = 500; string s = "";
  var vistas = new (string, Vector3, Vector3)[] { ("olho", new Vector3(93, 5.5f, 297), new Vector3(88, 0.5f, 315)), ("alto", new Vector3(75, 25, 290), new Vector3(90, 1, 313)), ("lado", new Vector3(110, 6, 318), new Vector3(88, 1, 312)), ("topo", new Vector3(88, 45, 313.5f), new Vector3(88, 0, 313.6f)) };
  foreach (var (n, p, a) in vistas) {
    go.transform.position = p; go.transform.LookAt(a);
    var rt = RenderTexture.GetTemporary(1600, 900, 24); c.targetTexture = rt; c.Render(); RenderTexture.active = rt;
    var t = new Texture2D(1600, 900, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); t.Apply();
    var f = D + "provas/depois_" + n + ".png"; System.IO.File.WriteAllBytes(f, t.EncodeToPNG()); s += f + "\n";
    RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t);
  }
  Object.DestroyImmediate(go); return s;
}}
