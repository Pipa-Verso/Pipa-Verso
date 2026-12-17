// T04 v3: fotos em MODO DE EDIÇÃO (câmera temporária HideAndDontSave, apagada no fim). ARG = pasta (antes_v3 | depois_v3 | original)
// "original": mostra temporariamente a malha ORIGINAL (Guias_meio_fio_semPlacas, de antes do T04) e esconde os muros novos; desfaz no fim, NÃO salva.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  const string ARG = "v4_exp";
  var dir = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T04_muros/" + ARG + "/"; System.IO.Directory.CreateDirectory(dir);
  var esconder = new List<Renderer>(); GameObject orig = null;
  if (ARG == "original") {
    var raiz = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Muros_T04"); if (raiz) esconder.AddRange(raiz.GetComponentsInChildren<Renderer>().Where(r => r.enabled));
    var g = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Rua/Guias_meio_fio"); if (g) esconder.Add(g.GetComponent<Renderer>());
    foreach (var r in esconder) r.enabled = false;
    orig = new GameObject("t04_original_tmp"); orig.hideFlags = HideFlags.HideAndDontSave;
    orig.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/PipaVerse/Cenario/ReeloCity/SemPlacasPedra/Guias_meio_fio_semPlacas.asset");
    orig.AddComponent<MeshRenderer>().sharedMaterial = AssetDatabase.FindAssets("tri_pedra_ffffff_1_1_n t:Material").Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<Material>).First(m => m.name == "tri_pedra_ffffff_1_1_n");
  }
  var go = new GameObject("t04_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var c = go.AddComponent<Camera>(); c.fieldOfView = 55; c.nearClipPlane = 0.05f; c.farClipPlane = 800;
  string saida = "";
  var vistas = new (string, Vector3, Vector3)[] { ("E12_agora", new Vector3(10.1f, 10.1f, 39.7f), new Vector3(8.9f, 9.4f, 41f)), ("E12_largo", new Vector3(16f, 14f, 36f), new Vector3(9.5f, 9.4f, 41.5f)) };
  try {
    foreach (var (n, p, alvo) in vistas) {
      go.transform.position = p; go.transform.LookAt(alvo);
      var rt = RenderTexture.GetTemporary(1600, 900, 24); c.targetTexture = rt; c.Render();
      RenderTexture.active = rt; var t = new Texture2D(1600, 900, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); t.Apply();
      var f = dir + n + ".png"; System.IO.File.WriteAllBytes(f, t.EncodeToPNG()); saida += f + "\n";
      RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t);
    }
  } finally { Object.DestroyImmediate(go); if (orig) Object.DestroyImmediate(orig); foreach (var r in esconder) r.enabled = true; }
  return saida;
}}
