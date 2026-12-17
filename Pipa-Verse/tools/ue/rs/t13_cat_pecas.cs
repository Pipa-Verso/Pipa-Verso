// T13 v2: lista as categorias de peças (pela textura) de cada ficha de NPC, para achar quem usa óculos/boné. Só leitura.
using UnityEngine; using UnityEditor; using System.Linq; using PipaVerse.AvatarProprio; using PipaVerse.Avatares;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "RECUSADO";
  var sb = new System.Text.StringBuilder();
  foreach (var ta in Resources.LoadAll<TextAsset>("GeniesNpcs").Where(t => !t.name.EndsWith("_visual")).OrderBy(t => t.name)) {
    var g = MontadorAvatar.Montar(ta.text, "t13_cat", null, false);
    try {
      var cats = g.GetComponentsInChildren<SkinnedMeshRenderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m && m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap")).Select(m => TingirRoupas.Categoria(m.GetTexture("_BaseMap").name)).Distinct();
      var vis = Resources.Load<TextAsset>("GeniesNpcs/" + ta.name + "_visual");
      sb.Append(ta.name + ": " + string.Join(",", cats) + (vis ? " | alt=" + JsonUtility.FromJson<NpcsGenies.Visual>(vis.text).altura.ToString("F2") : "") + "\n");
    } finally { Object.DestroyImmediate(g); }
  }
  return sb.ToString();
}}
