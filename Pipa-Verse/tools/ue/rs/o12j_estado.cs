// o12j: só lê — cenas abertas e colisores da estátua
using System.Linq; using UnityEditor; using UnityEngine; using UnityEngine.SceneManagement;
public static class Script { public static string Run() {
  var s = ""; for (int i = 0; i < SceneManager.sceneCount; i++) { var c = SceneManager.GetSceneAt(i); s += c.name + (c.isLoaded ? "(carregada" : "(") + (c.isDirty ? ",SUJA) " : ") "); }
  foreach (var mc in Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Include, FindObjectsSortMode.None))
    if (mc.name.ToLower().Contains("estatua") || (mc.transform.parent && mc.transform.parent.name.ToLower().Contains("estatua"))) {
      var m = mc.sharedMesh; AssetDatabase.TryGetGUIDAndLocalFileIdentifier(m, out string g, out long l);
      s += $"| cena={mc.gameObject.scene.name} raiz={mc.transform.root.name} hide={mc.gameObject.hideFlags} {mc.name} malha={(m ? m.name : "-")} tri={(m ? m.triangles.Length/3 : 0)} {g}_{l} {AssetDatabase.GetAssetPath(m)}"; }
  return s; } }
