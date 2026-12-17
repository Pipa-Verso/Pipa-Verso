// [20/10 T16] foto em MODO DE EDIÇÃO (fora do Play): câmera temporária -> PNG em agentes_20-10/T16/fotos/depois_*.png; apaga a câmera
using UnityEngine; using UnityEditor;
public static class Script {
  static void Foto(string nome, Vector3 p, Vector3 alvo, float fov) {
    var go = new GameObject("T16_cam_temp") { hideFlags = HideFlags.HideAndDontSave }; var c = go.AddComponent<Camera>();
    c.fieldOfView = fov; c.nearClipPlane = 0.05f; c.farClipPlane = 400f; go.transform.position = p; go.transform.rotation = Quaternion.LookRotation(alvo - p);
    var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; c.targetTexture = rt; c.Render();
    var old = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(1280, 720, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); t.Apply(); RenderTexture.active = old;
    System.IO.File.WriteAllBytes("D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T16/fotos/" + nome + ".png", t.EncodeToPNG());
    c.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(t); Object.DestroyImmediate(go);
  }
  public static string Run() {
    if (EditorApplication.isPlaying) return "RECUSADO: em Play";
    Foto("depois_frente", new Vector3(-7.6f, 1.65f, 58.6f), new Vector3(-9.0f, 0.4f, 55.4f), 60f);
    Foto("depois_perto", new Vector3(-9.3f, 1.1f, 57.4f), new Vector3(-9.5f, 0.16f, 55.9f), 50f);
    Foto("depois_geral", new Vector3(-3f, 2.4f, 63f), new Vector3(-6.5f, 0.5f, 56f), 60f);
    return "fotos depois ok"; } }
