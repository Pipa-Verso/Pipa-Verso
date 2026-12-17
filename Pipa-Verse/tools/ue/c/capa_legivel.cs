var p = "Assets/PipaVerse/Resources/Visuals/capa_tecido.fbx";
var mi = UnityEditor.AssetImporter.GetAtPath(p) as UnityEditor.ModelImporter;
mi.isReadable = true; mi.importAnimation = false; mi.animationType = UnityEditor.ModelImporterAnimationType.None; mi.SaveAndReimport();
return "legivel=" + (UnityEditor.AssetImporter.GetAtPath(p) as UnityEditor.ModelImporter).isReadable;
