// 02/12/2026 item 04 (rodada 2) — SÓ LEITURA, fora do Play: fotos do editor do Parque (de cima e de lado, perto da cerca e da
// beira-rua dos prédios) e do Centro (calçadas que tinham o azul). Só fotos.
using UnityEngine; using System.Text; using System.Linq; using System.Globalization;
public static class Script {
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-02/04_mancha_azul/";
  public static string Run() {
    if (Application.isPlaying) return "EM PLAY — não faço nada";
    var sb = new StringBuilder();
    Foto(DIR + "depois_parque_cima.png", new Vector3(700, 160, 300), new Vector3(700, 0, 300.01f), 70);
    Foto(DIR + "depois_parque_lado.png", new Vector3(700, 60, 180), new Vector3(800, 0, 260), 55);
    Foto(DIR + "depois_parque_cerca.png", new Vector3(760, 4, 238), new Vector3(800, 0.5f, 252), 60);
    Foto(DIR + "depois_parque_predios.png", new Vector3(640, 5, 196), new Vector3(700, 1, 222), 60);
    Foto(DIR + "depois_centro_cima.png", new Vector3(371, 300, 371), new Vector3(371, 0, 371.01f), 60);
    sb.AppendLine("fotos: depois_parque_cima/lado/cerca/predios.png, depois_centro_cima.png");
    return sb.ToString();
  }
  static void Foto(string arq, Vector3 de, Vector3 para, float fov) {
    var go = new GameObject("item04_cam_temp") { hideFlags = HideFlags.HideAndDontSave };
    try { var cam = go.AddComponent<Camera>(); cam.transform.position = de; cam.transform.LookAt(para); cam.fieldOfView = fov; cam.nearClipPlane = 0.1f; cam.farClipPlane = 2000;
      var rt = new RenderTexture(1600, 900, 24); cam.targetTexture = rt; cam.Render();
      var ant = RenderTexture.active; RenderTexture.active = rt; var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply();
      RenderTexture.active = ant; System.IO.File.WriteAllBytes(arq, tex.EncodeToPNG()); cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tex); }
    finally { Object.DestroyImmediate(go); }
  }
}
