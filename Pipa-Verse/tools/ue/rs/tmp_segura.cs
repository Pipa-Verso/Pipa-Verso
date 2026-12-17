using UnityEngine;
public static class Script { public static string Run() { var j = PipaVerse.Jogador.Atual; var cc = j.GetComponent<CharacterController>(); cc.enabled = false; j.transform.position = new Vector3(761.6f, 2f, 32f); return "segurando " + j.transform.position; } }
