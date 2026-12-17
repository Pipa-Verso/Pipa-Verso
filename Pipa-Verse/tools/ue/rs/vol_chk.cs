using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using System.Linq;
public static class Script { public static string Run() {
  var v = Object.FindObjectsByType<Volume>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(); var cam = Camera.main.GetComponent<UniversalAdditionalCameraData>();
  return $"vol layer={LayerMask.LayerToName(v.gameObject.layer)} ativo={v.isActiveAndEnabled} peso={v.weight} prio={v.priority} perfil={v.sharedProfile.name} comps={string.Join(",", v.sharedProfile.components.Select(c => c.GetType().Name + ":" + c.active))}; cam volMask={cam.volumeLayerMask.value} post={cam.renderPostProcessing} renderer={cam.scriptableRenderer?.GetType().Name}";
} }
