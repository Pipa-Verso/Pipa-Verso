// Levantamento (só lê): por morador, animação pedida (Animacao), clipe real tocando, nomes da ficha (andar/espera), pés x chão.
using UnityEngine; using System.Linq; using System.Reflection; using System.Collections.Generic;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var bf = BindingFlags.NonPublic | BindingFlags.Instance; var sb = new System.Text.StringBuilder(); var pedidos = new Dictionary<string, int>();
  foreach (var m in Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None)) {
    var p = m.GetComponent<PipaVerse.Personagem>(); var av = m.GetComponent<PipaVerse.Avatares.AvatarJogador>();
    string real = (string)typeof(PipaVerse.Personagem).GetField("nomeReal", bf).GetValue(p);
    var info = m.info; string nomes = info != null ? $"andar={info.andar} espera={info.espera} kind={info.kind}" : "";
    float pe = float.NaN, chao = float.NaN;
    if (av && av.AnimatorVisivel) { var a = av.AnimatorVisivel; var l = a.GetBoneTransform(HumanBodyBones.LeftFoot); var r = a.GetBoneTransform(HumanBodyBones.RightFoot);
      if (l && r) { pe = Mathf.Min(l.position.y, r.position.y); if (Physics.Raycast(new Vector3(l.position.x, pe + 1.5f, l.position.z), Vector3.down, out var h, 4f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) chao = h.point.y; } }
    var k = $"{p.Animacao}->{real}"; pedidos[k] = pedidos.TryGetValue(k, out var c) ? c + 1 : 1;
    sb.Append($"{m.name}: {p.Animacao}->{real} [{nomes}] pé-chão {(pe - chao):F2} raizY {m.transform.position.y:F2} || "); }
  return "PEDIDOS: " + string.Join(", ", pedidos.OrderByDescending(x => x.Value).Select(x => x.Key + " x" + x.Value)) + " ## " + sb; } }
