// T13 20/10 — reimporta os 4 glb das casas de favela (LOD1/LOD2 com sombreamento refeito) e confere as casas da cena. Salva.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  foreach (var m in new[] { "A", "B", "C", "D" }) AssetDatabase.ImportAsset($"Assets/PipaVerse/Cenario/CasasFavelaLN/CasaFavela_{m}.glb", ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
  var raiz = GameObject.Find("ReeloCityBairros")?.transform.Find("CasasNovas/LajeNova_Favela"); if (!raiz) return "sem raiz";
  var rs = raiz.GetComponentsInChildren<MeshRenderer>(true);
  int semMalha = rs.Count(r => !r.GetComponent<MeshFilter>()?.sharedMesh), matNulo = rs.Count(r => r.sharedMaterials.Any(x => !x)), naoCompr = rs.Count(r => r.sharedMaterials.Any(x => x && AssetDatabase.GetAssetPath(x).EndsWith(".glb")));
  int col = raiz.GetComponentsInChildren<MeshCollider>(true).Count(c => c.sharedMesh);
  var cena = raiz.gameObject.scene; EditorSceneManager.MarkSceneDirty(cena); bool s = EditorSceneManager.SaveScene(cena);
  return $"renderers {rs.Length}, sem malha {semMalha}, material nulo {matNulo}, material do glb (sem compressão) {naoCompr}, colisores {col}, salvo={s}";
} }
