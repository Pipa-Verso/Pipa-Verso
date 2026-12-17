// t17 rodada15 (16/11/2026) — leva o jogador à CALÇADA CONHECIDA da prova 8 (coordenador: 816,93; 0,12; −12,89, direção 0,94/0/0,34) e o
// segura lá enquanto o chão não carregou (chamar de novo a cada 1 s pelo .sh, até 12 s). Play aberto; não grava nada.
// Resposta: "chao=sim y=<chão> ..." quando há chão (colisor) sob os pés na altura esperada (±0,5 m); senão "chao=nao" (e re-teleporta).
using UnityEngine; using System.Linq;
public static class Script {
  static readonly Vector3 P = new Vector3(816.93f, 0.12f, -12.89f), DIR = new Vector3(0.94f, 0f, 0.34f);
  public static string Run() {
    if (!Application.isPlaying) return "chao=nao fora do Play";
    var jog = PipaVerse.Jogador.Atual; if (jog == null) return "chao=nao sem jogador";
    var hs = Physics.RaycastAll(P + Vector3.up * 2f, Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore).Where(h => !h.collider.transform.IsChildOf(jog.transform)).OrderBy(h => h.distance).ToArray();
    bool chao = hs.Length > 0 && Mathf.Abs(hs[0].point.y - P.y) < 0.5f;
    var alvo = chao ? hs[0].point : P;
    if ((jog.transform.position - alvo).magnitude > 0.3f || !chao) {
      jog.Teleportar(alvo + Vector3.up * 0.05f); jog.facing = PipaVerse.Tri.YawDe(DIR.normalized); jog.transform.rotation = PipaVerse.Tri.Rot(jog.facing); Physics.SyncTransforms();
    }
    return chao ? $"chao=sim y={hs[0].point.y:F3} superficie={hs[0].collider.name} jogador={jog.transform.position.ToString("F2")}" : "chao=nao (segurando o jogador no ponto até carregar)";
  }
}
