// Pedido 06/12/2026 (postes): fotos de ANTES a partir da cópia da cena de antes (antes/ReeloCity_antes_p06_<md5>.unity).
// Copia para Assets/PipaVerse/Cenas/_tmp_p06_antes.unity, abre (Single), tira as fotos (p06_fotos.cs com prefixo "antes"),
// reabre a ReeloCity e APAGA a cópia temporária (AssetDatabase.DeleteAsset). Fora do Play, com a trava do Unity.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement; using System.IO; using System.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return "RECUSADO: cena com mudança por gravar";
  var D = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-06/postes/";
  var copia = Directory.GetFiles(D + "antes", "ReeloCity_antes_p06_*.unity").First();
  const string TMP = "Assets/PipaVerse/Cenas/_tmp_p06_antes.unity";
  File.Copy(copia, Path.GetFullPath(TMP), true); AssetDatabase.ImportAsset(TMP);
  string r;
  try {
    EditorSceneManager.OpenScene(TMP, OpenSceneMode.Single);
    File.WriteAllText(D + "p06_fotos_modo.txt", "antes");
    r = Fotos(D);
  } finally {
    EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity", OpenSceneMode.Single);
    AssetDatabase.DeleteAsset(TMP);
  }
  return r + "; temporária apagada: " + !File.Exists(Path.GetFullPath(TMP));
}
  static string Fotos(string D) {
    var dir = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/build-2026-12-06/"; Directory.CreateDirectory(dir);
    var ci = System.Globalization.CultureInfo.InvariantCulture; int n = 0;
    float Chao(float x, float z) { return 0f; }   // chão da cidade em y≈0 (bases dos postes no censo: 0,15/0,08/-0,08); igual antes e depois
    Physics.SyncTransforms();
    foreach (var l in File.ReadAllLines(D + "p06_fotos.txt")) {
      var a = l.Split(';'); if (a.Length < 8) continue;
      float F(int i) => float.Parse(a[i], ci);
      var eye = new Vector3(F(1), 0, F(2)); var alvo = new Vector3(F(4), 0, F(5)); alvo.y = Chao(alvo.x, alvo.z) + F(6); eye.y = alvo.y - F(6) + F(3);   // altura pelo chão do alvo (o raio no lugar do olho pode bater em telhado)
      var go = new GameObject("_p06_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var cam = go.AddComponent<Camera>();
      go.transform.position = eye; go.transform.rotation = Quaternion.LookRotation(alvo - eye, Vector3.up);
      cam.fieldOfView = F(7); cam.nearClipPlane = 0.05f; cam.farClipPlane = 2500; cam.clearFlags = CameraClearFlags.Skybox;
      int W = 1600, H = 900; var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32); rt.antiAliasing = 4; cam.targetTexture = rt; cam.Render();
      RenderTexture.active = rt; var tx = new Texture2D(W, H, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, W, H), 0, 0); tx.Apply(); RenderTexture.active = null;
      File.WriteAllBytes(dir + "postes_antes_" + a[0] + ".png", tx.EncodeToPNG()); cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tx); Object.DestroyImmediate(go); n++;
    }
    return "fotos antes " + n;
  }
}
