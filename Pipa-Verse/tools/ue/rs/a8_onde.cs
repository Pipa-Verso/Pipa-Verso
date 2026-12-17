using UnityEngine;
public static class Script { public static string Run() { var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var c = Camera.main; return $"jogador {(j ? j.transform.position.ToString() : "-")} cam {(c ? c.transform.position.ToString() + " " + c.name : "-")} cams {Camera.allCamerasCount}"; } }
