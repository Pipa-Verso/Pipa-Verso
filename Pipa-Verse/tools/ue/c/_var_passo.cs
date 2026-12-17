var BF = System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance; var jg = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>();
if (7 == 0) { typeof(PipaVerse.Jogo).GetMethod("Qualidade", BF).Invoke(jg, new object[] { 2 }); PipaVerse.CicloDiaNoite.DefinirHora(21f); }
var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>(); float y = UnityEngine.Physics.Raycast(new UnityEngine.Vector3(4f, 80f, 56.5f), UnityEngine.Vector3.down, out var h, 200f) ? h.point.y : 0f;
j.Teleportar(new UnityEngine.Vector3(4f, y + 0.1f, 56.5f));
var rig = (PipaVerse.CameraRig)typeof(PipaVerse.Jogo).GetField("rig", BF).GetValue(jg); rig.yaw = 7 * 0.785f; rig.pitch = 0.05f;
return "ok";
