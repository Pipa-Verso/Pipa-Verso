using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
  var go = new GameObject("t04_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var c = go.AddComponent<Camera>();
  c.fieldOfView = 55; c.nearClipPlane = 0.1f; c.farClipPlane = 800;
  string saida = ""; var dir = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T04_muros/depois/";
  System.IO.Directory.CreateDirectory(dir);
  var vistas = new (string, Vector3, Vector3)[] { ("A1_campinho_sul", new Vector3(30,8,-3), new Vector3(36,3,-11)), ("A2_campinho_oeste", new Vector3(17,5.5f,0), new Vector3(22,3.6f,8)), ("A3_campinho_oeste_topo", new Vector3(22.1f,5.2f,6.8f), new Vector3(22.1f,3,8.2f)), ("A4_campinho_leste", new Vector3(57,5.5f,0), new Vector3(52,3.6f,8)), ("A5_campinho_canto_ne", new Vector3(55,5.5f,28), new Vector3(52,3.6f,24)), ("B1_muro_terra_ponta", new Vector3(16,6,-6), new Vector3(19,4,-11.6f)), ("C1_mureta_oeste", new Vector3(-40,8.5f,-20), new Vector3(-46.2f,6.4f,-30)), ("C2_mureta_ponta", new Vector3(-25,8,-36), new Vector3(-30,6.4f,-40.2f)), ("D1_mureta_topo", new Vector3(18,15.5f,-76), new Vector3(14.2f,13.5f,-82)), ("D2_mureta_topo_geral", new Vector3(0,22,-68), new Vector3(0,13,-90)), ("Z1_zoom_vao_oeste", new Vector3(20.3f,4.6f,6.2f), new Vector3(22.1f,4.1f,7.3f)), ("Z2_zoom_canto_sudoeste", new Vector3(21.2f,4.8f,-9.2f), new Vector3(22.1f,4.2f,-7.9f)), ("Z3_zoom_ponta_canteiro", new Vector3(18.0f,5.8f,-10.2f), new Vector3(19.0f,5.0f,-11.6f)), ("Z4_campinho_geral", new Vector3(37,22,-14), new Vector3(37,3,8)), ("Z5_zoom_pilar_P6", new Vector3(-44.6f,7.6f,-38.6f), new Vector3(-46.2f,6.8f,-40.2f)), ("Z6_zoom_pilar_P13", new Vector3(12.6f,14.7f,-94.6f), new Vector3(14.2f,13.9f,-96.2f)) };
  foreach (var (n, p, alvo) in vistas) {
    go.transform.position = p; go.transform.LookAt(alvo);
    var rt = RenderTexture.GetTemporary(1600, 900, 24); c.targetTexture = rt; c.Render();
    RenderTexture.active = rt; var t = new Texture2D(1600, 900, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); t.Apply();
    var f = dir + n + ".png"; System.IO.File.WriteAllBytes(f, t.EncodeToPNG()); saida += f + "\n";
    RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t);
  }
  Object.DestroyImmediate(go); return saida;
}}
