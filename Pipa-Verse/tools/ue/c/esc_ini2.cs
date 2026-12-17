var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>();
var cc = j.GetComponent<UnityEngine.CharacterController>(); if (cc) cc.enabled = false;
j.transform.position = new UnityEngine.Vector3(4f, 0.1f, 50.5f); if (cc) cc.enabled = true;
UnityEngine.Physics.SyncTransforms();
PipaVerse.Jogo.DirTeste = new UnityEngine.Vector3(0, 0, -1); PipaVerse.Jogo.CorrerTeste = false;
return "subindo";
