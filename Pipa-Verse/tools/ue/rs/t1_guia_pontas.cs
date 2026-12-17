// [20/10/2026] T1 — pontas da guia (Objeto_4_Pedras) cortadas na rampa da G131 ficavam ABERTAS (entalhe preto: via-se o oco das pedras).
// Fecha cada ponta com tampa vertical + chanfro de 0,15 m até a calçada (como o T9 fez na mecânica), material das pedras.
// Objeto novo MalhaViaria/Guia_pontas_G131_T1 (colisor). ARG medir|aplicar. Salva a cena.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play"; Physics.SyncTransforms();
  var ped = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Rua/Objeto_4_Pedras"); var m = ped.GetComponent<MeshFilter>().sharedMesh; var M = ped.transform.localToWorldMatrix;
  var mat = ped.GetComponent<MeshRenderer>().sharedMaterials[0];
  var W = m.vertices.Select(v => M.MultiplyPoint3x4(v)).Where(w => w.z > 57.4f && w.z < 58.3f).ToList();
  var esq = W.Where(w => w.x > -45f && w.x < -41.9f).ToList(); var dir = W.Where(w => w.x > -37.5f && w.x < -34.5f).ToList();
  if (esq.Count == 0 || dir.Count == 0) return "ERRO: pontas não achadas";
  float xL = esq.Max(w => w.x), xR = dir.Min(w => w.x);
  float z0 = W.Min(w => w.z), z1 = W.Max(w => w.z), yT = W.Max(w => w.y);
  // altura da calçada/rampa ao lado de cada ponta
  float Chao(float x, float z) { var h = Physics.RaycastAll(new Vector3(x, 1, z), Vector3.down, 2).Where(q => q.collider.gameObject != ped).OrderByDescending(q => q.point.y).FirstOrDefault(); return h.collider ? h.point.y : 0.16f; }
  var V = new List<Vector3>(); var T = new List<int>(); const float C = 0.15f;
  void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 fora) { int i = V.Count; V.Add(a); V.Add(b); V.Add(c); V.Add(d); var n = Vector3.Cross(b - a, c - a); if (Vector3.Dot(n, fora) > 0) T.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 }); else T.AddRange(new[] { i, i + 2, i + 1, i, i + 3, i + 2 }); }
  void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 fora) { int i = V.Count; V.Add(a); V.Add(b); V.Add(c); var n = Vector3.Cross(b - a, c - a); if (Vector3.Dot(n, fora) > 0) T.AddRange(new[] { i, i + 1, i + 2 }); else T.AddRange(new[] { i, i + 2, i + 1 }); }
  string log = $"guia z {z0:F2}..{z1:F2} topo {yT:F3}; ";
  foreach (var (x, s) in new[] { (xL, 1f), (xR, -1f) }) { // s = para onde a guia NÃO continua (sentido do corte)
    float yc = Chao(x + s * (C + 0.05f), (z0 + z1) / 2) + 0.002f; float yb = Mathf.Min(yc, 0.12f) - 0.03f; float xc = x + s * C;
    var fora = new Vector3(s, 0, 0);
    Quad(new Vector3(x, yb, z0), new Vector3(x, yb, z1), new Vector3(x, yT, z1), new Vector3(x, yT, z0), fora);                 // tampa vertical
    Quad(new Vector3(x, yT, z0), new Vector3(x, yT, z1), new Vector3(xc, yc, z1), new Vector3(xc, yc, z0), new Vector3(s, 1, 0)); // chanfro
    Tri(new Vector3(x, yT, z0), new Vector3(xc, yc, z0), new Vector3(x, yb, z0), Vector3.back); Tri(new Vector3(x, yT, z1), new Vector3(xc, yc, z1), new Vector3(x, yb, z1), Vector3.forward);
    Quad(new Vector3(x, yb, z0), new Vector3(xc, yb, z0), new Vector3(xc, yc, z0), new Vector3(x, yT, z0), Vector3.back); Quad(new Vector3(x, yb, z1), new Vector3(xc, yb, z1), new Vector3(xc, yc, z1), new Vector3(x, yT, z1), Vector3.forward);
    log += $"ponta x={x:F2} chão ao lado {yc:F3} chanfro até x={xc:F2}; "; }
  if ("@ARG@" != "aplicar") return "MEDIR: " + log;
  var nm = new Mesh { name = "Guia_pontas_G131_T1" }; nm.SetVertices(V); nm.SetTriangles(T, 0); nm.SetUVs(0, V.Select(v => new Vector2((v.x + v.z) * 0.5f, v.y * 0.5f + v.z * 0.5f)).ToList()); nm.RecalculateNormals(); nm.RecalculateBounds(); nm.RecalculateTangents();
  string p = "Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/Guia_pontas_G131_T1.asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(p)) AssetDatabase.DeleteAsset(p); AssetDatabase.CreateAsset(nm, p);
  var mv = GameObject.Find("ReeloCityBairros/MalhaViaria").transform; var velho = mv.Find("Guia_pontas_G131_T1"); if (velho) Object.DestroyImmediate(velho.gameObject);
  var go = new GameObject("Guia_pontas_G131_T1"); go.transform.SetParent(mv, false); GameObjectUtility.SetStaticEditorFlags(go, GameObjectUtility.GetStaticEditorFlags(ped)); go.layer = ped.layer;
  go.AddComponent<MeshFilter>().sharedMesh = nm; go.AddComponent<MeshRenderer>().sharedMaterial = mat; go.AddComponent<MeshCollider>().sharedMesh = nm;
  AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(go.scene); return "APLICADO: " + log + " salva=" + EditorSceneManager.SaveScene(go.scene); } }
