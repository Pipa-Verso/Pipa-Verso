// agente C (setores) 04/11/2026: divide o cenário visual em cenas de setor (teste: grava as cenas em WebGerado, não registra Addressables, não salva a ReeloCity).
using UnityEditor; using UnityEngine;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: fora do Play";
    return PipaVerse.Web.WebSetoresCenas.Dividir(false);
  }
}
