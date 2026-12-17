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
    var fr = GameObject.Find("ReeloCityBairros/MalhaViaria/Preenchimento_frestas").GetComponent<MeshFilter>(); var atual = fr.sharedMesh; var antes = UnityEditor.AssetDatabase.LoadAssetAtPath<Mesh>("Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/Preenchimento_frestas_T1h.asset");
    foreach (var (nm, mm) in new[] { ("antesPontas", antes), ("depoisPontas", atual) }) { fr.sharedMesh = mm;
      Foto(nm + "_pav", new Vector3(884f, 1.8f, 216f), new Vector3(889.5f, 0.5f, 221f), 60f);
      Foto(nm + "_vila69", new Vector3(69.5f, 1.6f, 58f), new Vector3(69.5f, 0.4f, 54.3f), 60f);
      Foto(nm + "_praca662", new Vector3(662f, 1.6f, -47f), new Vector3(662.3f, 0.2f, -43.5f), 60f);
      Foto(nm + "_parque872", new Vector3(868f, 1.6f, -24f), new Vector3(871f, 0.3f, -20f), 60f); }
    fr.sharedMesh = atual;
    return "fotos @ARG@ ok"; } }
