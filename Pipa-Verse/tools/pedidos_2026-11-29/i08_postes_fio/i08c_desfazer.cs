// I08c (30/11/2026) — desfaz (postes de energia novos, vãos novos e recuo dos 8 postes de luz) o i08c_aplicar.cs: devolve a cena fonte ReeloCity.unity da cópia antes/ReeloCity_antes_I08c_<md5>.unity
// e apaga a pasta de malhas Assets/PipaVerse/Cenario/RedeEletrica/I08c.
//   bash tools/rs.sh "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-29/i08_postes_fio/i08c_desfazer.cs" 600
// Exige a trava com "I08", fora do Play e nenhuma cena com mudança por gravar. Confere o md5 da cópia com antes/i08c_md5_antes.txt.
// ATENÇÃO: a cópia é a cena de ANTES do I08c; o que outra tarefa gravou na ReeloCity depois do I08c também volta.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
using System.IO; using System.Linq;
public static class Script {
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-29/i08_postes_fio/";
  const string FONTE = "Assets/PipaVerse/Cenas/ReeloCity.unity";
  const string PASTA = "Assets/PipaVerse/Cenario/RedeEletrica/I08c";
  const string TRAVA = "D:/Pipa Verse/Pipa-Verse/tools/.trava_unity/dono.txt";
  static string Md5(string p) { using (var m = System.Security.Cryptography.MD5.Create()) return string.Concat(m.ComputeHash(File.ReadAllBytes(p)).Select(b => b.ToString("x2"))); }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    if (!File.Exists(TRAVA) || !File.ReadAllText(TRAVA).ToUpperInvariant().Contains("I08")) return "RECUSADO: trava sem I08";
    if (!File.Exists(DIR + "antes/i08c_md5_antes.txt")) return "RECUSADO: não há aplicação do I08c para desfazer";
    var m0 = File.ReadAllText(DIR + "antes/i08c_md5_antes.txt").Trim(); var copia = DIR + "antes/ReeloCity_antes_I08c_" + m0 + ".unity";
    if (!File.Exists(copia) || Md5(copia) != m0) return "RECUSADO: cópia de antes ausente ou com md5 diferente";
    for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return "RECUSADO: cena com mudança por gravar (" + SceneManager.GetSceneAt(i).path + ")";
    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);          // solta a ReeloCity antes de trocar o arquivo
    var dst = Path.GetFullPath(FONTE); File.Copy(copia, dst, true);
    AssetDatabase.ImportAsset(FONTE, ImportAssetOptions.ForceUpdate);
    bool apagou = AssetDatabase.IsValidFolder(PASTA) && AssetDatabase.DeleteAsset(PASTA);
    EditorSceneManager.OpenScene(FONTE, OpenSceneMode.Single);
    var s = $"DESFEITO I08c: ReeloCity.unity md5 {Md5(dst)} (= antes {m0}: {Md5(dst) == m0}); pasta {PASTA} apagada {apagou}. Regerar os setores do editor de novo.";
    File.WriteAllText(DIR + "i08c_desfazer.txt", s + "\n"); File.Delete(DIR + "antes/i08c_md5_antes.txt");
    return s;
  }
}
