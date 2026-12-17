using System.Linq; using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
  var p = "Assets/PipaVerse/Personagens/digo_novo/digo_novo.glb";
  var cl = AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>().Select(c => c.name + ":" + c.length.ToString("F2"));
  return string.Join(", ", cl); } }
