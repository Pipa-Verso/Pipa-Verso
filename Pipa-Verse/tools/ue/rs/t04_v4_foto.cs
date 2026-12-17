// T04 v4: fotos em MODO DE EDIÇÃO (câmera temporária HideAndDontSave, apagada no fim). ARG = pasta (antes_v3 | depois_v3 | original)
// "original": mostra temporariamente a malha ORIGINAL (Guias_meio_fio_semPlacas, de antes do T04) e esconde os muros novos; desfaz no fim, NÃO salva.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  const string ARG = "@ARG@";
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
    ("V01_print37_mesmo_angulo", new Vector3(27f, 8.5f, -5.5f), new Vector3(36f, 3.5f, -9.5f)), ("V02_print38_topo_do_muro", new Vector3(30f, 7.5f, -7.55f), new Vector3(30f, 3f, -7.9f)),
    ("V03_passagem_oeste_dentro", new Vector3(27f, 5.2f, 4f), new Vector3(22.1f, 3.8f, 7.9f)), ("V04_passagem_oeste_fora", new Vector3(17.5f, 5.5f, 11f), new Vector3(22.1f, 3.8f, 7.9f)),
    ("V05_passagem_leste_dentro", new Vector3(47f, 5.2f, 12f), new Vector3(51.9f, 3.8f, 7.9f)), ("V06_passagem_leste_fora", new Vector3(55.8f, 4.9f, 9.6f), new Vector3(51.9f, 3.8f, 7.9f)),
    ("V07_ponta_do_muro_zoom", new Vector3(23.0f, 4.9f, 9.9f), new Vector3(22.1f, 4.1f, 8.7f)), ("V08_campinho_geral", new Vector3(37f, 24f, -16f), new Vector3(37f, 3f, 8f)),
    ("V11_hall_painel_borda", new Vector3(754.0f, 2.4f, 121.0f), new Vector3(756.55f, 2.0f, 123.1f)), ("V12_E12_vaso_G107", new Vector3(10.1f, 10.1f, 39.7f), new Vector3(8.9f, 9.4f, 41f)),
    ("V13_E12_largo", new Vector3(16f, 14f, 36f), new Vector3(9.5f, 9.4f, 41.5f)) };
  var lista = vistas.ToList();
  // canteiro da Arena com espaço livre em volta (escolha determinística, ignora os colisores dos próprios canteiros)
  var pais = GameObject.Find("ReeloCityBairros/Bairro_Arena/Paisagismo"); bool achou = false;
  if (pais) foreach (Transform t in pais.transform) { if (achou || !t.name.StartsWith("Canteiro_palma")) continue; var r = t.GetComponent<Renderer>(); var cc0 = r.bounds.center;
    foreach (var d in new[] { new Vector3(1, 0, 1), new Vector3(-1, 0, 1), new Vector3(1, 0, -1), new Vector3(-1, 0, -1) }) { var dn = d.normalized; var cam = cc0 + dn * 2.6f + Vector3.up * 1.3f;
      bool livre = !Physics.OverlapSphere(cam, 0.7f).Any(k => !k.name.StartsWith("Canteiro_palma")) && !Physics.RaycastAll(cam, (cc0 - cam).normalized, (cc0 - cam).magnitude).Any(h => !h.collider.name.StartsWith("Canteiro_palma") && !h.collider.name.StartsWith("Palmeira"));
      var cam2 = cc0 + new Vector3(d.x * r.bounds.extents.x, 0, d.z * r.bounds.extents.z) + dn * 0.8f + Vector3.up * 0.5f;
      if (!livre || Physics.OverlapSphere(cam2, 0.3f).Any(k => !k.name.StartsWith("Canteiro_palma"))) continue;
      lista.Add(("V09_canteiro_arena_" + t.name, cam, cc0)); lista.Add(("V10_canteiro_arena_quina_" + t.name, cam2, cc0 + new Vector3(d.x * r.bounds.extents.x, r.bounds.extents.y * 0.6f, d.z * r.bounds.extents.z))); achou = true; break; } }
  try {
    foreach (var (n, p, alvo) in lista) {
      go.transform.position = p; go.transform.LookAt(alvo);
      var rt = RenderTexture.GetTemporary(1600, 900, 24); c.targetTexture = rt; c.Render();
      RenderTexture.active = rt; var t = new Texture2D(1600, 900, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); t.Apply();
      var f = dir + n + ".png"; System.IO.File.WriteAllBytes(f, t.EncodeToPNG()); saida += f + "\n";
      RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t);
    }
  } finally { Object.DestroyImmediate(go); if (orig) Object.DestroyImmediate(orig); foreach (var r in esconder) r.enabled = true; }
  return saida;
}}
