// 24/11/2026 (P03): FORA do Play — Banco_passeio_012 × Banco_027 (mesma malha "Mobiliario"?): dados do MeshFilter/MeshRenderer de
// cada um e foto de cada banco ISOLADO (câmera temporária com cullingMask numa camada só, fora do Play), de 4 lados. Nada é gravado.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement; using System.Linq; using System.Text;
public static class Script {
  const string P = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-23/p03_bancos/banco_isolado/";
  public static string Run() {
    System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
    if (EditorApplication.isPlaying) return "em Play";
    for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return "cena suja aberta";
    System.IO.Directory.CreateDirectory(P);
    EditorSceneManager.OpenScene("Assets/PipaVerse/Gerado/Cidade/ReeloCity.unity", OpenSceneMode.Single);
    var c = EditorSceneManager.OpenScene("Assets/PipaVerse/Gerado/Cidade/Setores/Perto_13_1.unity", OpenSceneMode.Additive);
    var sb = new StringBuilder();
    var camGo = new GameObject("p03_cam_tmp"); var cam = camGo.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.75f, 0.85f, 0.95f);
    cam.fieldOfView = 40f; var rt = new RenderTexture(1200, 800, 24); cam.targetTexture = rt; cam.cullingMask = 1 << 31;
    foreach (var nome in new[] { "Banco_027", "Banco_passeio_012", "Banco_passeio_013", "Banco_025" }) {
      var b = c.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).First(t => t.name == nome).gameObject;
      var mf = b.GetComponent<MeshFilter>(); var mr = b.GetComponent<MeshRenderer>(); var m = mf.sharedMesh;
      sb.AppendLine($"{nome}: malha={m.name} id={m.GetInstanceID()} caminho={AssetDatabase.GetAssetPath(m)} v={m.vertexCount} sub={m.subMeshCount} legível={m.isReadable} " +
        $"mats=[{string.Join(",", mr.sharedMaterials.Select(x => x ? x.name : "null"))}] esc={b.transform.lossyScale} rot={b.transform.eulerAngles} filhos={b.transform.childCount} " +
        $"limites_malha={m.bounds.center}±{m.bounds.extents} lightmap={mr.lightmapIndex} staticBatch={mr.isPartOfStaticBatch} additionalStreams={(mr.additionalVertexStreams ? mr.additionalVertexStreams.name : "-")}");
      int camada = b.layer; b.layer = 31;
      var ce = mr.bounds.center;
      for (int k = 0; k < 4; k++) {
        var dir = Quaternion.Euler(0, 45 + 90 * k, 0) * Vector3.forward;
        cam.transform.position = ce + dir * 3.2f + Vector3.up * 1.2f; cam.transform.LookAt(ce);
        cam.Render(); RenderTexture.active = rt; var tex = new Texture2D(1200, 800, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1200, 800), 0, 0); tex.Apply(); RenderTexture.active = null;
        System.IO.File.WriteAllBytes(P + $"{nome}_{k}.png", tex.EncodeToPNG()); Object.DestroyImmediate(tex);
      }
      b.layer = camada;
    }
    cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(camGo);
    System.IO.File.WriteAllText(P + "dados.txt", sb.ToString());
    EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/Abertura.unity", OpenSceneMode.Single);
    return sb.ToString().Replace("\n", " | ");
  }
}
