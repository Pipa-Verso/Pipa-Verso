// 19/10/2026: SÓ LEITURA — a Reelo Pipas da cena é instância do prefab? tem override na malha/materiais?
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement;
public static class Script { public static string Run() {
  var inst = GameObject.Find("PF_Shop_ReeloPipas"); if (inst == null) return "sem";
  var st = PrefabUtility.GetPrefabInstanceStatus(inst); var raizP = PrefabUtility.GetOutermostPrefabInstanceRoot(inst);
  var path = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(inst);
  string ov = ""; if (raizP != null) foreach (var m in PrefabUtility.GetPropertyModifications(raizP)) if (m.propertyPath.Contains("Mesh") || m.propertyPath.Contains("Materials")) ov += $"[{m.target?.name}:{m.propertyPath}={m.value}{(m.objectReference ? m.objectReference.name : "")}] ";
  return $"status={st} raiz={(raizP ? raizP.name : "-")} asset={path} cenaSuja={EditorSceneManager.GetActiveScene().isDirty} overrides: {ov}"; } }
