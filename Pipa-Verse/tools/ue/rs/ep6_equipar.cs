// 03/12/2026 (ep. 6, Eduardo: "pipas coloridas"): SÓ NO PLAY e sem gravar (sem_gravar): veste na pipa equipada a skin de uma das
// 49 pipas-modelo coloridas (Raia_chevron, rabiola de fitas amarela) e reaplica a aparência pelo método do jogo
// (Jogo.AplicarPipaEquipada). O save no disco não muda (EstadoDemo.SemGravar). Também conta as rabiolas desenhadas com fitas.
using System.Linq; using System.Reflection; using UnityEngine;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    if (!PipaVerse.Demo.EstadoDemo.SemGravar) return "SemGravar desligado: nada feito";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var estado = (PipaVerse.Demo.EstadoDemo)typeof(PipaVerse.Jogo).GetField("estado", F).GetValue(j);
    var skin = PipaVerse.Demo.Catalogo.Itens.FirstOrDefault(i => i.modeloRef == "Raia_chevron");
    if (skin == null) return "skin Raia_chevron não achada";
    var p = PipaVerse.Demo.Equip.PipaEquipada(estado.equip);
    if (p == null) return "sem pipa equipada";
    p.skin = skin.id;
    typeof(PipaVerse.Jogo).GetMethod("AplicarPipaEquipada", F).Invoke(j, null);
    var rabs = Object.FindObjectsByType<PipaVerse.RabiolaFitas>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
    var mis = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>();
    return $"pipa '{p.nome}' com a skin {skin.id} ({skin.nome}); modelo {mis.pipaJogador.ModeloAtual}; RabiolaFitas na cena: {rabs}";
  }
}
