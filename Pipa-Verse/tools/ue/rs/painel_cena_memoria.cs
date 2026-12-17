// 19/10/2026 (painel fosco): FORA DO PLAY — a Reelo Pipas da cena NÃO é instância do prefab (foi desempacotada): aplica na
// cena (em memória, com Undo) a malha com o painel separado + o material fosco. NÃO salva a cena (ela já está suja de outra sessão).
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "RECUSADO: em Play";
  var inst = GameObject.Find("PF_Shop_ReeloPipas"); if (inst == null) return "sem PF_Shop_ReeloPipas";
  MeshFilter mf = null; foreach (var f in inst.GetComponentsInChildren<MeshFilter>(true)) if (f.name == "SM_Interior_Estrutura_ReeloPipas") mf = f;
  var malha = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/PipaVerse/Environment/Shops/ReeloPipas/Models/SM_Interior_Estrutura_ReeloPipas_painel.asset");
  var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Environment/Shops/ReeloPipas/Materials/MAT_ReeloPipas_Painel_fosco.mat");
  if (mf == null || malha == null || mat == null) return $"falta: mf={mf != null} malha={malha != null} mat={mat != null}";
  if (mf.sharedMesh == malha) return "já aplicado";
  var mr = mf.GetComponent<MeshRenderer>(); var mats = mr.sharedMaterials;
  if (mats.Length != malha.subMeshCount - 1) return $"materiais {mats.Length} × submeshes {malha.subMeshCount}: não bate, não mexi";
  Undo.RecordObject(mf, "painel fosco"); Undo.RecordObject(mr, "painel fosco");
  mf.sharedMesh = malha; var novos = new Material[mats.Length + 1]; mats.CopyTo(novos, 0); novos[mats.Length] = mat; mr.sharedMaterials = novos;
  EditorSceneManager.MarkSceneDirty(inst.scene);
  return $"aplicado em memória: malha={mf.sharedMesh.name} materiais={mr.sharedMaterials.Length} (cena NÃO salva)"; } }
