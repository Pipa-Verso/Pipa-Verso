// 14/10/2026 — correção dos braços "papel" / cabelo quebrado: o Avatar humanoide guardava a pose de repouso do Genies, diferente
// dos ossos do esqueleto próprio (pose de ligação da malha). Refaz o Avatar com o MESMO mapeamento humano, mas com a pose de
// repouso tirada dos próprios Transforms do prefab — referência da animação e malha passam a bater. Rodar FORA do Play.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic; using PipaVerse.AvatarProprio;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "RECUSADO: rodar fora do Play";
  var sb = new StringBuilder(); var feitos = new Dictionary<string, Avatar>();
  foreach (var c in new[] { "Assets/PipaVerse/Resources/AvatarProprio/Catalogo.asset", "Assets/PipaVerse/Resources/AvatarProprio/Baixo/Catalogo.asset" }) {
    var cat = AssetDatabase.LoadAssetAtPath<CatalogoAvatar>(c);
    var caminhoPrefab = AssetDatabase.GetAssetPath(cat.esqueleto);
    var raiz = PrefabUtility.LoadPrefabContents(caminhoPrefab);
    try {
      var an = raiz.GetComponentInChildren<Animator>();
      var velho = an.avatar; var hd = velho.humanDescription;
      var caminhoAvatar = AssetDatabase.GetAssetPath(velho);
      // pose de repouso = Transforms reais do esqueleto (raiz do Animator primeiro)
      var sk = new List<SkeletonBone>();
      foreach (var t in an.transform.GetComponentsInChildren<Transform>(true))
        sk.Add(new SkeletonBone { name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale });
      hd.skeleton = sk.ToArray();
      Avatar novo;
      if (!feitos.TryGetValue(caminhoAvatar, out novo)) {
        novo = AvatarBuilder.BuildHumanAvatar(an.gameObject, hd);
        novo.name = velho.name;
        if (!novo.isValid || !novo.isHuman) { sb.Append($"{c}: avatar novo INVÁLIDO — nada gravado\n"); continue; }
        EditorUtility.CopySerialized(novo, velho);   // mesmo arquivo/GUID: quem aponta para o Avatar continua apontando
        EditorUtility.SetDirty(velho); novo = velho; feitos[caminhoAvatar] = novo;
      }
      an.avatar = novo;
      PrefabUtility.SaveAsPrefabAsset(raiz, caminhoPrefab);
      // confere: pose guardada x Transforms
      var hd2 = novo.humanDescription; int dif = 0; var ts = an.transform.GetComponentsInChildren<Transform>(true).ToDictionary(t => t.name, t => t);
      foreach (var s in hd2.skeleton) if (ts.TryGetValue(s.name, out var t) && (Quaternion.Angle(s.rotation, t.localRotation) > 0.5f || (s.position - t.localPosition).magnitude > 0.001f)) dif++;
      sb.Append($"{c.Split('/')[4]}: avatar {caminhoAvatar} válido={novo.isValid} humano={novo.isHuman}, ossos diferentes agora: {dif}\n");
    } finally { PrefabUtility.UnloadPrefabContents(raiz); }
  }
  AssetDatabase.SaveAssets();
  return sb.ToString();
} }
