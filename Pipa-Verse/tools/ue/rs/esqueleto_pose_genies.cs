// 14/10/2026 — CORREÇÃO DE FUNDO: os ossos do esqueleto próprio voltam para a pose de repouso e os eixos EXATOS do Genies
// (humanDescription do Avatar do Genies ao vivo, AvataresOffline/Jogador/Jogador_Avatar.asset). A malha continua ligada como no
// Genies (bindposes originais, pose T) — exatamente como o SDK fazia. O Avatar humanoide é refeito com essa pose (= o original).
// Rodar FORA do Play.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic; using PipaVerse.AvatarProprio;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "RECUSADO: rodar fora do Play";
  var genies = AssetDatabase.LoadAssetAtPath<Avatar>("Assets/PipaVerse/AvataresOffline/Jogador/Jogador_Avatar.asset");
  var hdG = genies.humanDescription;
  var pose = hdG.skeleton.GroupBy(s => s.name).ToDictionary(g => g.Key, g => g.First());
  var sb = new StringBuilder();
  foreach (var c in new[] { "Assets/PipaVerse/Resources/AvatarProprio/Catalogo.asset", "Assets/PipaVerse/Resources/AvatarProprio/Baixo/Catalogo.asset" }) {
    var cat = AssetDatabase.LoadAssetAtPath<CatalogoAvatar>(c);
    var caminhoPrefab = AssetDatabase.GetAssetPath(cat.esqueleto);
    var raiz = PrefabUtility.LoadPrefabContents(caminhoPrefab);
    try {
      var an = raiz.GetComponentInChildren<Animator>();
      int n = 0, faltou = 0;
      foreach (var t in an.transform.GetComponentsInChildren<Transform>(true)) {
        if (t == an.transform) continue;
        if (pose.TryGetValue(t.name, out var s)) { t.localPosition = s.position; t.localRotation = s.rotation; t.localScale = s.scale; n++; } else faltou++;
      }
      var hd = hdG;
      hd.skeleton = an.transform.GetComponentsInChildren<Transform>(true).Select(t => new SkeletonBone { name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale }).ToArray();
      var novo = AvatarBuilder.BuildHumanAvatar(an.gameObject, hd);
      if (!novo.isValid || !novo.isHuman) { sb.Append($"{c}: avatar INVÁLIDO — nada gravado\n"); continue; }
      var velho = an.avatar; novo.name = velho.name;
      EditorUtility.CopySerialized(novo, velho); EditorUtility.SetDirty(velho);
      an.avatar = velho;
      PrefabUtility.SaveAsPrefabAsset(raiz, caminhoPrefab);
      sb.Append($"{c.Split('/')[4]}: {n} ossos na pose do Genies ({faltou} sem par), avatar válido={velho.isValid}\n");
    } finally { PrefabUtility.UnloadPrefabContents(raiz); }
  }
  AssetDatabase.SaveAssets();
  return sb.ToString();
} }
