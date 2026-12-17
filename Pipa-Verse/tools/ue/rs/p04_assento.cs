using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var s = ""; foreach (var a in Object.FindObjectsByType<PipaVerse.AssentoNpc>(FindObjectsSortMode.None)) {
    var pes = a.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>(); var p = a.GetComponent<PipaVerse.Personagem>();
    s += $"{a.name} lugar={(a.Lugar != null ? a.Lugar.nome + " pos " + a.Lugar.pos.ToString("F2") + " olhar " + a.Lugar.olhar.ToString("F2") : "-")} medido={a.Medido} dentro={a.Dentro}/{a.Pontos} subida={a.Subida:F3} frente={a.Frente:F3} semSol={a.SemSolucao} VALENDO={a.Valendo} banco=[{a.BancoMedido}] clipe={p?.Animacao} pes: elev={pes?.elevacao:F3} susp={pes?.suspenso} plantar={pes?.plantarSentado} folgaPe={pes?.CadeiraFolgaPe:F3} joelho={pes?.CadeiraJoelho:F0} tornoz={pes?.CadeiraTornozelo:F0} pend={pes?.CadeiraPendurado}\n";
  } return s; } }
