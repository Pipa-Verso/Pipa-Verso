// t35 12/11: fotos em MODO DE EDIÇÃO (fora do Play) — câmera temporária só no editor (padrão r1_fotos.cs), destruída no fim.
// Lista: tools/agentes_12-11/t35_cerca/@LISTA@  (nome;ex;ey;ez;tx;ty;tz;fov) -> t35_cerca/fotos/<nome>.png
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.IO; using System.Globalization;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t35_cerca/"; var dir = D + "fotos/"; Directory.CreateDirectory(dir);
  var cena = UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/PipaVerse/Cenas/ReeloCity.unity"); bool abri = false;
  if (!cena.isLoaded) { cena = EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity", OpenSceneMode.Additive); abri = true; }
  var ci = CultureInfo.InvariantCulture; int n = 0;
  foreach (var l in File.ReadAllLines(D + "@LISTA@")) {
    var a = l.Split(';'); if (a.Length < 8 || l.StartsWith("#")) continue; float F(int i) => float.Parse(a[i], ci);
    var eye = new Vector3(F(1), F(2), F(3)); var alvo = new Vector3(F(4), F(5), F(6));
    var go = new GameObject("_t35_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var cam = go.AddComponent<Camera>();
    go.transform.position = eye; go.transform.rotation = Quaternion.LookRotation(alvo - eye, Vector3.up); cam.fieldOfView = F(7);
    cam.nearClipPlane = 0.05f; cam.farClipPlane = 2500; cam.clearFlags = CameraClearFlags.Skybox;
    int W = 1600, H = 900; var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32); rt.antiAliasing = 4; cam.targetTexture = rt; cam.Render();
    RenderTexture.active = rt; var tx = new Texture2D(W, H, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, W, H), 0, 0); tx.Apply(); RenderTexture.active = null;
    File.WriteAllBytes(dir + a[0] + ".png", tx.EncodeToPNG()); cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tx); Object.DestroyImmediate(go); n++;
  }
  if (abri) EditorSceneManager.CloseScene(cena, true);
  return "fotos " + n;
} }
