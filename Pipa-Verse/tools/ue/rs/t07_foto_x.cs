using UnityEngine; using UnityEditor; using System.Globalization;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO play";
  // foto em modo de edição: câmera temporária (HideAndDontSave), apagada no fim. depois|print;588;3.2;132;596;2;40|praca_norte;690;3.2;182;760;2;172|praca_alto;560;45;150;640;0;60|vila_alto;-60;40;130;-60;0;60|laje_n_alto;-60;40;420;-60;0;490|fachadas_rua_interna;624;3;95;600;3;85|print_perto;584;1.8;100;596;3;70 = prefixo|nome;px;py;pz;tx;ty;tz|...
  var partes = "depois|print;588;3.2;132;596;2;40|praca_norte;690;3.2;182;760;2;172|praca_alto;560;45;150;640;0;60|vila_alto;-60;40;130;-60;0;60|laje_n_alto;-60;40;420;-60;0;490|fachadas_rua_interna;624;3;95;600;3;85|print_perto;584;1.8;100;596;3;70".Split('|'); string pre = partes[0]; string saida = "";
  var go = new GameObject("t07_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var c = go.AddComponent<Camera>();
  c.fieldOfView = 60; c.nearClipPlane = 0.2f; c.farClipPlane = 1500;
  var main = Camera.main; if (main) { c.CopyFrom(main); c.fieldOfView = 60; c.farClipPlane = 1500; }
  for (int k = 1; k < partes.Length; k++) { var v = partes[k].Split(';'); float F(int i) => float.Parse(v[i], CultureInfo.InvariantCulture);
    go.transform.position = new Vector3(F(1), F(2), F(3)); go.transform.LookAt(new Vector3(F(4), F(5), F(6)));
    var rt = RenderTexture.GetTemporary(1920, 1080, 24); c.targetTexture = rt; c.Render();
    RenderTexture.active = rt; var t = new Texture2D(1920, 1080, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); t.Apply();
    var f = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T07_quadra_vazia/provas/" + pre + "_" + v[0] + ".jpg";
    System.IO.File.WriteAllBytes(f, t.EncodeToJPG(90)); saida += f + "\n";
    RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t); }
  Object.DestroyImmediate(go); return saida;
}}
