using UnityEngine; using UnityEditor;
// 21/10 T03: fotos em modo de edição (câmera temporária, apagada no fim). @ARG@ = antes|depois
public static class Script { public static string Run() {
  var go = new GameObject("t03_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var c = go.AddComponent<Camera>();
  c.fieldOfView = 60; c.nearClipPlane = 0.3f; c.farClipPlane = 600; string saida = "";
  var vistas = new (string, Vector3, Vector3)[] {
    ("obj10_angulo_do_print", new Vector3(3, 10, 15), new Vector3(3, 3, 33)),
    ("obj17_cima",   new Vector3(-26, 42, -62), new Vector3(-26, 6, -26)),
    ("obj21_rampa",  new Vector3(0, 20, -112), new Vector3(0, 13, -88)),
    ("obj9_cima",    new Vector3(4, 22, 28), new Vector3(4, 0, 44)),
    ("obj16_cima",   new Vector3(-4, 24, -6), new Vector3(-4, 3, 11)),
    ("obj19_cima",   new Vector3(-26, 26, -60), new Vector3(-26, 6, -43)),
    ("obj20_cima",   new Vector3(60, 26, -60), new Vector3(60, 6, -43)),
    ("obj5_cima",    new Vector3(64, 18, 60), new Vector3(64, 0, 73.5f)) };
  foreach (var (n, p, alvo) in vistas) {
    go.transform.position = p; go.transform.LookAt(alvo);
    var rt = RenderTexture.GetTemporary(1600, 800, 24); c.targetTexture = rt; c.Render();
    RenderTexture.active = rt; var t = new Texture2D(1600, 800, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1600, 800), 0, 0); t.Apply();
    var f = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T03_tirar_retangulos/prova/@ARG@_" + n + ".png";
    System.IO.File.WriteAllBytes(f, t.EncodeToPNG()); saida += f + "\n";
    RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t);
  }
  Object.DestroyImmediate(go); return saida; }}
