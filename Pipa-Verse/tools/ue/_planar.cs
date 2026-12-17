var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>(); var cc = j.GetComponent<UnityEngine.CharacterController>();
cc.enabled = false; j.transform.position = new UnityEngine.Vector3(4f, 14f, 56.5f); cc.enabled = true;
var pl = j.GetComponent<PipaVerse.Planador>();
var f = UnityEngine.Vector3.forward * 5f;
bool ok = pl.TentarComecar(new PipaVerse.Intencao { jump = true, dir = UnityEngine.Vector3.forward }, f, -1f);
return "comecou=" + ok + " ativo=" + pl.Ativo;
