// T3: retângulos (x, y, largura, altura) no quadro 1672×941 (origem no topo esquerdo) dos componentes do lobby, para comparar com o mapa.
using UnityEngine;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var lobby = GameObject.Find("LobbyOnline/Lobby/quadro"); if (lobby == null) return "sem quadro";
  var q = (RectTransform)lobby.transform; var s = new System.Text.StringBuilder(); var c = new Vector3[4];
  foreach (var n in new[] { "marca", "nav_0", "nav_5", "social", "identificacao", "vaga", "perfil", "carteira", "evento", "missoes", "meu_personagem", "atalhos", "entrar", "cartao_0", "cartao_1", "cartao_2", "clique_avatar" }) {
    var t = q.Find(n) as RectTransform; if (t == null) { s.Append(n).Append("=? | "); continue; }
    t.GetWorldCorners(c); var a = q.InverseTransformPoint(c[1]); var b = q.InverseTransformPoint(c[3]);
    float x = a.x + 836f, y = 470.5f - a.y, w = b.x - a.x, h = a.y - b.y;
    s.Append($"{n}={x:F0},{y:F0} {w:F0}x{h:F0} | "); }
  return s.ToString(); } }
