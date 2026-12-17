// T06/T07 (26/11/2026) — DESFAZ o t06_aplicar.cs: recria ReeloCityBairros/Bairro_Praca/Passeio_do_campao com os mesmos dados que
// estavam na cena (lidos do YAML da ReeloCity antes de apagar, GameObject &625838620):
//   Transform local (0,0,0), rotação 0, escala 1, pai Bairro_Praca, layer 0, Untagged, StaticEditorFlags 87, ativo;
//   MeshFilter + MeshCollider (não convexo, cooking 30) com a malha Campao.asset fileID -3089907879901097175 ("Passeio_do_campao");
//   MeshRenderer com Passeio_concreto.mat (guid ed3cac54…) e concreto_escuro.mat (guid 6b1dc68a…), sombras ligadas.
// Editor aberto, fora do Play, dono.txt com "T06":
//   bash tools/rs.sh "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-26/t06_t07_chao_duplo/t06_desfazer.cs" 300
// (Alternativa total: fechar o editor e copiar antes/ReeloCity_antes_t06.unity por cima — só se ninguém mais mexeu na cena depois.)
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.IO; using System.Linq;
public static class Script {
  const string CENA = "Assets/PipaVerse/Cenas/ReeloCity.unity";
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-26/t06_t07_chao_duplo/";
  const string TRAVA = "D:/Pipa Verse/Pipa-Verse/tools/.trava_unity/dono.txt";
  const string MALHA = "Assets/PipaVerse/Cenario/ReeloCity/Malhas/Campao.asset";
  const string MAT1 = "ed3cac545b77abf4b8ac1ccd273f3c9e", MAT2 = "6b1dc68ac491ddb4ea673700a6899447";

  static string Log(string s) { try { File.AppendAllText(DIR + "t06_aplicar_log.txt", System.DateTime.Now.ToString("dd/MM HH:mm:ss ") + "DESFAZER " + s + "\n"); } catch { } return s; }

  /// <summary>Ponto de entrada do rs.sh.</summary>
  public static string Run() {
    if (!File.Exists(TRAVA) || !File.ReadAllText(TRAVA).Contains("T06")) return Log("RECUSADO: dono.txt da trava não contém T06");
    if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("RECUSADO: editor em Play");
    for (int i = 0; i < EditorSceneManager.sceneCount; i++)
      if (EditorSceneManager.GetSceneAt(i).isDirty) return Log("RECUSADO: há cena aberta com alteração não salva");
    var cena = EditorSceneManager.OpenScene(CENA, OpenSceneMode.Single);
    var raiz = cena.GetRootGameObjects().FirstOrDefault(g => g.name == "ReeloCityBairros");
    var pai = raiz != null ? raiz.transform.Find("Bairro_Praca") : null;
    if (pai == null) return Log("RECUSADO: ReeloCityBairros/Bairro_Praca não achado");
    if (pai.Find("Passeio_do_campao") != null) return Log("NADA A FAZER: Passeio_do_campao já existe");
    var malha = AssetDatabase.LoadAllAssetsAtPath(MALHA).OfType<Mesh>().FirstOrDefault(m => m.name == "Passeio_do_campao");
    var m1 = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(MAT1));
    var m2 = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(MAT2));
    if (malha == null || m1 == null || m2 == null) return Log("RECUSADO: malha ou materiais não encontrados");
    var go = new GameObject("Passeio_do_campao");
    go.transform.SetParent(pai, false);
    go.transform.localPosition = Vector3.zero; go.transform.localRotation = Quaternion.identity; go.transform.localScale = Vector3.one;
    go.layer = 0;
    go.AddComponent<MeshFilter>().sharedMesh = malha;
    var r = go.AddComponent<MeshRenderer>(); r.sharedMaterials = new[] { m1, m2 };
    var c = go.AddComponent<MeshCollider>(); c.sharedMesh = malha; c.convex = false;
    GameObjectUtility.SetStaticEditorFlags(go, (StaticEditorFlags)87);
    EditorSceneManager.MarkSceneDirty(cena);
    return Log("DESFEITO: Passeio_do_campao recriado; cena salva=" + EditorSceneManager.SaveScene(cena));
  }
}
