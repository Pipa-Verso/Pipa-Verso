// T09 (21/10): fotos em modo de edição do campão da Praça do Vento (câmera temporária, apagada no fim). ARG = prefixo (antes/depois)
using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var go = new GameObject("t09_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var c = go.AddComponent<Camera>();
  c.fieldOfView = 55; c.nearClipPlane = 0.1f; c.farClipPlane = 900;
  string saida = ""; float y0 = 0.4f;
  if (Physics.Raycast(new Vector3(775, 50, 36), Vector3.down, out var h, 100f)) y0 = h.point.y; saida += $"chao campao y={y0:F3} ({(h.collider ? h.collider.name : "-")})\n";
  var vistas = new (string, Vector3, Vector3)[] {
    ("como_print", new Vector3(745, y0 + 9f, 20), new Vector3(760, y0, 45)),
    ("perto_olho", new Vector3(760, y0 + 1.7f, 30), new Vector3(780, y0 + 0.2f, 40)),
    ("chao_1m", new Vector3(770, y0 + 1.2f, 36), new Vector3(772.5f, y0, 38)),
    ("alto_geral", new Vector3(775, y0 + 95f, -45), new Vector3(775, y0, 36)) };
  foreach (var (n, p, alvo) in vistas) {
    go.transform.position = p; go.transform.LookAt(alvo);
    var rt = RenderTexture.GetTemporary(1600, 900, 24); rt.antiAliasing = 1; c.targetTexture = rt; c.Render();
    RenderTexture.active = rt; var t = new Texture2D(1600, 900, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); t.Apply();
    var f = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T09_grama_praca/depois_" + n + ".png";
    System.IO.File.WriteAllBytes(f, t.EncodeToPNG()); saida += f + "\n";
    RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t);
  }
  Object.DestroyImmediate(go); return saida;
}}
