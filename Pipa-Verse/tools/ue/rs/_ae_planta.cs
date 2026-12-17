using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var c = new Vector3(-95f, 0f, -236f);
  var pl = GameObject.Find("Plantas_fundo"); if (pl == null) return "sem Plantas_fundo";
  var alvo = pl.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("FitaDagua")).Select(t => t.position)
    .Where(p => { var n = PipaVerse.AguaMundo.Nivel(p); return n != null && n.Value - p.y > 2.2f; }).OrderBy(p => (p - c).sqrMagnitude).First();
  float ag = PipaVerse.AguaMundo.Nivel(alvo).Value;
  j.Teleportar(new Vector3(alvo.x + 3f, ag - 1f, alvo.z)); PipaVerse.Jogo.DirTeste = null;
  j.facing = Mathf.Atan2(-1f, 0f);
  return "perto da planta em " + alvo.ToString("F1") + " prof " + (ag - alvo.y).ToString("F1");
} }
