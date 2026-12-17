#if UNITY_EDITOR
using System; using System.IO; using System.Linq; using System.Reflection; using System.Text; using UnityEditor; using UnityEngine;
namespace PipaVerse.Web
{
    public static class WebVariantes2
    {
        public static void Info()
        {
            var sb = new StringBuilder();
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] ts; try { ts = asm.GetTypes(); } catch (ReflectionTypeLoadException e) { ts = e.Types.Where(t => t != null).ToArray(); }
                foreach (var t in ts)
                {
                    foreach (var m in t.GetMembers(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
                    {
                        Type mt = m is PropertyInfo pi ? pi.PropertyType : m is FieldInfo fi ? fi.FieldType : m is MethodInfo mi ? mi.ReturnType : null;
                        if (mt != null && mt.Name == "ShaderBuildSettings" && t.Name != "ShaderBuildSettings") sb.AppendLine($"USO {t.FullName}.{m.Name} ({m.MemberType})");
                    }
                }
                foreach (var t in ts.Where(t => t.Name == "ShaderVariantGenerationMode" || t.Name == "KeywordOverrideInfo"))
                {
                    sb.AppendLine($"TIPO {t.FullName} ({asm.GetName().Name}) {(t.IsEnum ? string.Join(",", Enum.GetNames(t)) : "")}");
                    foreach (var m in t.GetMembers(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)) sb.AppendLine("   " + m.MemberType + " " + m);
                }
            }
            foreach (var p in new[] { "Assets/PipaVerse/AvatarProprio/Shaders/Shaders/MegaSkin/MegaSkin_P.shadergraph", "Packages/com.unity.render-pipelines.universal/Shaders/Lit.shader" })
            {
                var s = AssetDatabase.LoadAssetAtPath<Shader>(p);
                sb.AppendLine("SHADER " + p + " palavras: " + string.Join(" ", s.keywordSpace.keywords.Select(k => k.name + (k.isDynamic ? "(d)" : "") + (k.isOverridable ? "(o)" : ""))));
            }
            File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/web/variantes_api.txt", sb.ToString());
        }
    }
}
#endif
