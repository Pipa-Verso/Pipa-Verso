// T12b (26/11/2026) — desfaz o t12b_aplicar.cs: devolve a cena fonte ReeloCity.unity da cópia antes/ReeloCity_antes_T12b_<md5>.unity.
//   bash tools/rs.sh "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-26/t12b_fios_mapa/t12b_desfazer.cs" 600
// Exige a trava com "T12", fora do Play e nenhuma cena com mudança por gravar. Confere o md5 da cópia com antes/t12b_md5_antes.txt.
// ATENÇÃO: a cópia é a cena de ANTES do t12b. Se o t12_aplicar.cs rodou DEPOIS do t12b, desfazer o t12b também desfaz o dele
// (rode na ordem inversa: t12_desfazer.cs primeiro só se ele foi aplicado por último).
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
using System.IO; using System.Linq;
public static class Script {
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-26/t12b_fios_mapa/";
  const string FONTE = "Assets/PipaVerse/Cenas/ReeloCity.unity";
  const string TRAVA = "D:/Pipa Verse/Pipa-Verse/tools/.trava_unity/dono.txt";
  static string Md5(string p) { using (var m = System.Security.Cryptography.MD5.Create()) return string.Concat(m.ComputeHash(File.ReadAllBytes(p)).Select(b => b.ToString("x2"))); }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    if (!File.Exists(TRAVA) || !File.ReadAllText(TRAVA).Contains("T12")) return "RECUSADO: trava sem T12";
    if (!File.Exists(DIR + "antes/t12b_md5_antes.txt")) return "RECUSADO: não há aplicação do T12b para desfazer";
    var m0 = File.ReadAllText(DIR + "antes/t12b_md5_antes.txt").Trim(); var copia = DIR + "antes/ReeloCity_antes_T12b_" + m0 + ".unity";
    if (!File.Exists(copia) || Md5(copia) != m0) return "RECUSADO: cópia de antes ausente ou com md5 diferente";
    for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return "RECUSADO: cena com mudança por gravar (" + SceneManager.GetSceneAt(i).path + ")";
    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);          // solta a ReeloCity antes de trocar o arquivo
    var dst = Path.GetFullPath(FONTE); File.Copy(copia, dst, true);
    AssetDatabase.ImportAsset(FONTE, ImportAssetOptions.ForceUpdate);
    EditorSceneManager.OpenScene(FONTE, OpenSceneMode.Single);
    var s = $"DESFEITO T12b: ReeloCity.unity md5 {Md5(dst)} (= antes {m0}: {Md5(dst) == m0}). Regerar os setores do editor de novo.";
    File.WriteAllText(DIR + "t12b_desfazer.txt", s + "\n"); File.Delete(DIR + "antes/t12b_md5_antes.txt");
    return s;
  }
}
