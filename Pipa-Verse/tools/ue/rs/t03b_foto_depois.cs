using UnityEngine; using UnityEditor;
// 21/10 T03 (2a): fotos em modo de edição (câmera temporária apagada no fim). prefixo = depois
public static class Script { public static string Run() {
  var go = new GameObject("t03_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var c = go.AddComponent<Camera>();
  c.fieldOfView = 55; c.nearClipPlane = 0.05f; c.farClipPlane = 600; string saida = "";
  var vistas = new (string, Vector3, Vector3)[] {
    ("obj10_angulo_do_print", new Vector3(3, 10, 15), new Vector3(3, 3, 33)),
    ("obj5_buraco_x65", new Vector3(65.3f, 2.6f, 76.4f), new Vector3(65.3f, 0.1f, 73.5f)),
    ("obj5_borda_x58", new Vector3(58.2f, 2.2f, 76.0f), new Vector3(58.1f, 0.1f, 73.5f)),
    ("escada1464_pe", new Vector3(-26, 7.0f, -38.8f), new Vector3(-26, 6.05f, -41.6f)),
    ("escada1465_pe", new Vector3(60, 7.0f, -38.8f), new Vector3(60, 6.05f, -41.6f)),
    ("escada1465_topo", new Vector3(60, 10.2f, -49.2f), new Vector3(60, 9.0f, -46.0f)),
    ("escada1462_pe", new Vector3(-4, 4.0f, 15.3f), new Vector3(-4, 3.05f, 12.6f)),
    ("escada1461_pe_obj9", new Vector3(4, 1.0f, 50.6f), new Vector3(4, 0.05f, 47.6f)),
    ("obj9_area", new Vector3(4, 6, 56), new Vector3(4, 0, 44)),
    ("obj20_area", new Vector3(60, 10, -34), new Vector3(60, 6, -43.5f)),
    ("bmx_preta_mirante", new Vector3(3.3f, 13.45f, -86.6f), new Vector3(1.9f, 13.1f, -87.9f)),
    ("bmx_azul_skate", new Vector3(-29.2f, 6.6f, -17.6f), new Vector3(-29.2f, 6.1f, -19.8f)),
    ("varal_poste_A", new Vector3(-37.6f, 6.45f, -35.4f), new Vector3(-38.5f, 6.05f, -36.5f)),
    ("folhas_secas", new Vector3(-25.6f, 6.6f, -25.2f), new Vector3(-25.6f, 6.0f, -26.5f)) };
  foreach (var (n, p, alvo) in vistas) {
    go.transform.position = p; go.transform.LookAt(alvo);
    var rt = RenderTexture.GetTemporary(1600, 900, 24); c.targetTexture = rt; c.Render();
    RenderTexture.active = rt; var t = new Texture2D(1600, 900, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); t.Apply();
    var f = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T03_tirar_retangulos/prova2/depois_" + n + ".png";
    System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(f));
    System.IO.File.WriteAllBytes(f, t.EncodeToPNG()); saida += f + "\n";
    RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t);
  }
  Object.DestroyImmediate(go); return saida; }}
