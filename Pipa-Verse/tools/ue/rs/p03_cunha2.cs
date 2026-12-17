// 24/11/2026 (P03): FORA do Play — de onde vêm as "ripas em cunha" que aparecem sobre o Banco_passeio_012 na foto da cena?
// Mesma câmera da foto (editor_fotos/Banco_passeio_012_perto), com as 9 células abertas: A) tudo; B) sem o banco (renderer desligado);
// C) só o banco e o chão; D) tudo, mas com o LODGroup do banco desligado; E) tudo, com o banco sem sombra. Nada é gravado.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement; using System.Linq; using System.Text;
public static class Script {
  const string P = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-23/p03_bancos/cunha/";
  public static string Run() {
    System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
    if (EditorApplication.isPlaying) return "em Play";
    for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return "cena suja aberta";
    var nuc = EditorSceneManager.OpenScene("Assets/PipaVerse/Gerado/Cidade/ReeloCity.unity", OpenSceneMode.Single);
    for (int dx = -1; dx <= 1; dx++) for (int dz = -1; dz <= 1; dz++) { var cam_ = $"Assets/PipaVerse/Gerado/Cidade/Setores/Perto_{13 + dx}_{1 + dz}.unity";
      if (System.IO.File.Exists("D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/" + cam_)) EditorSceneManager.OpenScene(cam_, OpenSceneMode.Additive); }
    var c = SceneManager.GetSceneByName("Perto_13_1");
    var b = c.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).First(t => t.name == "Banco_passeio_012").gameObject;
    var mr = b.GetComponent<MeshRenderer>(); var lg = b.GetComponent<LODGroup>();
    var camGo = new GameObject("p03_cam_tmp"); var cam = camGo.AddComponent<Camera>(); cam.fieldOfView = 60f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 600f;
    var rt = new RenderTexture(1600, 900, 24); cam.targetTexture = rt;
    var bb = mr.bounds; var fr = new Vector3(b.transform.forward.x, 0, b.transform.forward.z).normalized; var lado = Vector3.Cross(Vector3.up, fr).normalized;
    float tam = Mathf.Max(bb.size.x, bb.size.z, bb.size.y);
    var olhoXZ = new Vector3(bb.center.x, 0, bb.center.z) + fr * (1.6f + tam * 0.9f) + lado * 0.8f;
    float chao = Physics.Raycast(olhoXZ + Vector3.up * 60f, Vector3.down, out var h, 120f, ~0, QueryTriggerInteraction.Ignore) ? h.point.y : b.transform.position.y;
    cam.transform.position = new Vector3(olhoXZ.x, chao + 1.6f, olhoXZ.z); cam.transform.LookAt(bb.center);
    var sb = new StringBuilder($"camera {cam.transform.position} olhando {bb.center}\n");
    void Foto(string n) { cam.Render(); RenderTexture.active = rt; var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply(); RenderTexture.active = null;
      System.IO.File.WriteAllBytes(P + "contexto_" + n + ".png", tex.EncodeToPNG()); Object.DestroyImmediate(tex); }
    Foto("A_tudo");
    mr.enabled = false; Foto("B_sem_banco"); mr.enabled = true;
    // C: só o banco + chão — desliga todos os outros renderizadores que cruzam um raio da câmera até o banco
    var todos = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
    var desl = todos.Where(r => r != mr && r.enabled && r.bounds.size.y > 0.15f && r.bounds.Intersects(new Bounds(bb.center, bb.size + Vector3.one * 3f))).ToList();
    foreach (var r in desl) { r.enabled = false; sb.AppendLine($"perto do banco (desligado em C): {r.name} cena={r.gameObject.scene.name} tipo={r.GetType().Name} limites={r.bounds.center}±{r.bounds.extents}"); }
    Foto("C_so_banco"); foreach (var r in desl) r.enabled = true;
    if (lg) { lg.enabled = false; Foto("D_sem_lodgroup"); lg.enabled = true; }
    var sc = mr.shadowCastingMode; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; Foto("E_banco_sem_sombra"); mr.shadowCastingMode = sc;
    cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(camGo);
    System.IO.File.WriteAllText(P + "contexto.txt", sb.ToString());
    EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/Abertura.unity", OpenSceneMode.Single);
    return sb.ToString().Replace("\n", " | ");
  }
}
