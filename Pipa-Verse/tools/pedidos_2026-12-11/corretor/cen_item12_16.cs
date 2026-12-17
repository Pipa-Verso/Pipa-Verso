// Pedido 11/12 itens 12 e 16 (CORRETOR, 2ª volta). Mesmo gerador para as duas ruas de saída do Parque que ficaram sem calçada (asfalto direto
// na grama), no padrão das calçadas do Parque: piso Rua_Calcada a 0,15 (UV = mundo/2) e guia (Meio_fio.001, de 0,15 até −0,10) nas bordas
// compridas. As pontas encostam EXATAMENTE nas bordas medidas da Calcadas_Parque_beirarua (x 584,000 e 608,000; vértices lidos com c_vx.cs),
// sem vão nem sobreposição (a 1ª volta deixou 10 cm de vão em x 584,0–584,1 = fenda escura no item 16).
//  - item 16 (img14): rua z 403,4–410,45; calçada sul z 402,1–403,4 (até a parede do Predio_042), norte z 410,45–413,45.
//  - item 12 (img10): rua z 340,25–347,75 (asfalto medido); calçadas de 3 m: norte z 337,25–340,25, sul z 347,75–350,75.
// Apaga a calçada feita por engano na rua do Portão do Bosque Sul (Calcadas_Parque_rua_sul_bosque, que não é a rua da img10) e o asset dela.
// ARG = APLICAR
using UnityEngine; using UnityEditor; using System.Collections.Generic;
public static class Script {
  static List<Vector3> v; static List<Vector2> uv; static List<int> t0, t1;
  static void Piso(float x0, float x1, float z0, float z1, float y) { int i = v.Count; foreach (var p in new[]{ new Vector3(x0,y,z0), new Vector3(x0,y,z1), new Vector3(x1,y,z1), new Vector3(x1,y,z0) }) { v.Add(p); uv.Add(new Vector2(p.x / 2f, p.z / 2f)); } t0.AddRange(new[]{i,i+1,i+2,i,i+2,i+3}); }
  static void Guia(float x0, float x1, float z, float y, int sinal) { int i = v.Count; v.Add(new Vector3(x0,-0.10f,z)); v.Add(new Vector3(x0,y,z)); v.Add(new Vector3(x1,y,z)); v.Add(new Vector3(x1,-0.10f,z));
    uv.Add(new Vector2(x0, -0.10f)); uv.Add(new Vector2(x0, y)); uv.Add(new Vector2(x1, y)); uv.Add(new Vector2(x1, -0.10f));
    if (sinal < 0) t1.AddRange(new[]{i,i+1,i+2,i,i+2,i+3}); else t1.AddRange(new[]{i,i+2,i+1,i,i+3,i+2}); }
  static string Criar(GameObject bei, string nomeObj, string nomeMalha, float[][] faixas) {
    v = new List<Vector3>(); uv = new List<Vector2>(); t0 = new List<int>(); t1 = new List<int>(); const float Y = 0.15f, X0 = 584.0f, X1 = 608.0f;
    foreach (var f in faixas) { Piso(X0, X1, f[0], f[1], Y); Guia(X0, X1, f[0], Y, -1); Guia(X0, X1, f[1], Y, 1); }
    var m = new Mesh { name = nomeMalha, subMeshCount = 2 }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t0, 0); m.SetTriangles(t1, 1); m.RecalculateNormals(); m.RecalculateBounds(); m.RecalculateTangents();
    string A = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/" + nomeMalha + ".asset"; AssetDatabase.DeleteAsset(A); AssetDatabase.CreateAsset(m, A); AssetDatabase.SaveAssets(); var mm = AssetDatabase.LoadAssetAtPath<Mesh>(A);
    var g = new GameObject(nomeObj); g.transform.SetParent(bei.transform.parent, false); g.transform.position = Vector3.zero; g.transform.rotation = Quaternion.identity;
    g.layer = bei.layer; GameObjectUtility.SetStaticEditorFlags(g, GameObjectUtility.GetStaticEditorFlags(bei));
    g.AddComponent<MeshFilter>().sharedMesh = mm; g.AddComponent<MeshRenderer>().sharedMaterials = bei.GetComponent<Renderer>().sharedMaterials; g.AddComponent<MeshCollider>().sharedMesh = mm;
    return nomeObj + " " + m.bounds.min.ToString("F2") + "–" + m.bounds.max.ToString("F2") + "; "; }
  public static string Run() {
    var bei = GameObject.Find("ReeloCityBairros/Bairro_Parque/Calcadas_Parque_beirarua"); if (!bei) return "sem beirarua"; if ("@ARG@" != "APLICAR") return "ok, ARG=APLICAR para gravar";
    string r = "";
    foreach (var n in new[]{ "Calcadas_Parque_saida_oeste", "Calcadas_Parque_rua_sul_bosque", "Calcadas_Parque_saida_img10" }) { var o = GameObject.Find("ReeloCityBairros/Bairro_Parque/" + n); if (o) { Object.DestroyImmediate(o); r += "apagado " + n + "; "; } }
    r += AssetDatabase.DeleteAsset("Assets/PipaVerse/Cenario/ReeloCity/Recortes/Calcadas_Parque_rua_sul_bosque_2026-12-11.asset") ? "asset rua_sul_bosque apagado; " : "asset rua_sul_bosque não achado; ";
    r += Criar(bei, "Calcadas_Parque_saida_oeste", "Calcada_saida_oeste_2026-12-11", new[]{ new[]{402.1f, 403.4f}, new[]{410.45f, 413.45f} });
    r += Criar(bei, "Calcadas_Parque_saida_img10", "Calcada_saida_img10_2026-12-11", new[]{ new[]{337.25f, 340.25f}, new[]{347.75f, 350.75f} });
    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(bei.scene); return r; } }
