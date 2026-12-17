using UnityEngine; using UnityEditor;
// 21/10 T03: fotos em modo de edição (câmera temporária, apagada no fim). depois = antes|depois
public static class Script { public static string Run() {
  var go = new GameObject("t03_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var c = go.AddComponent<Camera>();
  c.fieldOfView = 60; c.nearClipPlane = 0.3f; c.farClipPlane = 600; string saida = "";
  var vistas = new (string, Vector3, Vector3)[] {
    ("obj5_zoom", new Vector3(62, 3.5f, 68.5f), new Vector3(62.5f, 0, 73.5f)) };
  foreach (var (n, p, alvo) in vistas) {
    go.transform.position = p; go.transform.LookAt(alvo);
    var rt = RenderTexture.GetTemporary(1600, 800, 24); c.targetTexture = rt; c.Render();
    RenderTexture.active = rt; var t = new Texture2D(1600, 800, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1600, 800), 0, 0); t.Apply();
    var f = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T03_tirar_retangulos/prova/depois_" + n + ".png";
    System.IO.File.WriteAllBytes(f, t.EncodeToPNG()); saida += f + "\n";
    RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t);
  }
  Object.DestroyImmediate(go); return saida; }}
