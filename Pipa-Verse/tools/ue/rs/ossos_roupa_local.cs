using UnityEngine; using UnityEditor; using System.Linq; using PipaVerse.AvatarProprio; public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(FindObjectsInactive.Include); var r = j.roupasGenies[0];
  var esq = CatalogoAvatar.Instancia.esqueleto.GetComponentsInChildren<Transform>(true).Select(t => t.name).ToHashSet();
  var smrs = r.modelo.GetComponentsInChildren<SkinnedMeshRenderer>(true);
  var nomes = smrs.SelectMany(s => s.bones).Where(b => b).Select(b => b.name).Distinct().ToList();
  var mats = smrs.SelectMany(s => s.sharedMaterials).Select(m => m ? m.name + "(" + m.shader.name + "," + (m.mainTexture ? m.mainTexture.name : "sem tex") + ")" : "null");
  return $"{r.id} modelo={AssetDatabase.GetAssetPath(r.modelo)} ossos={nomes.Count} faltam={string.Join(",", nomes.Where(n => !esq.Contains(n)).Take(15))} | exemplos={string.Join(",", nomes.Take(8))} | mats={string.Join(";", mats)}"; } }
