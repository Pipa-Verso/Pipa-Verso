// T04 v3: fotos em MODO DE EDIÇÃO (câmera temporária HideAndDontSave, apagada no fim). ARG = pasta (antes_v3 | depois_v3 | original)
// "original": mostra temporariamente a malha ORIGINAL (Guias_meio_fio_semPlacas, de antes do T04) e esconde os muros novos; desfaz no fim, NÃO salva.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  const string ARG = "depois_v3";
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
  var vistas = new (string, Vector3, Vector3)[] {
    ("E1_campinho_leste_dentro", new Vector3(45, 5.2f, 2), new Vector3(52, 3.6f, 8)), ("E2_campinho_oeste_dentro", new Vector3(29, 5.2f, 14), new Vector3(22, 3.6f, 8)),
    ("E3_campinho_geral", new Vector3(37, 22, -14), new Vector3(37, 3, 8)), ("E4_canteiro_relevo", new Vector3(30, 5.2f, -6), new Vector3(33, 4, -11.2f)),
    ("E5_canteiro_ponta", new Vector3(17.2f, 5.6f, -9.3f), new Vector3(19, 4.4f, -11.4f)), ("E6_P6_canto", new Vector3(-44.2f, 7.8f, -37.8f), new Vector3(-46.2f, 6.8f, -40.2f)),
    ("E7_P13_canto", new Vector3(12.2f, 15f, -93.8f), new Vector3(14.2f, 13.9f, -96.2f)), ("E8_platibanda_G82_dentro", new Vector3(22, 13.6f, 34), new Vector3(17.9f, 12f, 34)),
    ("E9_platibanda_G82_fora", new Vector3(13, 13.5f, 30), new Vector3(17.9f, 12f, 34)), ("E10_platibanda_G107", new Vector3(13, 11, 34), new Vector3(8.9f, 9.2f, 34)),
    ("E11_platibanda_G82_canto_sul", new Vector3(19.1f, 12.9f, 28.3f), new Vector3(17.9f, 12.2f, 27f)), ("E12_platibanda_G107_canto_norte", new Vector3(10.1f, 10.1f, 39.7f), new Vector3(8.9f, 9.4f, 41f)),
    ("E13_campinho_canto_so", new Vector3(23.4f, 5f, -6.6f), new Vector3(22.1f, 4.3f, -7.9f)), ("E14_campinho_leste_fora_alto", new Vector3(58, 11, 8), new Vector3(52, 3.6f, 8)) };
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
