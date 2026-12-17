using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var c = Resources.FindObjectsOfTypeAll<Transform>().Where(t => t.name == "cadeira_barbeiro" && t.gameObject.scene.IsValid() && t.parent && t.parent.name == "Interior_barbearia").ToList();
  string s = "n=" + c.Count + " ";
  foreach (var t in c) { s += "inst=" + PrefabUtility.IsPartOfPrefabInstance(t) + " raiz=" + (PrefabUtility.GetOutermostPrefabInstanceRoot(t) ? PrefabUtility.GetOutermostPrefabInstanceRoot(t).name : "-") + " flags=" + GameObjectUtility.GetStaticEditorFlags(t.gameObject) + " rot=" + t.eulerAngles + " | ";
    foreach (var r in t.GetComponentsInChildren<Renderer>(true)) s += r.name + " inst=" + PrefabUtility.IsPartOfPrefabInstance(r) + "; "; }
  var col = Resources.FindObjectsOfTypeAll<Transform>().Where(t => t.name == "colisao" && t.gameObject.scene.IsValid() && t.parent && t.parent.name == "Interior_barbearia").ToList();
  foreach (var t in col) foreach (Transform ch in t) s += "\n" + ch.name + " pos=" + ch.position + " rot=" + ch.eulerAngles + " esc=" + ch.lossyScale + " layer=" + ch.gameObject.layer;
  var lj = GameObject.Find("/ReeloCityBairros/Bairro_Vila/Lojas_Reelo"); s += "\nlojas pos=" + lj.transform.position + " rot=" + lj.transform.eulerAngles + " esc=" + lj.transform.lossyScale;
  return s; } }
