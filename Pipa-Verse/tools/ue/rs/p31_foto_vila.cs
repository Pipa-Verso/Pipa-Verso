using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
  // foto em modo de edição (fora do Play): câmera temporária, apagada no fim
  var go = new GameObject("df_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var c = go.AddComponent<Camera>();
  c.fieldOfView = 55; c.nearClipPlane = 0.3f; c.farClipPlane = 600;
  string saida = "";
  var vistas = new (string, Vector3, Vector3)[] { ("vila_centro", new Vector3(-25, 30, -60), new Vector3(-25, 6, -25)), ("vila_sul", new Vector3(0, 35, -115), new Vector3(0, 13, -88)) };
  foreach (var (n, p, alvo) in vistas) {
    go.transform.position = p; go.transform.LookAt(alvo);
    var rt = RenderTexture.GetTemporary(1600, 900, 24); c.targetTexture = rt; c.Render();
    RenderTexture.active = rt; var t = new Texture2D(1600, 900, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); t.Apply();
    var f = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/piso_escuro/depois_" + n + ".png";
    System.IO.File.WriteAllBytes(f, t.EncodeToPNG()); saida += f + "\n";
    RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t);
  }
  Object.DestroyImmediate(go); return saida;
}}
