// [20/10 T1] foto em MODO DE EDIÇÃO (fora do Play): câmera temporária -> PNG em agentes_20-10/T1_calcada/fotos/r_depois_*.png; apaga a câmera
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
    Foto("r_depois_g131_rampa", new Vector3(-39.7f, 1.6f, 62f), new Vector3(-39.7f, 0.1f, 56.5f), 60f);
    Foto("r_depois_g131_lado", new Vector3(-34.5f, 1.1f, 59.5f), new Vector3(-40f, 0.1f, 57f), 60f);
    Foto("r_depois_praca_esquina", new Vector3(959f, 1.7f, -50.5f), new Vector3(955.3f, 0.1f, -46f), 60f);
    Foto("r_depois_praca_q11", new Vector3(952f, 1.7f, -49f), new Vector3(956f, 0.1f, -44f), 60f);
    Foto("r_depois_centro_lote", new Vector3(398f, 2.2f, 478f), new Vector3(404f, 0.15f, 486f), 60f);
    Foto("r_depois_vila_frestas", new Vector3(54f, 1.7f, 69f), new Vector3(58.5f, 0.16f, 73f), 60f);
    return "fotos r_depois ok"; } }
