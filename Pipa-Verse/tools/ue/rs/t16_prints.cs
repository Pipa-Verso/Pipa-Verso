// t16 (02/12/2026): prints do EDITOR (fora do Play) das 3 pistas de skate depois de apagar os grafites. Abre a fonte, cria uma câmera
// temporária só para renderizar (destruída na hora; a cena NÃO é salva), mira nos lugares onde ficavam as pixações 9, 5 e 3 e numa vista geral.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Text; using System.Linq; using System.IO;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO";
  var cena = EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity", OpenSceneMode.Single);
  var sb = new StringBuilder(); string dir = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-02/16_grafites/prints/";
  var go = new GameObject("t16_cam_temp"); go.hideFlags = HideFlags.DontSave; var cam = go.AddComponent<Camera>(); cam.fieldOfView = 55; cam.nearClipPlane = 0.1f; cam.farClipPlane = 400;
  var rt = new RenderTexture(1600, 900, 24); cam.targetTexture = rt;
  // pontos locais (malha SM_Pix, mesma origem da PF) e para onde a face olha
  var alvos = new (string n, Vector3 p, Vector3 d)[] { ("pix9", new Vector3(10.75f, 0.3f, -9.004f), Vector3.back), ("pix5_macaco", new Vector3(-6.5f, 0.26f, -11.004f), Vector3.back), ("pix3_tag", new Vector3(-16.1f, 0.62f, 0f), Vector3.left) };
  foreach (var pf in cena.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).Where(t => t.name.StartsWith("PF_pista_skate_"))) {
    sb.AppendLine(pf.name + " SM_Pix=" + (pf.GetComponentsInChildren<Transform>(true).Any(t => t.name == "SM_Pix_PISTA_SkateReelo")));
    var vistas = alvos.Select(a => (a.n, pf.TransformPoint(a.p), pf.TransformDirection(a.d))).ToList();
    var c = pf.TransformPoint(new Vector3(-2f, 0.5f, -5f)); vistas.Add(("geral", c, pf.TransformDirection(new Vector3(-1, 0, -1).normalized) * 3.5f));
    foreach (var (n, p, d) in vistas) {
      var dist = n == "geral" ? 7f : 4.5f; cam.transform.position = p + d * dist + Vector3.up * (n == "geral" ? 9f : 1.4f); cam.transform.LookAt(p);
      cam.Render(); RenderTexture.active = rt; var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply(); RenderTexture.active = null;
      var arq = dir + "t16_depois_" + pf.name.Replace("PF_pista_skate_", "") + "_" + n + ".png"; File.WriteAllBytes(arq, tex.EncodeToPNG()); Object.DestroyImmediate(tex); sb.AppendLine("  " + arq);
    }
  }
  cam.targetTexture = null; Object.DestroyImmediate(go); rt.Release(); Object.DestroyImmediate(rt);
  sb.AppendLine("cena suja=" + cena.isDirty + " (não salva)");
  return sb.ToString(); } }
