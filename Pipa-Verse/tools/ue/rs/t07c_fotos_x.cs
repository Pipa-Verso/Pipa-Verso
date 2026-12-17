using UnityEngine; using UnityEditor; using System.Globalization; using System.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO play";
  // vistas em perspectiva (câmera temporária HideAndDontSave, apagada no fim) + tempo médio de render (10x, com leitura de pixels)
  var partes = "v3depois|print_igual;578;3;126;584;2;30|print_avenida;562;2.2;20;590;3.5;60|print_calcada;575;1.7;-20;583;2.5;40|leste_avenida;996;2;55;982;3;120|leste_avenida_sul;995;2;125;980;3;60|leste_viela;950;1.8;-40;951;2.5;40|sudeste_rua;921;2;-40;930;2.5;-85|sul_leste_alto;950;35;-135;945;0;-60|sudoeste;570;2;-128;600;3;-100|praca_alto;560;45;150;640;0;60|praca_leste_alto;1020;45;20;950;0;80|praca_sul_alto;760;40;-150;760;0;-60".Split('|'); string pre = partes[0]; string saida = "";
  var go = new GameObject("t07_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var c = go.AddComponent<Camera>();
  var main = Camera.main; if (main) c.CopyFrom(main); c.fieldOfView = 60; c.nearClipPlane = 0.2f; c.farClipPlane = 1500; c.enabled = false;
  var t = new Texture2D(1920, 1080, TextureFormat.RGB24, false); var rt = RenderTexture.GetTemporary(1920, 1080, 24); c.targetTexture = rt;
  for (int k = 1; k < partes.Length; k++) { var v = partes[k].Split(';'); float F(int i) => float.Parse(v[i], CultureInfo.InvariantCulture);
    go.transform.position = new Vector3(F(1), F(2), F(3)); go.transform.LookAt(new Vector3(F(4), F(5), F(6)));
    c.Render(); RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); RenderTexture.active = null;
    var sw = System.Diagnostics.Stopwatch.StartNew(); for (int r = 0; r < 10; r++) { c.Render(); RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, 4, 4), 0, 0); RenderTexture.active = null; } double ms = sw.Elapsed.TotalMilliseconds / 10;
    c.Render(); RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); t.Apply(); RenderTexture.active = null;
    var f = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T07_quadra_vazia/v3/provas/" + pre + "_" + v[0] + ".jpg";
    System.IO.File.WriteAllBytes(f, t.EncodeToJPG(90)); saida += $"{v[0]} render={ms:F1}ms\n"; }
  c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t); Object.DestroyImmediate(go);
  var rs = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None); saida += $"renderers_ativos_cena={rs.Count(r => r.enabled)}";
  return saida;
}}
