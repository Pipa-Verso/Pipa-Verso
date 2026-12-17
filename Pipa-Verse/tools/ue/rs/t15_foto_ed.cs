// T15 20/10: prints em MODO DE EDIÇÃO (câmera temporária -> PNG, destruída no fim). ARG = sufixo (antes/depois)
using UnityEngine; using System.IO;
public static class Script {
  const string SUF = "@ARG@";
  static readonly (string nome, Vector3 p, float pitch, float yaw)[] POSES = {
    ("rampa_A", new Vector3(-35,13,330), 15, 53), ("rampa_B", new Vector3(-5,12,330), 16, -51), ("rampa_cima", new Vector3(-18,32,343), 89, 0),
    ("ruaaltanorte", new Vector3(-110,18,350), 25, 0), ("ruamedia_O", new Vector3(-82,11.5f,314), 25, 0), ("ruamedia_L", new Vector3(-66,11.5f,312), 25, 0) };
  public static string Run() {
    if (Application.isPlaying) return "em Play — abortado";
    var dir = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T15_mureta/fotos"; Directory.CreateDirectory(dir);
    var go = new GameObject("T15_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var cam = go.AddComponent<Camera>();
    var main = Camera.main; if (main) { cam.CopyFrom(main); }
    cam.fieldOfView = 60; cam.nearClipPlane = 0.1f; cam.farClipPlane = 2000;
    var rt = new RenderTexture(1600, 900, 24); var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false); string s = "";
    try {
      foreach (var q in POSES) {
        go.transform.position = q.p; go.transform.rotation = Quaternion.Euler(q.pitch, q.yaw, 0);
        cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply(); RenderTexture.active = null;
        var f = $"{dir}/T15_{q.nome}_{SUF}.png"; File.WriteAllBytes(f, tex.EncodeToPNG()); s += f + " ";
      }
    } finally { cam.targetTexture = null; Object.DestroyImmediate(go); Object.DestroyImmediate(rt); Object.DestroyImmediate(tex); }
    return s;
  }
}
