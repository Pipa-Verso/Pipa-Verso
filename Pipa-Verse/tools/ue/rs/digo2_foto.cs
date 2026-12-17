// 30/10/2026 — fotos do prefab do Digo novo (fora do Play, cena de prévia): os 4 conjuntos de frente e de lado, e o mesmo com
// os braços abaixados (osso do braço girado), para conferir o encaixe das malhas no esqueleto padrão.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.IO; using System.Linq; using PipaVerse.Avatares;
public static class Script {
  const string SAI = "D:/Pipa Verse/Pipa-Verse/tools/digo_genies/fotos/";
  public static string Run() {
    if (EditorApplication.isPlaying) return "Play: nada feito";
    var pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PipaVerse/Resources/DigoGenies2/Digo_genies2.prefab");
    var cena = EditorSceneManager.NewPreviewScene();
    string r = "";
    try {
      var luz = new GameObject("luz"); SceneManager_Mover(luz, cena); var l = luz.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1.3f;
      luz.transform.rotation = Quaternion.Euler(35, 150, 0);
      var camGo = new GameObject("cam"); SceneManager_Mover(camGo, cena);
      var cam = camGo.AddComponent<Camera>(); cam.scene = cena; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.55f, 0.62f, 0.7f);
      cam.fieldOfView = 30; cam.nearClipPlane = 0.05f;
      var rt = new RenderTexture(900, 1200, 24); cam.targetTexture = rt;
      var linha = new Texture2D(900 * 4, 1200, TextureFormat.RGB24, false);
      foreach (var braco in new[] { false, true })
      foreach (var lado in new[] { 0f, 90f }) {
        for (int n = 0; n < 4; n++) {
          var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, cena);
          var dd = go.GetComponent<DigoRoupaDoDia>(); dd.fixo = n;
          for (int i = 0; i < dd.conjuntos.Count; i++) foreach (var o in dd.conjuntos[i].objetos) o.SetActive(false);
          foreach (var o in dd.conjuntos[n].objetos) o.SetActive(true);
          var an = go.GetComponent<Animator>();
          if (braco) {
            foreach (var (b, s) in new[] { (HumanBodyBones.LeftUpperArm, 1f), (HumanBodyBones.RightUpperArm, -1f) }) {
              var t = an.GetBoneTransform(b); if (t) t.rotation = Quaternion.AngleAxis(s * 50f, go.transform.forward) * t.rotation;
            }
            foreach (var (b, s) in new[] { (HumanBodyBones.LeftLowerArm, 1f), (HumanBodyBones.RightLowerArm, -1f) }) {
              var t = an.GetBoneTransform(b); if (t) t.rotation = Quaternion.AngleAxis(-40f, go.transform.right) * t.rotation;
            }
            foreach (var b in new[] { HumanBodyBones.LeftUpperLeg }) { var t = an.GetBoneTransform(b); if (t) t.rotation = Quaternion.AngleAxis(-35f, go.transform.right) * t.rotation; }
            foreach (var b in new[] { HumanBodyBones.LeftLowerLeg }) { var t = an.GetBoneTransform(b); if (t) t.rotation = Quaternion.AngleAxis(60f, go.transform.right) * t.rotation; }
          }
          var rs = go.GetComponentsInChildren<Renderer>().Where(x => x.gameObject.activeInHierarchy).ToArray();
          foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>()) smr.updateWhenOffscreen = true;
          var b0 = rs[0].bounds; foreach (var x in rs) b0.Encapsulate(x.bounds);
          var c = b0.center; float h = b0.size.y;
          var dir = Quaternion.Euler(0, 180f + lado, 0) * Vector3.forward;
          cam.transform.position = c - dir * (h * 2.0f); cam.transform.LookAt(c);
          cam.Render();
          RenderTexture.active = rt; var tx = new Texture2D(900, 1200, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, 900, 1200), 0, 0); tx.Apply();
          linha.SetPixels(900 * n, 0, 900, 1200, tx.GetPixels()); Object.DestroyImmediate(tx); RenderTexture.active = null;
          if (n == 0 && lado == 0 && !braco) r += $"altura {h:0.000} m centro {c} ";
          Object.DestroyImmediate(go);
        }
        File.WriteAllBytes(SAI + $"unity_prefab_{(braco ? "pose" : "repouso")}_{(lado == 0 ? "frente" : "lado")}.png", linha.EncodeToPNG());
      }
      Object.DestroyImmediate(rt);
    } finally { EditorSceneManager.ClosePreviewScene(cena); }
    return "OK " + r;
  }
  static void SceneManager_Mover(GameObject g, UnityEngine.SceneManagement.Scene s) => UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(g, s);
}
