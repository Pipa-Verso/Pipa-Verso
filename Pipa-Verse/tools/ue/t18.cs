var pos = new UnityEngine.Vector3(0, 1.5f, 95); var alvo = new UnityEngine.Vector3(0, 0, 105);
var ch = UnityEngine.GameObject.Find("ChaoIrregular/grama_obj2_85fddd/grama_obj2_85fddd_200_600").GetComponent<UnityEngine.MeshRenderer>();
var pan = UnityEngine.GameObject.Find("ReeloCity/Panorama");
ch.receiveShadows = false; Foto("Z_semsombra", pos, alvo, 640, 400); ch.receiveShadows = true;
pan.SetActive(false); Foto("Z_sempanorama", pos, alvo, 640, 400); pan.SetActive(true);
var sol = UnityEngine.GameObject.Find("Sol").GetComponent<UnityEngine.Light>(); var sh = sol.shadows; sol.shadows = UnityEngine.LightShadows.None; Foto("Z_solsemsombra", pos, alvo, 640, 400); sol.shadows = sh;
return "ok " + sol.transform.forward;
