// Pedido 11/12 item 16 (img14, CORRETOR): a saída oeste do Parque em z 403,4–410,45 (x 584,1–608,1, entre as duas beira-ruas) ficou sem calçada
// ao longo da rua (asfalto direto na grama). Gera as duas calçadas retas, no padrão das calçadas do Parque: piso Rua_Calcada a 0,15 (UV = mundo/2)
// e guia (face vertical Meio_fio.001 de 0,15 até −0,10) nas bordas compridas. Lado sul: z 402,1–403,4 (até a parede do Predio_042);
// lado norte: z 410,45–413,45 (até o asfalto da Rua_saida_W4). As pontas encostam nas beira-ruas (sem face). ARG = APLICAR
using UnityEngine; using UnityEditor; using System.Collections.Generic;
public static class Script {
  static List<Vector3> v = new List<Vector3>(); static List<Vector2> uv = new List<Vector2>(); static List<int> t0 = new List<int>(), t1 = new List<int>();
  static void Piso(float x0, float x1, float z0, float z1, float y) { int i = v.Count; foreach (var p in new[]{ new Vector3(x0,y,z0), new Vector3(x0,y,z1), new Vector3(x1,y,z1), new Vector3(x1,y,z0) }) { v.Add(p); uv.Add(new Vector2(p.x / 2f, p.z / 2f)); } t0.AddRange(new[]{i,i+1,i+2,i,i+2,i+3}); }
  // face ao longo de x em z, normal para +z (sinal 1) ou −z (−1)
  static void Guia(float x0, float x1, float z, float y, int sinal) { int i = v.Count; var a = new Vector3(x0,-0.10f,z); var b = new Vector3(x0,y,z); var c = new Vector3(x1,y,z); var d = new Vector3(x1,-0.10f,z);
    v.Add(a); v.Add(b); v.Add(c); v.Add(d); uv.Add(new Vector2(x0, -0.10f)); uv.Add(new Vector2(x0, y)); uv.Add(new Vector2(x1, y)); uv.Add(new Vector2(x1, -0.10f));
    if (sinal < 0) t1.AddRange(new[]{i,i+1,i+2,i,i+2,i+3}); else t1.AddRange(new[]{i,i+2,i+1,i,i+3,i+2}); }
  public static string Run() {
    var bei = GameObject.Find("ReeloCityBairros/Bairro_Parque/Calcadas_Parque_beirarua"); if ("@ARG@" != "APLICAR") return "beirarua " + (bei != null);
    const float Y = 0.15f;
    Piso(584.1f, 608.2f, 402.1f, 403.4f, Y); Guia(584.1f, 608.2f, 403.4f, Y, 1); Guia(584.1f, 608.2f, 402.1f, Y, -1);
    Piso(584.1f, 608.05f, 410.45f, 413.45f, Y); Guia(584.1f, 608.05f, 410.45f, Y, -1); Guia(584.1f, 608.05f, 413.45f, Y, 1);
    var m = new Mesh { name = "Calcada_saida_oeste_2026-12-11", subMeshCount = 2 }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t0, 0); m.SetTriangles(t1, 1); m.RecalculateNormals(); m.RecalculateBounds(); m.RecalculateTangents();
    const string A = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/Calcada_saida_oeste_2026-12-11.asset"; AssetDatabase.CreateAsset(m, A); AssetDatabase.SaveAssets(); var mm = AssetDatabase.LoadAssetAtPath<Mesh>(A);
    var g = new GameObject("Calcadas_Parque_saida_oeste"); g.transform.SetParent(bei.transform.parent, false); g.transform.position = Vector3.zero; g.transform.rotation = Quaternion.identity;
    g.layer = bei.layer; GameObjectUtility.SetStaticEditorFlags(g, GameObjectUtility.GetStaticEditorFlags(bei));
    g.AddComponent<MeshFilter>().sharedMesh = mm; g.AddComponent<MeshRenderer>().sharedMaterials = bei.GetComponent<Renderer>().sharedMaterials; g.AddComponent<MeshCollider>().sharedMesh = mm;
    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(bei.scene); return "criado " + g.name + " escala " + g.transform.lossyScale + " normais ok"; } }
