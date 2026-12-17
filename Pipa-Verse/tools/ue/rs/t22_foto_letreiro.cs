// T22: fotos em MODO DE EDIÇÃO do salão da barbearia (câmera temporária, apagada no fim). SÓ LEITURA da cena.
// ARG: prefixo|nome,px,py,pz,ax,ay,az,fov;nome2,...
using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
  var arg = "antes_unity|letreiro_geral,38.75,4.4,61.5,38.75,4.55,55.3,40;letreiro_perto,40.3,4.2,57.2,39.6,4.6,55.5,38".Split('|'); string pre = arg[0];
  var go = new GameObject("t22_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var c = go.AddComponent<Camera>();
  c.nearClipPlane = 0.05f; c.farClipPlane = 300; string saida = "";
  var ci = System.Globalization.CultureInfo.InvariantCulture;
  foreach (var v in arg[1].Split(';')) {
    var f = v.Split(','); float F(int i) => float.Parse(f[i], ci);
    go.transform.position = new Vector3(F(1), F(2), F(3)); go.transform.LookAt(new Vector3(F(4), F(5), F(6))); c.fieldOfView = F(7);
    int W = 1600, H = 1000;
    var rt = RenderTexture.GetTemporary(W, H, 24); c.targetTexture = rt; c.Render();
    RenderTexture.active = rt; var t = new Texture2D(W, H, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, W, H), 0, 0); t.Apply();
    var arq = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T22_barbearia_lowpoly/unity/" + pre + "_" + f[0] + ".png";
    System.IO.File.WriteAllBytes(arq, t.EncodeToPNG()); saida += arq + "\n";
    RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t);
  }
  Object.DestroyImmediate(go); return saida;
}}
