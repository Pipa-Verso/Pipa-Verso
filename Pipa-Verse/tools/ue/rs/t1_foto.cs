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
    Foto("@ARG@_arena_diagonal", new Vector3(250.5f, 1.7f, 104.5f), new Vector3(256f, 0.15f, 111.5f), 60f);
    Foto("@ARG@_arena_oeste", new Vector3(202.5f, 1.7f, -76f), new Vector3(199.5f, 0.15f, -68f), 60f);
    Foto("@ARG@_arena_sul", new Vector3(288f, 1.7f, -106f), new Vector3(294f, 0.15f, -101.5f), 60f);
    Foto("@ARG@_praca_q11", new Vector3(952f, 1.7f, -49f), new Vector3(956f, 0.1f, -44f), 60f);
    Foto("@ARG@_centro_lote", new Vector3(398f, 2.2f, 478f), new Vector3(404f, 0.15f, 486f), 60f);
    Foto("@ARG@_vila_frestas", new Vector3(54f, 1.7f, 69f), new Vector3(58.5f, 0.16f, 73f), 60f);
    Foto("@ARG@_vao_mecanica", new Vector3(-9.3f, 1.1f, 57.4f), new Vector3(-9.5f, 0.1f, 55.6f), 50f);
    Foto("@ARG@_vao_rua_vila", new Vector3(-4f, 1.3f, 58f), new Vector3(-1f, 0.1f, 55.4f), 55f);
    Foto("@ARG@_vao_predio042", new Vector3(600f, 1.3f, 398.5f), new Vector3(600f, 0.1f, 402f), 55f);
    Foto("@ARG@_vao_G125", new Vector3(-19.5f, 3.2f, 60.5f), new Vector3(-19.5f, 0.2f, 55.6f), 60f);
    Foto("@ARG@_vao_G131", new Vector3(-32.5f, 2.2f, 59f), new Vector3(-32.5f, 0.15f, 55.6f), 55f);
    return "fotos @ARG@ ok"; } }
