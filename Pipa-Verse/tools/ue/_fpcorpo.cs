var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>();
var f = typeof(PipaVerse.Jogo).GetField("rig", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
var r = (PipaVerse.CameraRig)f.GetValue(j); r.primeiraPessoa = true;
var a = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Avatares.AvatarJogador>();
int lig = 0, so = 0, des = 0;
foreach (var x in a.GetComponentsInChildren<UnityEngine.Renderer>(true)) { if (!x.enabled || !x.gameObject.activeInHierarchy || x.forceRenderingOff) des++; else if (x.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly) so++; else lig++; }
return "1a pessoa: renderers visiveis " + lig + ", so sombra (cabeca) " + so + ", desligados " + des;
