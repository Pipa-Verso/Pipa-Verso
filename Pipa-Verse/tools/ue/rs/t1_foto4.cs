// [20/10 T1] foto em MODO DE EDIÇÃO (fora do Play): câmera temporária -> PNG em agentes_20-10/T1_calcada/fotos/@ARG@_*.png; apaga a câmera
using UnityEngine; using UnityEditor;
public static class Script {
  static void Foto(string nome, Vector3 p, Vector3 alvo, float fov) {
    var go = new GameObject("T1_cam_temp") { hideFlags = HideFlags.HideAndDontSave }; var c = go.AddComponent<Camera>();
    c.fieldOfView = fov; c.nearClipPlane = 0.05f; c.farClipPlane = 400f; go.transform.position = p; go.transform.rotation = Quaternion.LookRotation(alvo - p);
    var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; c.targetTexture = rt; c.Render();
    var old = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(1280, 720, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); t.Apply(); RenderTexture.active = old;
    System.IO.File.WriteAllBytes("D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T1_calcada/fotos/" + nome + ".png", t.EncodeToPNG());
    c.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(t); Object.DestroyImmediate(go);
  }
  public static string Run() {
    if (EditorApplication.isPlaying) return "RECUSADO: em Play";
    Foto("@ARG@_g131_rampa", new Vector3(-39.7f, 1.6f, 62f), new Vector3(-39.7f, 0.1f, 56.5f), 60f);
    Foto("@ARG@_g131_ponta_esq", new Vector3(-40.6f, 0.9f, 59.6f), new Vector3(-42.0f, 0.18f, 57.9f), 55f);
    Foto("@ARG@_g131_ponta_dir", new Vector3(-38.6f, 0.9f, 59.6f), new Vector3(-37.0f, 0.18f, 57.9f), 55f);
    Foto("@ARG@_praca_q11", new Vector3(952f, 1.7f, -49f), new Vector3(956f, 0.1f, -44f), 60f);
    Foto("@ARG@_praca_meiofio", new Vector3(957.5f, 0.6f, -48.5f), new Vector3(955.6f, 0.0f, -45.6f), 55f);
    return "fotos @ARG@ ok"; } }
