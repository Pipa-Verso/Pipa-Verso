var t = System.Type.GetType("PipaVerse.Editor.EscadasMaoImportar, Assembly-CSharp-Editor");
if (t.GetMethod("ColocarNovas") == null) return "ainda nao compilou";
bool ok = UnityEditor.EditorApplication.ExecuteMenuItem("Pipa Verse/Escadas/Planejar escadas de agarrar");
return "planejar=" + ok;
