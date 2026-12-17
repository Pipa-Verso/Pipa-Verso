var jog = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>(); var cc = jog.GetComponent<UnityEngine.CharacterController>();
cc.enabled = false; jog.transform.position = new UnityEngine.Vector3(420f, 3.4f, -12f); cc.enabled = true; return "ok";
