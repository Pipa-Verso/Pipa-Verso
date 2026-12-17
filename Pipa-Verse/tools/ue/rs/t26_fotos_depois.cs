// 21/10/2026 T26: fotos em modo de edição (fora do Play) — câmera temporária apagada no fim. ARG = prefixo (antes|depois)
using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var go = new GameObject("t26_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var c = go.AddComponent<Camera>();
  c.fieldOfView = 55; c.nearClipPlane = 0.2f; c.farClipPlane = 500; string saida = "";
  var vistas = new (string, Vector3, Vector3)[] {
    ("cunha_norte_alto", new Vector3(40, 20, 326), new Vector3(27, 6.3f, 337)),   // como o print 121405 (cunha + faixa de terra + calçada)
    ("cunha_norte_perto", new Vector3(30, 9.5f, 330), new Vector3(22, 6.3f, 337)),
    ("cunha_sul_alto", new Vector3(30, 20, 336), new Vector3(16, 6.3f, 325)),      // como o print 121359 (cunha do lado sul)
    ("cunha_sul_perto", new Vector3(24, 9.5f, 331), new Vector3(15, 6.3f, 325)),
  };
  foreach (var (n, p, alvo) in vistas) {
    go.transform.position = p; go.transform.LookAt(alvo);
    var rt = RenderTexture.GetTemporary(1600, 900, 24); c.targetTexture = rt; c.Render();
    RenderTexture.active = rt; var t = new Texture2D(1600, 900, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); t.Apply();
    var f = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T26_calcadas_malfeitas/fotos/depois_" + n + ".png";
    System.IO.File.WriteAllBytes(f, t.EncodeToPNG()); saida += f + "\n";
    RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t);
  }
  Object.DestroyImmediate(go); return saida; } }
