// [20/10/2026] R2 — troca SÓ o kit (MalhaViaria/R2_Meiofio_Vila) pela versão nova de kit_vila_blocos.json (ex.: rejunte nas juntas).
// Não mexe em calçada/asfalto/sinalização (já aplicados pelo r2_trocar.cs). Usa os materiais R2 já criados. ARG simular|aplicar. Salva a cena.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic; using System.IO; using Newtonsoft.Json.Linq;
public static class Script {
  const string ARG = "aplicar";
  const string R2 = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/R2/";
  const string PA = "Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/R2/";
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var mv = GameObject.Find("ReeloCityBairros/MalhaViaria"); var cal = GameObject.Find("ReeloCityBairros/MalhaViaria/Calcadas"); var asf = GameObject.Find("ReeloCityBairros/MalhaViaria/Asfalto");
    var kit = new List<(string bloco, int lod, string mat, Mesh m)>();
    var k = JObject.Parse(File.ReadAllText(R2 + "unity/kit_vila_blocos.json"));
    foreach (var bkv in (JObject)k["blocos"]) foreach (var lkv in (JObject)bkv.Value) foreach (var mkv in (JObject)lkv.Value) { var g = (JObject)mkv.Value;
      var v = g["v"].Select(x => (float)x).ToArray(); var n = g["n"].Select(x => (float)x).ToArray(); var u = g["uv"].Select(x => (float)x).ToArray(); var T = g["t"].Select(x => (int)x).ToList();
      var V = new List<Vector3>(); var N = new List<Vector3>(); var U = new List<Vector2>();
      for (int i = 0; i < v.Length; i += 3) { V.Add(new Vector3(v[i], v[i + 1], v[i + 2])); N.Add(new Vector3(n[i], n[i + 1], n[i + 2])); } for (int i = 0; i < u.Length; i += 2) U.Add(new Vector2(u[i], u[i + 1]));
      var m = new Mesh { name = $"R2_{bkv.Key}_L{lkv.Key}_{mkv.Key}", indexFormat = V.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
      m.SetVertices(V); m.SetNormals(N); m.SetUVs(0, U); m.SetTriangles(T, 0); m.RecalculateTangents(); m.RecalculateBounds(); kit.Add((bkv.Key, int.Parse(lkv.Key), mkv.Key, m)); }
    var tl = new int[3]; foreach (var q in kit) tl[q.lod] += q.m.triangles.Length / 3;
    var log = $"kit: {kit.Select(q => q.bloco).Distinct().Count()} blocos, LOD0 {tl[0]} tri, LOD1 {tl[1]}, LOD2 {tl[2]}; ";
    var mats = new Dictionary<string, Material>();
    foreach (var nm in new[] { "R2_Guia", "R2_Sarjeta", "R2_Pneu" }) { var m = AssetDatabase.LoadAssetAtPath<Material>(PA + nm + ".mat"); if (!m) return "ERRO: falta " + nm + ".mat"; mats[nm] = m; }
    foreach (var mm in cal.GetComponent<MeshRenderer>().sharedMaterials.Concat(asf.GetComponent<MeshRenderer>().sharedMaterials)) if (mm && !mats.ContainsKey(mm.name)) mats[mm.name] = mm;
    if (ARG != "aplicar") return "SIMULADO: " + log;
    Mesh Grava(Mesh m) { string p = PA + m.name + ".asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(p)) AssetDatabase.DeleteAsset(p); AssetDatabase.CreateAsset(m, p); return m; }
    var velho = mv.transform.Find("R2_Meiofio_Vila"); if (velho) Object.DestroyImmediate(velho.gameObject);
    var pai = new GameObject("R2_Meiofio_Vila"); pai.transform.SetParent(mv.transform, false); var flags = GameObjectUtility.GetStaticEditorFlags(cal);
    foreach (var gb in kit.GroupBy(q => q.bloco)) { var bgo = new GameObject("R2_" + gb.Key); bgo.transform.SetParent(pai.transform, false); bgo.layer = cal.layer; GameObjectUtility.SetStaticEditorFlags(bgo, flags);
      var porLod = new List<Renderer>[3] { new List<Renderer>(), new List<Renderer>(), new List<Renderer>() };
      foreach (var (bloco, lod, mat, m) in gb) { Grava(m); var go = new GameObject(m.name); go.transform.SetParent(bgo.transform, false); go.layer = cal.layer; GameObjectUtility.SetStaticEditorFlags(go, flags);
        go.AddComponent<MeshFilter>().sharedMesh = m; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mats.TryGetValue(mat, out var mt) ? mt : mats["R2_Guia"];
        if (mat == "R2_Pneu") mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; else if (lod == 0) go.AddComponent<MeshCollider>().sharedMesh = m;
        porLod[lod].Add(mr); }
      var lg = bgo.AddComponent<LODGroup>(); lg.SetLODs(new[] { new LOD(0.30f, porLod[0].ToArray()), new LOD(0.10f, porLod[1].ToArray()), new LOD(0.012f, porLod[2].ToArray()) }); lg.RecalculateBounds(); }
    AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(cal.scene);
    return "APLICADO: " + log + " salva=" + EditorSceneManager.SaveScene(cal.scene);
  } }
