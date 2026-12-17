// [20/10/2026] T6 — foto do EDITOR (fora do Play; câmera temporária HideAndDontSave, destruída no fim, nada é salvo na cena).
// ARG = "nome;cx;cy;cz;tx;ty;tz" (posição da câmera e alvo). Saída: tools/agentes_20-10/T6_laje_lixo/fotos/<nome>.png
using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play — proibido câmera temporária";
  var I = System.Globalization.CultureInfo.InvariantCulture; var a = "depois_0632_arvore;95;14;314;96;6.3;325".Split(';');
  var c = new Vector3(float.Parse(a[1], I), float.Parse(a[2], I), float.Parse(a[3], I)); var t = new Vector3(float.Parse(a[4], I), float.Parse(a[5], I), float.Parse(a[6], I));
  var go = new GameObject("T6_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave;
  var cam = go.AddComponent<Camera>(); cam.fieldOfView = 55; cam.nearClipPlane = 0.1f; cam.farClipPlane = 600;
  go.transform.position = c; go.transform.LookAt(t);
  var rt = new RenderTexture(1280, 800, 24); cam.targetTexture = rt; cam.Render();
  RenderTexture.active = rt; var tex = new Texture2D(1280, 800, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1280, 800), 0, 0); tex.Apply(); RenderTexture.active = null;
  var dir = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T6_laje_lixo/fotos/"; System.IO.Directory.CreateDirectory(dir);
  System.IO.File.WriteAllBytes(dir + a[0] + ".png", tex.EncodeToPNG());
  cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tex); Object.DestroyImmediate(go);
  return "foto " + a[0];
} }
