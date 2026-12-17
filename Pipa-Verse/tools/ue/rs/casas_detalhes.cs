// [07/10/2026] Detalhes de construção nas casas novas (tirar o "bloco de lego"): rodapé de cimento de 45 cm saliente 5 cm e
// cimalha/frisos no topo (casas de laje) e entre andares. Material: concreto triplanar com desgaste.
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var raiz = GameObject.Find("ReeloCityBairros/CasasQuadrasNovas").transform;
  var concreto = AssetDatabase.FindAssets("Laje_cinza t:Material").Select(g => AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g))).FirstOrDefault(m => m && m.name == "Laje_cinza");
  var cubo = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/Casa_caixa.asset");
  int n = 0;
  foreach (Transform casa in raiz) {
    var par = casa.Find("Paredes"); if (!par || casa.Find("Rodape")) continue;
    var s = par.localScale; float w = s.x, alt = s.y, d = s.z; var tinta = par.GetComponent<MeshRenderer>().sharedMaterial;
    GameObject Caixa(string nome, float y, float h, float folga, Material m) { var g = new GameObject(nome); g.transform.SetParent(casa, false); g.transform.localPosition = new Vector3(0, y, 0); g.transform.localScale = new Vector3(w + folga, h, d + folga); g.AddComponent<MeshFilter>().sharedMesh = cubo; g.AddComponent<MeshRenderer>().sharedMaterial = m; GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic); return g; }
    Caixa("Rodape", -0.05f, 0.5f, 0.1f, concreto);
    int andares = Mathf.RoundToInt(alt / 3f);
    for (int k = 1; k < andares; k++) Caixa("Friso", k * 3f - 0.12f, 0.18f, 0.08f, tinta);
    if (!casa.Find("Telhado")) Caixa("Cimalha", alt - 0.28f, 0.28f, 0.14f, tinta);
    n++;
  }
  UnityEditor.SceneManagement.EditorSceneManager.SaveScene(raiz.gameObject.scene); return $"casas com rodapé/frisos/cimalha: {n} (concreto {(concreto ? concreto.name : "?")})";
} }
