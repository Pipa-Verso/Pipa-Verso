// T15 20/10: prints em MODO DE EDIÇÃO (câmera temporária -> PNG, destruída no fim). ARG = sufixo (antes/depois)
using UnityEngine; using System.IO;
public static class Script {
  const string SUF = "@ARG@";
  static readonly (string nome, Vector3 p, float pitch, float yaw)[] POSES = {
    ("escada_laje", new Vector3(-55,17f,358), 30, 0), ("escada_laje_cima", new Vector3(-55,32f,368), 89, 0), ("escadaria_leste", new Vector3(35,6f,290), 20, 0), ("escadaria_leste_cima", new Vector3(35,22f,302), 89, 0), ("rampa_muro", new Vector3(5,13f,344), 25, 20), ("ran_vao", new Vector3(-115,16f,350), 35, 0), ("leste_pilares", new Vector3(88,14.5f,354), 35, 20) };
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
