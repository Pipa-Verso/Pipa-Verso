var t = typeof(UnityEditor.ShaderUtil); var BF = System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public;
System.IO.Directory.CreateDirectory("Assets/PipaVerse/Resources/Shaders");
t.GetMethod("SaveCurrentShaderVariantCollection", BF).Invoke(null, new object[] { "Assets/PipaVerse/Resources/Shaders/VariantesCidade.shadervariants" });
int n = (int)t.GetMethod("GetCurrentShaderVariantCollectionVariantCount", BF).Invoke(null, null); int s = (int)t.GetMethod("GetCurrentShaderVariantCollectionShaderCount", BF).Invoke(null, null);
return $"salvo: {s} shaders, {n} variantes";
