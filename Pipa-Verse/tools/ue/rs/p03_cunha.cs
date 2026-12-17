// 24/11/2026 (P03): FORA do Play — a "ripa em cunha" do Banco_passeio_012 é da própria malha ou de outra coisa?
// Fotografa, isolado (camada 31), de 12 direções: (a) o banco da cena; (b) uma CÓPIA nova (GameObject novo, mesma malha e materiais,
// sem LODGroup, no mesmo lugar e giro); (c) a cópia com giro 0. Lista os triângulos da malha no mundo com aresta > 1,9 m. Nada é gravado.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement; using System.Linq; using System.Text;
public static class Script {
  const string P = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-23/p03_bancos/cunha/";
  public static string Run() {
    System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
    if (EditorApplication.isPlaying) return "em Play";
    for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return "cena suja aberta";
    System.IO.Directory.CreateDirectory(P);
    EditorSceneManager.OpenScene("Assets/PipaVerse/Gerado/Cidade/ReeloCity.unity", OpenSceneMode.Single);
    var c = EditorSceneManager.OpenScene("Assets/PipaVerse/Gerado/Cidade/Setores/Perto_13_1.unity", OpenSceneMode.Additive);
    var b = c.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).First(t => t.name == "Banco_passeio_012").gameObject;
    var mf = b.GetComponent<MeshFilter>(); var mr = b.GetComponent<MeshRenderer>(); var m = mf.sharedMesh;
    var sb = new StringBuilder();
    // triângulos esticados (> 1,9 m de aresta): a malha do banco tem 1,8 m de comprimento
    var v = m.vertices;
    for (int s = 0; s < m.subMeshCount; s++) { var t = m.GetTriangles(s);
      for (int k = 0; k < t.Length; k += 3) { float a = Mathf.Max((v[t[k]] - v[t[k + 1]]).magnitude, (v[t[k + 1]] - v[t[k + 2]]).magnitude, (v[t[k]] - v[t[k + 2]]).magnitude);
        if (a > 1.85f) sb.AppendLine($"sub{s} tri {k / 3}: aresta {a:0.00} m {v[t[k]]} {v[t[k + 1]]} {v[t[k + 2]]}"); } }
    sb.AppendLine($"submalhas: {string.Join(" | ", Enumerable.Range(0, m.subMeshCount).Select(s => { var d = m.GetSubMesh(s); return $"{s}: first {d.firstVertex} n {d.vertexCount} base {d.baseVertex} idx {d.indexStart}+{d.indexCount}"; }))}");
    var copia = new GameObject("p03_copia_tmp"); copia.AddComponent<MeshFilter>().sharedMesh = m; var cr = copia.AddComponent<MeshRenderer>(); cr.sharedMaterials = mr.sharedMaterials;
    copia.transform.SetPositionAndRotation(b.transform.position + Vector3.right * 6f, b.transform.rotation);
    var copia0 = new GameObject("p03_copia0_tmp"); copia0.AddComponent<MeshFilter>().sharedMesh = m; var cr0 = copia0.AddComponent<MeshRenderer>(); cr0.sharedMaterials = mr.sharedMaterials;
    copia0.transform.SetPositionAndRotation(b.transform.position + Vector3.right * 12f, Quaternion.identity);
    var camGo = new GameObject("p03_cam_tmp"); var cam = camGo.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.75f, 0.85f, 0.95f);
    cam.fieldOfView = 40f; var rt = new RenderTexture(800, 500, 24); cam.targetTexture = rt; cam.cullingMask = 1 << 31;
    int[] camadas = { b.layer, copia.layer, copia0.layer };
    foreach (var (go, nome) in new[] { (b, "cena"), (copia, "copia"), (copia0, "copia_giro0") }) {
      go.layer = 31; var ce = go.GetComponent<Renderer>().bounds.center;
      for (int k = 0; k < 12; k++) {
        var dir = Quaternion.Euler(0, 30 * k, 0) * Vector3.forward;
        cam.transform.position = ce + dir * 3.0f + Vector3.up * 1.1f; cam.transform.LookAt(ce);
        cam.Render(); RenderTexture.active = rt; var tex = new Texture2D(800, 500, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 800, 500), 0, 0); tex.Apply(); RenderTexture.active = null;
        System.IO.File.WriteAllBytes(P + $"{nome}_{k:00}.png", tex.EncodeToPNG()); Object.DestroyImmediate(tex);
      }
      go.layer = 0;
    }
    cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(camGo); Object.DestroyImmediate(copia); Object.DestroyImmediate(copia0);
    System.IO.File.WriteAllText(P + "dados.txt", sb.ToString());
    EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/Abertura.unity", OpenSceneMode.Single);
    return sb.ToString().Replace("\n", " | ");
  }
}
