// 11/11/2026 (agente item 6): põe o jogador ao lado da criança da conversa da 1.1 e aperta o E dela (aoInteragir), depois
// avança as falas (Dialogo.TesteAvancar) uma por segundo — mostra que o mandado só começa DEPOIS da conversa.
using UnityEngine; using System.Collections; using System.Reflection;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  const BindingFlags B = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo";
  var jog = typeof(PipaVerse.Jogo).GetField("jogador", B)?.GetValue(j);
  var dlg = typeof(PipaVerse.Jogo).GetField("dialogo", B)?.GetValue(j) as PipaVerse.Demo.Dialogo;
  PipaVerse.Demo.Interativo alvo = null;
  foreach (var i in PipaVerse.Demo.Interativo.Todos) if (i != null && i.name == "interativo_cap1_crianca") alvo = i;
  if (alvo == null) return "sem o interativo cap1_crianca";
  var pos = alvo.transform.position + Vector3.right * 1.5f;
  jog.GetType().GetMethod("Teleportar", new[] { typeof(Vector3) })?.Invoke(jog, new object[] { pos });
  string rot = alvo.rotulo;
  IEnumerator Rot() {
    yield return new WaitForSeconds(1.0f);
    Debug.Log("[i6] E em '" + alvo.rotulo + "'");
    alvo.aoInteragir?.Invoke();
    for (int k = 0; k < 4; k++) { yield return new WaitForSeconds(1.5f); if (dlg != null && dlg.Ativo) { Debug.Log("[i6] avança fala"); dlg.TesteAvancar(); } }
  }
  j.StartCoroutine(Rot());
  return "teleporte para " + pos + " e E em '" + rot + "' (em 1 s)"; } }
