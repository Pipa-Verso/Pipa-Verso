// 05/12/2026: na CÓPIA PipaVerse-Web (editor aberto com -force-d3d11, fora do Play), abre só as cenas de setor do lago e
// renderiza o chão (TerrenoMistura) com uma câmera temporária de edição — nada é salvo. Fotos em
// tools/pedidos_2026-12-04/build_perfeita/terreno_fix/<prefixo>_*.png. Prefixo: arquivo terreno_fix/prefixo.txt.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.IO; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var D = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-04/build_perfeita/terreno_fix/";
  var pre = File.Exists(D + "prefixo.txt") ? File.ReadAllText(D + "prefixo.txt").Trim() : "teste";
  var sb = new StringBuilder("api " + SystemInfo.graphicsDeviceType + "\n");
  string[] cenas = { "Perto_-2_-4", "Perto_-2_-3", "Perto_-1_-4", "Perto_-1_-3", "Perto_0_-4", "Perto_0_-3", "Perto_-3_-4", "Perto_-3_-3" };
  bool primeira = true;
  foreach (var c in cenas) {
    var p = "Assets/WebGerado/Setores/Cenas/" + c + ".unity"; if (!File.Exists("D:/Pipa Verse/PipaVerse-Web/" + p)) continue;
    EditorSceneManager.OpenScene(p, primeira ? OpenSceneMode.Single : OpenSceneMode.Additive); primeira = false;
  }
  foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => r.name.StartsWith("Chao_")).Take(12))
    sb.Append($"{r.name} en={r.enabled} ativo={r.gameObject.activeInHierarchy} mat={(r.sharedMaterial ? r.sharedMaterial.shader.name + " suportado=" + r.sharedMaterial.shader.isSupported : "-")} caixa={r.bounds.center:F0}\n");
  var luz = new GameObject("_lago_luz_tmp"); luz.hideFlags = HideFlags.HideAndDontSave; var l = luz.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1.3f; luz.transform.rotation = Quaternion.Euler(45, 30, 0);
  void Foto(string nome, Vector3 olho, Vector3 alvo) {
    var go = new GameObject("_lago_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var cam = go.AddComponent<Camera>();
    go.transform.position = olho; go.transform.rotation = Quaternion.LookRotation(alvo - olho, Vector3.up);
    cam.fieldOfView = 60; cam.nearClipPlane = 0.05f; cam.farClipPlane = 1500; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.magenta;
    int W = 1200, H = 675; var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32); cam.targetTexture = rt; cam.Render();
    RenderTexture.active = rt; var tx = new Texture2D(W, H, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, W, H), 0, 0); tx.Apply(); RenderTexture.active = null;
    File.WriteAllBytes(D + pre + "_" + nome + ".png", tx.EncodeToPNG()); cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tx); Object.DestroyImmediate(go);
  }
  Foto("alto", new Vector3(-60, 4, -150), new Vector3(-112, -2, -228));
  Foto("perto", new Vector3(-75, 2, -170), new Vector3(-80, -1, -180));
  Foto("cima", new Vector3(-80, 60, -170), new Vector3(-80, 0, -171));
  Object.DestroyImmediate(luz);
  File.WriteAllText(D + pre + "_info.txt", sb.ToString());
  return sb.ToString();
} }
