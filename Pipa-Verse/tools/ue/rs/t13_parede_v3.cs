// T13 v3: render da parede dos campeões do Hall da Fama em MODO DE EDIÇÃO (câmera temporária, apagada no fim). ARG = prefixo (antes/depois)
using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "RECUSADO: fora do Play";
  var go = new GameObject("t13_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var c = go.AddComponent<Camera>();
  c.nearClipPlane = 0.1f; c.farClipPlane = 300; string saida = "";
  var vistas = new (string, Vector3, Vector3, float)[] {
    ("parede", new Vector3(769.8f, 2.4f, 108f), new Vector3(769.8f, 2.3f, 123f), 74f),
    ("quadros_0a2", new Vector3(761.65f, 2.3f, 118.6f), new Vector3(761.65f, 2.2f, 123f), 50f),
    ("quadros_3a4", new Vector3(769.8f, 2.3f, 119.3f), new Vector3(769.8f, 2.2f, 123f), 50f),
    ("quadros_5a6_reservado", new Vector3(779.5f, 2.3f, 118.6f), new Vector3(779.5f, 2.2f, 123f), 50f),
    ("foto_0_perto", new Vector3(758.4f, 2.45f, 121.2f), new Vector3(758.4f, 2.45f, 123.07f), 50f),
    ("foto_1_perto", new Vector3(761.65f, 2.45f, 121.2f), new Vector3(761.65f, 2.45f, 123.07f), 50f),
    ("foto_2_perto", new Vector3(764.9f, 2.45f, 121.2f), new Vector3(764.9f, 2.45f, 123.07f), 50f),
    ("foto_3_perto", new Vector3(768.15f, 2.45f, 121.2f), new Vector3(768.15f, 2.45f, 123.07f), 50f),
    ("foto_4_perto", new Vector3(771.4f, 2.45f, 121.2f), new Vector3(771.4f, 2.45f, 123.07f), 50f),
    ("foto_5_perto", new Vector3(774.65f, 2.45f, 121.2f), new Vector3(774.65f, 2.45f, 123.07f), 50f),
    ("foto_6_perto", new Vector3(777.9f, 2.45f, 121.2f), new Vector3(777.9f, 2.45f, 123.07f), 50f),
  };
  foreach (var (n, p, alvo, fov) in vistas) {
    c.fieldOfView = fov; go.transform.position = p; go.transform.LookAt(alvo);
    var rt = RenderTexture.GetTemporary(new RenderTextureDescriptor(1600, 900, RenderTextureFormat.ARGB32, 24) { msaaSamples = 4, sRGB = true }); c.targetTexture = rt; c.Render();
    RenderTexture.active = rt; var t = new Texture2D(1600, 900, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); t.Apply();
    var f = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T13_hall_fotos/v3/depois_" + n + ".png";
    System.IO.File.WriteAllBytes(f, t.EncodeToPNG()); saida += f + "\n";
    RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t);
  }
  Object.DestroyImmediate(go); return saida;
}}
