// O12L (16/11): o beira-mar foi para o gramado em declive a oeste da avenida (morro subindo até ~2,9 m dentro da pegada). Aplaina o
// gramado SÓ na pegada (+ meia célula da grade de 4 m): vértices com x em [-236, -216] e z em [220, 248] vão para y = -0,08 (o nível do
// gramado ao pé da avenida), na malha visível (Chao_grama_cidade_subestacao.asset) e na de colisão do O12A; o morro fica atrás como
// um barranco cortado. O prédio desce para y = -0,10 (base 2 cm enterrada, sem fresta). Não grava a cena.
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script {
  const float X0 = -236.5f, X1 = -215.99f, Z0 = 219.99f, Z1 = 248.01f, Y = -0.08f;
  static int Aplainar(Mesh m, Transform t) {
    var vs = m.vertices; int n = 0;
    for (int i = 0; i < vs.Length; i++) { var w = t.TransformPoint(vs[i]); if (w.x >= X0 && w.x <= X1 && w.z >= Z0 && w.z <= Z1 && Mathf.Abs(w.y - Y) > 0.001f) { w.y = Y; vs[i] = t.InverseTransformPoint(w); n++; } }
    if (n > 0) { m.vertices = vs; m.RecalculateBounds(); if (m.normals != null && m.normals.Length == vs.Length) m.RecalculateNormals(); EditorUtility.SetDirty(m); }
    return n; }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var g = GameObject.Find("ReeloCityBairros/Chao_grama_cidade"); var mf = g.GetComponent<MeshFilter>(); var mc = g.GetComponent<MeshCollider>();
    int a = mf != null ? Aplainar(mf.sharedMesh, g.transform) : -1; int b = -1;
    if (mc != null && mc.sharedMesh != null && (mf == null || mc.sharedMesh != mf.sharedMesh)) { b = Aplainar(mc.sharedMesh, g.transform); var sm = mc.sharedMesh; mc.sharedMesh = null; mc.sharedMesh = sm; }
    AssetDatabase.SaveAssets();
    var lp = Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(l => l.name == "LP_residencial_a_beira-mar").transform;
    Undo.RecordObject(lp, "o12l"); var p = lp.position; lp.position = new Vector3(p.x, -0.10f, p.z);
    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    return $"vértices aplainados: visual {a}, colisão {b}; beira-mar y {p.y:F2} -> {lp.position.y:F2}";
  }
}
