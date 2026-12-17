// R3 20/10: prints em MODO DE EDIÇÃO (câmera temporária -> PNG, destruída no fim; proibido em Play). ARG = sufixo
using UnityEngine; using System.IO;
public static class Script {
  const string SUF = "@ARG@";
  static readonly (string n, Vector3 p, Vector3 a)[] POSES = {
    ("G125", new Vector3(-22.6f,1.6f,58.6f), new Vector3(-22.6f,1.1f,54.6f)), ("G126", new Vector3(-64.6f,1.6f,58.6f), new Vector3(-64.6f,1.0f,54.2f)),
    ("G130", new Vector3(63f,1.6f,58.6f), new Vector3(63f,1.1f,54.7f)), ("G133", new Vector3(-72.5f,1.6f,58.6f), new Vector3(-72.5f,1.0f,54.3f)),
    ("G125_close", new Vector3(-24.5f,1.2f,56.6f), new Vector3(-25.6f,0.6f,54.7f)),
    ("rua_alto", new Vector3(0f,14f,72f), new Vector3(0f,0f,52f)), ("G125_diag", new Vector3(-15.5f,1.7f,57.6f), new Vector3(-23.5f,0.6f,54.7f)), ("G126_close", new Vector3(-63.6f,1.2f,56.4f), new Vector3(-64.5f,0.5f,54.2f)), ("junta_1m5", new Vector3(62.5f,0.9f,56.2f), new Vector3(62.5f,0.5f,54.7f)), ("junta_5m", new Vector3(61.5f,1.6f,59.7f), new Vector3(61.5f,0.6f,54.7f)), ("junta_G125_1m5", new Vector3(-25f,0.9f,56.1f), new Vector3(-25.2f,0.5f,54.6f)), ("canto_G130", new Vector3(67.4f,1.3f,56.3f), new Vector3(65.9f,0.5f,54.6f)), ("G125_porta", new Vector3(-19.5f,1.4f,56.0f), new Vector3(-20.14f,1.1f,54.52f)), ("G125_janela", new Vector3(-24.0f,1.9f,56.0f), new Vector3(-24.7f,1.7f,54.62f)), ("G126_porta", new Vector3(-65.4f,1.4f,55.6f), new Vector3(-66.05f,1.1f,54.06f)), ("G126_janela", new Vector3(-63.8f,1.9f,55.7f), new Vector3(-64.45f,1.7f,54.06f)), ("G130_alto", new Vector3(63f,2.4f,59.5f), new Vector3(63f,2.0f,54.7f)), ("rua_oeste", new Vector3(-10f,4.5f,66f), new Vector3(-45f,1f,54.5f)), ("rua_leste", new Vector3(30f,4.5f,66f), new Vector3(65f,1f,54.5f)) };
  public static string Run() {
    if (Application.isPlaying) return "em Play — abortado";
    var dir = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/R3/fotos_unity"; Directory.CreateDirectory(dir);
    var go = new GameObject("R3_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var cam = go.AddComponent<Camera>();
    var main = Camera.main; if (main) cam.CopyFrom(main);
    cam.fieldOfView = 55; cam.nearClipPlane = 0.05f; cam.farClipPlane = 1500;
    var rt = new RenderTexture(1600, 900, 24); var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false); string s = "";
    try { foreach (var q in POSES) {
        go.transform.position = q.p; go.transform.LookAt(q.a);
        cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply(); RenderTexture.active = null;
        var f = $"{dir}/{q.n}_{SUF}.png"; File.WriteAllBytes(f, tex.EncodeToPNG()); s += f + " "; }
    } finally { cam.targetTexture = null; Object.DestroyImmediate(go); Object.DestroyImmediate(rt); Object.DestroyImmediate(tex); }
    return s;
  }
}
