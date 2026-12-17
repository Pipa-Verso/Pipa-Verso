using UnityEngine;
public static class Script { public static string Run() { var j = PipaVerse.Jogador.Atual; var c = Camera.main; return $"jogador {(j ? j.transform.position.ToString("F1") : "-")} camera {(c ? c.transform.position.ToString("F1") : "-")} hora {PipaVerse.CicloDiaNoite.Hora:F1}"; } }
