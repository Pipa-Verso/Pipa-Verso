// Pedido 11/12 item 9 (CORRETOR): as duas "manchas" escuras na calçada do Centro (x 275–279) são buracos da Calcada_quadra_21 onde aparecia
// o resto da rua antiga Rua_NO_v1 (y 0,02) e a faixa Faixas_NO_v1. Apaga os dois restos e fecha os buracos com calçada (mesmo material,
// UV = mundo/1,5 como a Calcada_quadra_21, topo 0,145 sob a borda da calçada 0,15 para não piscar). ARG = APLICAR
using UnityEngine; using UnityEditor; using System.Collections.Generic;
public static class Script {
  static void Caixa(List<Vector3> v, List<Vector2> uv, List<int> t, float x0, float x1, float z0, float z1, float y) {
    void Q(Vector3 a, Vector3 b, Vector3 c, Vector3 d, bool top) { int i = v.Count; v.Add(a); v.Add(b); v.Add(c); v.Add(d);
      foreach (var p in new[]{a,b,c,d}) uv.Add(top ? new Vector2(p.x / 1.5f, p.z / 1.5f) : new Vector2((p.x + p.z) / 1.5f, p.y / 1.5f)); t.AddRange(new[]{i,i+1,i+2,i,i+2,i+3}); }
    Q(new Vector3(x0,y,z0), new Vector3(x0,y,z1), new Vector3(x1,y,z1), new Vector3(x1,y,z0), true);
    Q(new Vector3(x0,0,z0), new Vector3(x0,y,z0), new Vector3(x1,y,z0), new Vector3(x1,0,z0), false);
    Q(new Vector3(x1,0,z1), new Vector3(x1,y,z1), new Vector3(x0,y,z1), new Vector3(x0,0,z1), false);
    Q(new Vector3(x0,0,z1), new Vector3(x0,y,z1), new Vector3(x0,y,z0), new Vector3(x0,0,z0), false);
    Q(new Vector3(x1,0,z0), new Vector3(x1,y,z0), new Vector3(x1,y,z1), new Vector3(x1,0,z1), false); }
  public static string Run() {
    var cal = GameObject.Find("ReeloCityBairros/Bairro_Centro/Calcada_quadra_21"); var pai = cal.transform.parent;
    var rua = GameObject.Find("ReeloCityBairros/Bairro_Centro/Rua_NO_v1"); var fx = GameObject.Find("ReeloCityBairros/Bairro_Centro/Faixas_NO_v1");
    if ("@ARG@" != "APLICAR") return $"cal={cal!=null} rua={rua!=null} faixas={fx!=null}";
    var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
    Caixa(v, uv, t, 274.4f, 279.1f, 448.1f, 464.6f, 0.145f);
    Caixa(v, uv, t, 274.4f, 277.4f, 497.6f, 509.4f, 0.145f);
    var m = new Mesh { name = "Calcada_q21_preenche_2026-12-11" }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); m.RecalculateTangents();
    const string A = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/Calcada_q21_preenche_2026-12-11.asset";
    AssetDatabase.CreateAsset(m, A); AssetDatabase.SaveAssets();
    var g = new GameObject("Calcada_q21_preenche"); g.transform.SetParent(pai, false); g.transform.position = Vector3.zero; g.transform.rotation = Quaternion.identity; g.transform.localScale = Vector3.one;
    g.layer = cal.layer; GameObjectUtility.SetStaticEditorFlags(g, GameObjectUtility.GetStaticEditorFlags(cal));
    var mm = AssetDatabase.LoadAssetAtPath<Mesh>(A); g.AddComponent<MeshFilter>().sharedMesh = mm; g.AddComponent<MeshRenderer>().sharedMaterial = cal.GetComponent<Renderer>().sharedMaterials[0];
    g.AddComponent<MeshCollider>().sharedMesh = mm;
    string s = "criado " + g.name + " escala pai " + pai.lossyScale;
    if (rua) { Object.DestroyImmediate(rua); s += "; apagado Rua_NO_v1"; } if (fx) { Object.DestroyImmediate(fx); s += "; apagado Faixas_NO_v1"; }
    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(cal.scene); return s; } }
