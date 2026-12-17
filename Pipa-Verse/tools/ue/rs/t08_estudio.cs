using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Text;
// T08 21/10: SÓ LÊ. "Estúdio" em modo de edição: cada tipo de planta/árvore da cidade é desenhado SOZINHO (cópia temporária HideAndDontSave,
// longe do mapa, apagada no fim — nada vai para a cena) e fotografado inteiro + de perto, para dar o veredito low poly de cada tipo.
public static class Script {
  const string OUT = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T08_flores_lowpoly/fotos/estudio/";
  static readonly string[] NOMES = { "LIB_Arvore_media", "LIB_Arvore_media_escuro", "LIB_Arvore_media_claro", "LIB_Arvore_media2", "LIB_Arvore_media2_escuro", "LIB_Arvore_media2_claro",
    "LIB_Arvore_grande", "LIB_Arvore_grande_escuro", "LIB_Arvore_grande_claro", "LIB_ArvoreGLB_3", "LIB_ArvoreGLB_4", "LajeNova_v2_LN_Vegetacao", "Arvores", "Ruas_ligacao",
    "ArvGLB_folhas", "PalmeiraAsset", "LIB_Arbusto_A", "LIB_Arbusto_B", "LIB_Arbusto_B.001", "Bosque", "LIB_Flores_2", "LIB_Flores_3", "Vegetacao",
    "R3_planta_monstera", "R3_planta_strelitzia", "R3_planta_dypsis", "floreira_190_105", "floreira_160_105", "floreira_190_82", "PlantaGLB_monstera_lite", "PlantaGLB_dypsis",
    "PlantaGLB_yucca_lite", "PlantaGLB_strelitzia_lite", "PlantaGLB_fejka", "malha_palma", "malha_folhagem", "malha_arbusto" };
  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO: play/compilando";
    System.IO.Directory.CreateDirectory(OUT);
    foreach (var velha in Resources.FindObjectsOfTypeAll<GameObject>().Where(x => x && x.name.StartsWith("t08_tmp")).ToList()) Object.DestroyImmediate(velha);
    var fonte = new Dictionary<string, (Mesh, Material[])>();
    foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { var mf = r.GetComponent<MeshFilter>(); if (mf && mf.sharedMesh && NOMES.Contains(mf.sharedMesh.name) && !fonte.ContainsKey(mf.sharedMesh.name)) fonte[mf.sharedMesh.name] = (mf.sharedMesh, r.sharedMaterials); }
    foreach (var fl in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(x => x && x.GetType().Name == "FlorestaReelo")) {
      var so = new SerializedObject(fl); var mod = so.FindProperty("Modelos");
      for (int q = 0; q < mod.arraySize; q++) { var e = mod.GetArrayElementAtIndex(q); var p = e.FindPropertyRelative("Perto").objectReferenceValue as Mesh; if (!p || fonte.ContainsKey("Floresta_" + p.name)) continue;
        var mp = e.FindPropertyRelative("Materiais"); var ms = new Material[mp.arraySize]; for (int k = 0; k < ms.Length; k++) ms[k] = mp.GetArrayElementAtIndex(k).objectReferenceValue as Material; fonte["Floresta_" + p.name] = (p, ms); } }
    var cgo = new GameObject("t08_tmp_cam"); cgo.hideFlags = HideFlags.HideAndDontSave; var c = cgo.AddComponent<Camera>(); c.enabled = false; c.fieldOfView = 40; c.nearClipPlane = 0.05f; c.farClipPlane = 200;
    c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0.55f, 0.66f, 0.78f);
    var obj = new GameObject("t08_tmp_obj"); obj.hideFlags = HideFlags.HideAndDontSave; var omf = obj.AddComponent<MeshFilter>(); var omr = obj.AddComponent<MeshRenderer>();
    var sb = new StringBuilder(); var origem = new Vector3(0, 2500, 0); obj.transform.position = origem;
    try {
      foreach (var kv in fonte) {
        omf.sharedMesh = kv.Value.Item1; omr.sharedMaterials = kv.Value.Item2; var b = omr.bounds; float R = b.extents.magnitude;
        float d = R / Mathf.Tan(20f * Mathf.Deg2Rad) * 1.05f;
        Foto(c, b.center + new Vector3(0.7f, 0.25f, -0.7f).normalized * d, b.center, OUT + kv.Key + "_inteiro.png");
        // de perto: 1,6 m da borda da copa/folhagem, na altura de 70% do objeto
        var alvo = new Vector3(b.center.x, b.min.y + b.size.y * 0.7f, b.center.z); var dir = new Vector3(0.7f, 0.1f, -0.7f).normalized;
        Foto(c, alvo + dir * (Mathf.Max(b.extents.x, b.extents.z) + 1.6f), alvo, OUT + kv.Key + "_perto.png");
        int tris = 0; for (int s = 0; s < kv.Value.Item1.subMeshCount; s++) tris += (int)kv.Value.Item1.GetIndexCount(s) / 3;
        sb.AppendLine($"{kv.Key}\ttris={tris}\tbounds={b.size:F2}\tmats={string.Join(",", kv.Value.Item2.Select(m => m ? m.name : "null"))}");
      }
    } finally { RenderTexture.active = null; Object.DestroyImmediate(obj); Object.DestroyImmediate(cgo); }
    System.IO.File.WriteAllText(OUT + "_lista.txt", sb.ToString()); return "ok " + fonte.Count;
  }
  static void Foto(Camera c, Vector3 pos, Vector3 alvo, string f) {
    c.transform.position = pos; c.transform.LookAt(alvo);
    var rt = RenderTexture.GetTemporary(900, 700, 24); c.targetTexture = rt; c.Render(); RenderTexture.active = rt;
    var t = new Texture2D(900, 700, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 900, 700), 0, 0); t.Apply();
    System.IO.File.WriteAllBytes(f, t.EncodeToPNG()); RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t);
  }
}
