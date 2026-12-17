// item 4 (29/10/2026): mede o marcador do cão no GPS (alvo, rótulo, ícone no minimapa/mapa)
using System.Linq; using System.Reflection; using UnityEngine; using UnityEngine.UI;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public; var T = typeof(PipaVerse.Jogo);
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = (PipaVerse.Jogador)T.GetField("jogador", F).GetValue(j);
  var gps = Object.FindFirstObjectByType<PipaVerse.UI.GpsMapa>(); if (gps == null) return "sem gps";
  var G = typeof(PipaVerse.UI.GpsMapa);
  var s = $"jog={jog.Posicao:F1} rotulo='{gps.RotuloDoAlvo}' seguindo={G.GetField("seguindo", F).GetValue(gps)} alvo={(gps.Alvo.HasValue ? gps.Alvo.Value.ToString("F1") : "-")}";
  var cao = GameObject.Find("Cachorro_Mandado"); if (cao) s += $" cao={cao.transform.position:F1} distAlvoCao={(gps.Alvo.HasValue ? Vector3.Distance(gps.Alvo.Value, cao.transform.position).ToString("F2") : "-")}";
  var icos = Object.FindObjectsByType<Image>(FindObjectsSortMode.None).Where(i => i.enabled && i.gameObject.activeInHierarchy && i.sprite != null && i.sprite.texture != null && i.sprite.texture.name.StartsWith("cachorro")).ToArray();
  s += $" iconesCao={icos.Length}"; foreach (var i in icos) s += $" [{i.transform.parent.parent.name}/{i.transform.parent.name} {i.sprite.texture.name} anc={((RectTransform)i.transform.parent).anchoredPosition:F0}]";
  var rot = Object.FindObjectsByType<Text>(FindObjectsSortMode.None).Where(t => t.gameObject.activeInHierarchy && t.name == "t" && t.transform.parent.name == "rotulo").Select(t => t.text + "/" + t.transform.parent.Find("d").GetComponent<Text>().text);
  s += " rotulos=" + string.Join(",", rot);
  return s; } }
