// 03/12/2026 (ep. 6, plano 2): guarda a pipa, monta a BMX livre mais perto em (@X@, 0.05, 61) olhando +X, pedala (FrenteTeste) e
// prende a câmera DO JOGO (yaw/pitch) um pouco virada para as fachadas por 9 s. ARG "parar" desmonta e solta os testes.
using System.Collections; using System.Linq; using System.Reflection; using UnityEngine;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
  public static string Run() { if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador",F).GetValue(j); var pd = jog.GetComponent<PipaVerse.Pedalar>();
    if ("@ARG@" == "parar") { PipaVerse.Pedalar.FrenteTeste = null; PipaVerse.Pedalar.CorrerTeste = null; if (pd.Ativo) pd.Desmontar(); return "parou"; }
    PipaVerse.Jogo.PilotoTeste = false; PipaVerse.Jogo.AlvoPilotoTeste = null; var p = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>().pipaJogador; if (p.InWorld) p.Sumir();
    typeof(PipaVerse.Jogo).GetField("empinando", F)?.SetValue(j, false);
    var pos = new Vector3(@X@f, 0.05f, 61f); if (pd.Ativo) pd.Desmontar(); jog.Teleportar(pos);
    var b = PipaVerse.Bicicleta.Todos.Where(x => x != null && !x.Montada).OrderBy(x => (x.transform.position - pos).sqrMagnitude).FirstOrDefault(); if (b == null) return "sem bike";
    b.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(Vector3.right)); Physics.SyncTransforms();
    bool ok = pd.AlternarMontar(true); j.StartCoroutine(Ir(j)); return $"montar={ok} bike={b.name}"; }
  static IEnumerator Ir(PipaVerse.Jogo j) {
    var rig = (PipaVerse.CameraRig)typeof(PipaVerse.Jogo).GetField("rig",F).GetValue(j); float tx = rig.taxaAssistencia; rig.taxaAssistencia = 0f;
    for (float t = 0; t < 10f && Application.isPlaying; t += Time.deltaTime) {
      if (t > 0.8f) PipaVerse.Pedalar.FrenteTeste = 1f;
      rig.primeiraPessoa = false; rig.distancia = 5f; rig.yaw = 1.2f; rig.pitch = 0.1f; yield return null; }
    PipaVerse.Pedalar.FrenteTeste = 0f; rig.taxaAssistencia = tx; }
}
