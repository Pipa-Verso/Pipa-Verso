// 06/12/2026 — calçadas do Centro: 4 fotos em MODO DE EDIÇÃO (fora do Play), câmera temporária só no editor, destruída no fim
// de cada foto (mesmo jeito do tools/ue/rs/arv_fotos3.cs). Só lê a cena; não grava nada em Assets nem salva a cena.
// Saída: production/qa/evidence/build-2026-12-06/calcada_centro_<fase>_<nome>.png  (fase = conteúdo de fotos_fase.txt: antes | depois)
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.IO;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var cena = EditorSceneManager.GetActiveScene();
  if (!cena.path.EndsWith("Cenas/ReeloCity.unity")) { if (cena.isDirty) return "ERRO: cena ativa suja " + cena.path; EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity", OpenSceneMode.Single); }
  var dir = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/build-2026-12-06/"; Directory.CreateDirectory(dir);
  // nome, olho (x,y,z), alvo (x,y,z), fov
  var fotos = new (string n, Vector3 o, Vector3 a, float fov)[] {
    ("1_quadra15_bulevar",   new Vector3(262f, 1.7f, 401.5f), new Vector3(300f, 0.15f, 388f), 60f),   // quadra 15 (a que estava sem calçada) vista do Bulevar
    ("2_quadra15_esquina_L", new Vector3(334f, 1.7f, 329.0f), new Vector3(318f, 0.15f, 345f), 60f),   // canto de dentro do L da quadra 15
    ("3_quadra16_guia",      new Vector3(412f, 1.1f, 400.5f), new Vector3(428f, 0.10f, 396.2f), 55f), // guia (meio-fio) da quadra 16 no Bulevar
    ("4_quadra7_guia",       new Vector3(300f, 1.1f, 311.5f), new Vector3(309f, 0.10f, 308.3f), 55f), // guia da quadra 7
    ("5_vala_quadra7_12",    new Vector3(284f, 1.7f, 302.5f), new Vector3(296f, 0.15f, 297.9f), 60f), // vala de asfalto velho entre as quadras 7 e 12
    ("6_vala_quadra8",       new Vector3(346.5f, 1.7f, 286f), new Vector3(343f, 0.15f, 296f), 60f),   // vala de asfalto velho na quadra 8
    ("7_topo_quadra15",      new Vector3(314f, 120f, 365.1f), new Vector3(314f, 0f, 365f), 0f),        // de cima (orto) — quadra 15
  };
  var fase = File.Exists("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-06/calcadas_centro/fotos_fase.txt") ? File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-06/calcadas_centro/fotos_fase.txt").Trim() : "depois";
  int n = 0;
  foreach (var f in fotos) {
    var go = new GameObject("_calcada_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var cam = go.AddComponent<Camera>();
    go.transform.position = f.o; go.transform.rotation = f.fov > 0 ? Quaternion.LookRotation(f.a - f.o, Vector3.up) : Quaternion.Euler(90, 0, 0);
    if (f.fov > 0) cam.fieldOfView = f.fov; else { cam.orthographic = true; cam.orthographicSize = 40f; } cam.nearClipPlane = 0.05f; cam.farClipPlane = 2500; cam.clearFlags = CameraClearFlags.Skybox;
    int W = 1600, H = 900; var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32); rt.antiAliasing = 4; cam.targetTexture = rt; cam.Render();
    RenderTexture.active = rt; var tx = new Texture2D(W, H, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, W, H), 0, 0); tx.Apply(); RenderTexture.active = null;
    File.WriteAllBytes(dir + "calcada_centro_" + fase + "_" + f.n + ".png", tx.EncodeToPNG());
    cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tx); Object.DestroyImmediate(go); n++;
  }
  return "fotos " + n;
} }
