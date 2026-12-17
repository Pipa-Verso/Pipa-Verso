// T06b (26/11/2026) — desfaz o t06b_aplicar.cs: volta o material do renderer ReeloCityBairros/MalhaViaria/Lotes_predios_removidos
//   de Rua_Calcada para Rua_Calcada_Centro. Editor ABERTO, fora do Play, dono.txt com "T06":
//   bash tools/rs.sh "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-26/t06b_chao_azul/t06b_desfazer.cs" 300
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.IO;
public static class Script {
  const string CENA = "Assets/PipaVerse/Cenas/ReeloCity.unity";
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-26/t06b_chao_azul/";
  const string TRAVA = "D:/Pipa Verse/Pipa-Verse/tools/.trava_unity/dono.txt";
  const string ALVO = "ReeloCityBairros/MalhaViaria/Lotes_predios_removidos";
  const string AZUL = "Assets/PipaVerse/Cenario/ReeloCity/Materiais/Ruas/Rua_Calcada_Centro.mat";
  const string NOVO = "Assets/PipaVerse/Cenario/ReeloCity/Materiais/Ruas/Rua_Calcada.mat";

  static string Log(string s) { try { File.AppendAllText(DIR + "t06b_log.txt", System.DateTime.Now.ToString("dd/MM HH:mm:ss ") + s + "\n"); } catch { } return s; }

  /// <summary>Ponto de entrada do rs.sh.</summary>
  public static string Run() {
    if (!File.Exists(TRAVA) || !File.ReadAllText(TRAVA).Contains("T06")) return Log("DESFAZER RECUSADO: dono.txt da trava não contém T06");
    if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("DESFAZER RECUSADO: editor em Play");
    var azul = AssetDatabase.LoadAssetAtPath<Material>(AZUL); var novo = AssetDatabase.LoadAssetAtPath<Material>(NOVO);
    if (azul == null || novo == null) return Log("DESFAZER RECUSADO: material não encontrado");
    var cena = EditorSceneManager.OpenScene(CENA, OpenSceneMode.Single);
    GameObject alvo = null;
    var partes = ALVO.Split('/');
    foreach (var raiz in cena.GetRootGameObjects()) {
      if (raiz.name != partes[0]) continue;
      Transform t = raiz.transform;
      for (int i = 1; i < partes.Length && t != null; i++) t = t.Find(partes[i]);
      if (t != null) { alvo = t.gameObject; break; }
    }
    var mr = alvo != null ? alvo.GetComponent<MeshRenderer>() : null;
    if (mr == null) return Log("DESFAZER RECUSADO: " + ALVO + " sem MeshRenderer");
    var mats = mr.sharedMaterials; int n = 0;
    for (int i = 0; i < mats.Length; i++) if (mats[i] == novo) { mats[i] = azul; n++; }
    if (n == 0) return Log("DESFAZER: nada a fazer");
    mr.sharedMaterials = mats; EditorUtility.SetDirty(mr); EditorSceneManager.MarkSceneDirty(cena);
    return Log("DESFEITO: " + n + " slot(s) de volta a " + azul.name + "; cena salva=" + EditorSceneManager.SaveScene(cena));
  }
}
