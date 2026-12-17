// item 4 (29/10/2026): no Play, põe o jogador perto do portão do mandado e dispara o evento "mandado" do Cap. 1 (só para teste/prints)
using System.Collections; using System.Reflection; using UnityEngine;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public; var T = typeof(PipaVerse.Jogo);
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = (PipaVerse.Jogador)T.GetField("jogador", F).GetValue(j);
  // teste: se o save começou dentro de um interior/quarto, volta ao mundo e o minimapa aparece como no jogo normal
  if (T.GetField("interiorAtual", F)?.GetValue(j) != null) T.GetMethod("SairInterior", F)?.Invoke(j, null);
  var p = (Vector3)T.GetMethod("P", F, null, new[] { typeof(string) }, null).Invoke(j, new object[] { "mandado_portao" });
  var alvo = p + new Vector3(8f, 0f, -14f);
  if (Physics.Raycast(alvo + Vector3.up * 3f, Vector3.down, out var h, 10f)) alvo.y = h.point.y + 0.05f;
  jog.Teleportar(alvo);
  Object.FindFirstObjectByType<PipaVerse.UI.GpsMapa>().MostrarMini(true);
  var co = (IEnumerator)T.GetMethod("Mandado", F).Invoke(j, new object[] { (System.Action)(() => Debug.Log("[item4] mandado ok")) });
  j.StartCoroutine(co); return "mandado iniciado; jogador em " + jog.Posicao; } }
