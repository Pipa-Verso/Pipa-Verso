bool ok = UnityEditor.EditorApplication.ExecuteMenuItem("Pipa Verse/Animações/Importar clipes Genies do Blender");
var c = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.AnimationClip>("Assets/PipaVerse/Resources/AnimacoesJogadorGenies/pular_correndo.anim");
return "menu=" + ok + " clipe=" + (c != null ? c.length.ToString("F2") + "s humano=" + c.humanMotion : "null");
