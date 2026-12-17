var BF = System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance; var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>();
var rig = (PipaVerse.CameraRig)typeof(PipaVerse.Jogo).GetField("rig", BF).GetValue(j); rig.yaw = 2.6f; rig.pitch = 0.12f; rig.distancia = 6f;
return "camera virada; " + PipaVerse.Mundo.StreamingSetores.Estado;
