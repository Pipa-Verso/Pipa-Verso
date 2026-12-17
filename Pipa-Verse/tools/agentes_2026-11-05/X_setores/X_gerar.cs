// agente X (setores) 05/11/2026 — editor da CÓPIA, fora do Play: gera a versão distante v6 na ReeloCity e SALVA a cena (o teste
// em Play carrega a cena do disco). A cena original da cópia está em D:/Pipa Verse/PipaVerse-Web/_X_backup/ReeloCity.unity e volta
// no fim. PESADO vem de X_pesado.txt (LOD mais simples com mais triângulos que isso fica fora das células, com o detalhe original).
using System.IO; using UnityEditor; using UnityEngine;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: fora do Play";
    var f = "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/X_setores/X_pesado.txt";
    if (File.Exists(f)) PipaVerse.Web.WebSetores.PESADO = int.Parse(File.ReadAllText(f).Trim());
    var r = PipaVerse.Web.WebSetores.GerarV6(true);
    return "PESADO=" + PipaVerse.Web.WebSetores.PESADO + " | " + r;
  }
}
