var cam = UnityEngine.GameObject.Find("ColisaoCamera"); int n = 0;
var lixo = new System.Collections.Generic.List<UnityEngine.GameObject>();
foreach (UnityEngine.Transform t in cam.transform) if (t.name.StartsWith("cam_escada_") && !t.name.StartsWith("cam_escada_14")) lixo.Add(t.gameObject);
foreach (var g in lixo) { UnityEngine.Object.DestroyImmediate(g); n++; }
bool a = UnityEditor.EditorApplication.ExecuteMenuItem("Pipa Verse/Escadas/Colocar escadas das lajes");
bool b = UnityEditor.EditorApplication.ExecuteMenuItem("Pipa Verse/Escadas/Colocar escadas de ferro");
return "cam_velhas=" + n + " laje=" + a + " ferro=" + b;
