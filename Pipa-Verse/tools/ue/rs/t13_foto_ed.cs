// T13 20/10 (casas favela Laje Nova): prints em MODO DE EDIÇÃO (câmera temporária -> PNG, destruída no fim). ARG = sufixo (antes/depois)
using UnityEngine; using System.IO;
public static class Script {
  const string SUF = "@ARG@";
  static readonly (string nome, Vector3 p, float pitch, float yaw)[] POSES = {
    ("quarteirao_alto", new Vector3(52, 40f, 290), 34, 23), ("quarteirao_rua", new Vector3(60, 14f, 300), 18, 30), ("quarteirao_perto", new Vector3(75, 11f, 318), 22, -20),
    ("quarteirao_topo", new Vector3(72, 75f, 333), 89, 0), ("laje_geral", new Vector3(-10, 120f, 230), 47, 5),
    ("laje_oeste", new Vector3(-90, 45f, 270), 35, 20), ("laje_alta", new Vector3(10, 40f, 330), 30, 0) };
  public static string Run() {
    if (Application.isPlaying) return "em Play — abortado";
    var dir = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T13/fotos_unity"; Directory.CreateDirectory(dir);
    var go = new GameObject("T13_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var cam = go.AddComponent<Camera>();
    var main = Camera.main; if (main) { cam.CopyFrom(main); }
    cam.fieldOfView = 60; cam.nearClipPlane = 0.1f; cam.farClipPlane = 2000;
    var rt = new RenderTexture(1600, 900, 24); var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false); string s = "";
    try {
      foreach (var q in POSES) {
        go.transform.position = q.p; go.transform.rotation = Quaternion.Euler(q.pitch, q.yaw, 0);
        cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply(); RenderTexture.active = null;
        var f = $"{dir}/T13_{q.nome}_{SUF}.png"; File.WriteAllBytes(f, tex.EncodeToPNG()); s += f + " ";
      }
    } finally { cam.targetTexture = null; Object.DestroyImmediate(go); Object.DestroyImmediate(rt); Object.DestroyImmediate(tex); }
    return s;
  }
}
