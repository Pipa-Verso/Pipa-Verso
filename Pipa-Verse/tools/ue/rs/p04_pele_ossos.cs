// 25/11/2026 (P04, preparo da V4): por que o MEMBRO × CORPO dá "medidos 0" — para o Personagem Genies mais perto do jogador, lista cada
// SkinnedMeshRenderer: malha legível, nº de boneWeights, nº de ossos, quantos ossos são OS MESMOS Transforms dos ossos humanoides do Animator,
// quantos têm o MESMO NOME, e os 6 primeiros nomes. Grava em medidas/pele_ossos.txt.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script {
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var j = PipaVerse.Jogador.Atual; Vector3 pj = j != null ? j.transform.position : Vector3.zero;
    var p = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None)
      .Where(x => x.enabled && x.npcGenies && x.Animator != null && x.Animator.isHuman)
      .OrderBy(x => (x.transform.position - pj).sqrMagnitude).FirstOrDefault();
    if (p == null) return "nenhum Personagem Genies humanoide";
    var an = p.Animator; var hum = new HashSet<Transform>(); var nomes = new HashSet<string>();
    foreach (HumanBodyBones h in System.Enum.GetValues(typeof(HumanBodyBones))) {
      if (h == HumanBodyBones.LastBone) continue; var t = an.GetBoneTransform(h); if (t != null) { hum.Add(t); nomes.Add(t.name); }
    }
    var sb = new System.Text.StringBuilder($"NPC {p.name} | Animator {an.name} ossos humanoides {hum.Count} (ex.: {string.Join(",", nomes.Take(5))})\n");
    foreach (var r in an.GetComponentsInChildren<SkinnedMeshRenderer>(true)) {
      var m = r.sharedMesh; var bs = r.bones ?? new Transform[0];
      int mesmo = bs.Count(b => b != null && hum.Contains(b)), nome = bs.Count(b => b != null && nomes.Contains(b.name));
      int bw = 0; string leg = "?";
      if (m != null) { leg = m.isReadable ? "legível" : "NÃO legível"; try { bw = m.boneWeights.Length; } catch { bw = -1; } }
      sb.AppendLine($"  {r.name} ativo={r.enabled && r.gameObject.activeInHierarchy} malha={(m != null ? m.name : "null")} {leg} vért={(m != null ? m.vertexCount : 0)} boneWeights={bw} ossos={bs.Length} mesmoTransform={mesmo} mesmoNome={nome} raiz={(r.rootBone != null ? r.rootBone.name : "null")} ex.: {string.Join(",", bs.Where(b => b != null).Take(6).Select(b => b.name))}");
    }
    var s = sb.ToString(); System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs/medidas/pele_ossos.txt", s);
    return s.Replace("\"", "'");
  }
}
