using UnityEngine; using System.Reflection; using System.Text; using System.Linq;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var av = typeof(PipaVerse.Jogo).GetField("avatarJogador", F)?.GetValue(j) as Component;
  var raiz = av.GetType().GetProperty("Raiz")?.GetValue(av) as Transform; var sb = new StringBuilder();
  foreach (var smr in raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { var m = smr.sharedMesh;
    sb.Append($"{smr.name}: mesh={(m?m.name:"null")} id={(m?m.GetInstanceID():0)} v={(m?m.vertexCount:-1)} sub={(m?m.subMeshCount:-1)} legivel={(m?m.isReadable:false)} asset={(m?UnityEditor.AssetDatabase.GetAssetPath(m):"")} | "); }
  return sb.ToString(); } }
