// 26/11/2026 (ANDAR_NPCS): chaves TEMPORÁRIAS DE MEDIDA, só neste Play (não são solução; nada é gravado no jogo).
// x = um ou mais pares:
//   nat=<m/s>          põe Personagem.NaturalAndarNovoNpc nesse valor (o jogo não lê mais esse campo desde c8d104009; fica para medidas antigas)
//   quem=<nome>        de quem são os componentes do "pes=" (espaços escritos com ~; padrão "Empinador")
//   pes=0|1            desliga/liga o PesNoChaoNpc e o SolaDepoisDeTudo dos personagens cujo nome contém "quem": sem eles nada mexe no quadril nem
//                      no pé depois do clipe (PesNoChaoNpc.cs:741–745 leva o quadril ao do motor nos TRÊS eixos; :784 sobe/desce; TravarPes :469).
//                      Atenção: nos moradores o PesNoChaoNpc também é quem leva o corpo visível ao motor — desligado, o corpo pode ficar para trás;
//                      é medida, e o próximo "pes=1" religa.
// O LimitePernasNpc é chave global (LimitePernasNpc.LigadoNpc): quem desliga é o medidor (jb_npcs "limoff").
// Devolve o estado depois da troca.
using UnityEngine; using System.Linq; using System.Globalization;
public static class Script { const string ARG = "x";
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    string r = "", quem = "Empinador";
    foreach (var par in ARG.Split(' ')) { var kv = par.Split('='); if (kv.Length != 2) continue;
      if (kv[0] == "quem") quem = kv[1].Replace('~', ' ');
      else if (kv[0] == "nat") { float antes = PipaVerse.Personagem.NaturalAndarNovoNpc; PipaVerse.Personagem.NaturalAndarNovoNpc = float.Parse(kv[1], CultureInfo.InvariantCulture); r += $"natural {antes} -> {PipaVerse.Personagem.NaturalAndarNovoNpc}; "; }
      else if (kv[0] == "pes") { bool liga = kv[1] == "1"; int n = 0, np = 0;
        foreach (var p in Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { if (p == null || !p.name.Contains(quem)) continue; np++;
          foreach (var c in p.GetComponentsInChildren<MonoBehaviour>(true).Concat(p.GetComponentsInParent<MonoBehaviour>(true))) { if (c == null) continue; var nm = c.GetType().Name; if (nm == "PesNoChaoNpc" || nm == "SolaDepoisDeTudo") { if (c.enabled != liga) { c.enabled = liga; n++; } } } }
        r += $"PesNoChaoNpc/SolaDepoisDeTudo de \"{quem}\" ({np} personagens) {(liga ? "LIGADOS" : "DESLIGADOS")}: {n} componentes trocados; "; } }
    return r == "" ? "uso: [quem=<nome~com~til>] pes=0|1 [nat=<m/s>]" : "medida: " + r.Trim();
  }
}
