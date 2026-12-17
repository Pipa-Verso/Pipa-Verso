using UnityEngine; using System.Linq; using System.Reflection;
public static class Script { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() { var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var av = typeof(PipaVerse.Jogo).GetField("avatarJogador", F).GetValue(j) as PipaVerse.Avatares.AvatarJogador;
    var raiz = av.Raiz; var m = av.Montado; var sb = new System.Text.StringBuilder();
    foreach (var r in raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { if (!(r.enabled && r.gameObject.activeInHierarchy)) continue;
      m.papeis.TryGetValue(r, out var papel);
      sb.AppendLine($"{r.transform.parent.name}/{r.name} papel={papel} mats={string.Join(",", r.sharedMaterials.Select(x => x ? x.name : "null"))} tris={r.sharedMesh.triangles.Length/3} subs={r.sharedMesh.subMeshCount}"); }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T4/dump.txt", sb.ToString()); return "ok"; } }
