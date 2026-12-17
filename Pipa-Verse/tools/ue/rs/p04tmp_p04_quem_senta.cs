// 25/11/2026 (P04_V5b): quem está sentado num banco? Banco_027 = "<nome do banco>". Devolve o nome do objeto raiz do NPC (clipe "sentado*")
// com o quadril mais perto do centro do renderer desse banco (até 1,5 m) e a distância; o jogador vai para 4 m à frente do banco.
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { const string ARG = "Banco_027";
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var b = Resources.FindObjectsOfTypeAll<GameObject>().Where(g => g.name == ARG && g.scene.IsValid() && g.GetComponent<MeshRenderer>() != null).Select(g => g.GetComponent<MeshRenderer>()).FirstOrDefault();
    if (b == null) return "banco não carregado: " + ARG;
    var c = b.bounds.center; var j = PipaVerse.Jogador.Atual;
    var lc = PipaVerse.LugaresCidade.Instancia; var l = lc != null ? lc.lugares.FirstOrDefault(x => x.nome == ARG) : null;
    if (j != null) { var p = (l != null ? l.chegada + l.olhar * 4f : c + Vector3.forward * 4f); if (UnityEngine.AI.NavMesh.SamplePosition(p, out var h, 4f, UnityEngine.AI.NavMesh.AllAreas)) p = h.position; j.Teleportar(p); }
    var s = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None)
      .Where(x => x.Animator != null && x.Animator.isHuman && (x.Animacao ?? "").StartsWith("sentado"))
      .Select(x => (x, d: Vector3.Distance(new Vector3(x.Animator.GetBoneTransform(HumanBodyBones.Hips).position.x, 0, x.Animator.GetBoneTransform(HumanBodyBones.Hips).position.z), new Vector3(c.x, 0, c.z))))
      .Where(t => t.d < 1.5f).OrderBy(t => t.d).FirstOrDefault();
    if (s.x == null) return $"ninguém sentado no {ARG} (centro {c:F2})";
    var raiz = s.x.transform; var m = s.x.GetComponentInParent<PipaVerse.Morador>(); string nome = m != null ? m.name.Replace("(Clone)", "").Trim() : raiz.name;
    return $"SENTADO_NO_BANCO={nome} quadril a {s.d:0.00} m do centro do {ARG}";
  }
}
