// 23/11/2026 (vigia da máquina): antes de fechar o Unity de um AGENTE por falta de memória.
// Em Play: sai do Play (o que é de Play não é salvo mesmo). Fora do Play: se a cena estiver suja, grava uma CÓPIA
// (*_naosalvo_vigia_<data>.unity) e reabre a oficial do disco — a cena oficial nunca é sobrescrita.
using UnityEditor; using UnityEditor.SceneManagement;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) { EditorApplication.isPlaying = false; return "saindo do Play"; }
  var s = EditorSceneManager.GetActiveScene();
  if (!s.isDirty) return "cena limpa: nada a salvar";
  string orig = s.path; string dir = orig.Substring(0, orig.LastIndexOf((char)47));
  string copia = dir + "/" + s.name + "_naosalvo_vigia_" + System.DateTime.Now.ToString("yyyy-MM-dd_HHmm") + ".unity";
  if (!EditorSceneManager.SaveScene(s, copia, true)) return "FALHOU ao gravar a cópia";
  EditorSceneManager.OpenScene(orig, OpenSceneMode.Single);
  return "cópia=" + copia;
} }
