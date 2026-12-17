using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
// T08 21/10: SÓ LÊ — fotos em modo de edição (câmera temporária apagada no fim) das árvores low poly, ANTES/DEPOIS da troca.
// Mesmas câmeras sempre (posições fixas). Prefixo trocado por sed: depois = antes | depois
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO: play/compilando";
  const string OUT = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T08_flores_lowpoly/fotos/arvores/";
  System.IO.Directory.CreateDirectory(OUT);
  var go = new GameObject("t08_tmp_cam_arv"); go.hideFlags = HideFlags.HideAndDontSave; var c = go.AddComponent<Camera>(); c.enabled = false; c.fieldOfView = 50; c.nearClipPlane = 0.1f; c.farClipPlane = 500;
  var vistas = new (string, Vector3, Vector3, float)[] {
    ("praca_larga", new Vector3(795, 8, 95), new Vector3(803, 0, 108), 40),
    ("arvore_002_perto", new Vector3(700.5f, 3.2f, -38.5f), new Vector3(709.84f, 6.5f, -30.84f), 55),
    ("arvore_027_inteira", new Vector3(866, 4, 52), new Vector3(884.52f, 6, 64.64f), 50),
    ("arvore_005_copa_de_baixo", new Vector3(690, 1.7f, -25), new Vector3(695.32f, 7, -20.72f), 60),
    ("rua_centro_arvore_379", new Vector3(290, 3, 356), new Vector3(299.96f, 3.5f, 364.9f), 50),
    ("rua_lateral_oeste_016", new Vector3(166, 2.5f, 251), new Vector3(173.7f, 3, 259), 50) };
  string s = "";
  try {
    foreach (var (n, p, a, fov) in vistas) {
      c.fieldOfView = fov; go.transform.position = p; go.transform.LookAt(a);
      var rt = RenderTexture.GetTemporary(1400, 900, 24); c.targetTexture = rt; c.Render(); RenderTexture.active = rt;
      var t = new Texture2D(1400, 900, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1400, 900), 0, 0); t.Apply();
      var f = OUT + "depois_" + n + ".png"; System.IO.File.WriteAllBytes(f, t.EncodeToPNG()); s += f + "\n";
      RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t);
    }
  } finally { RenderTexture.active = null; Object.DestroyImmediate(go); }
  return s;
}}
