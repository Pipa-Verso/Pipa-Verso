using UnityEditor;
using System;
using System.Linq;
using System.Reflection;
using System.Text;

public static class Script
{
    public static string Run()
    {
        int stopped = 0;
        var names = new StringBuilder();
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            var name = assembly.GetName().Name ?? "";
            if (!name.StartsWith("PipelineRunScript_pv_t1_vigia_", StringComparison.Ordinal)) continue;
            var type = assembly.GetType("Script", false);
            var method = type?.GetMethod("Q", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (method == null) continue;
            var callback = (EditorApplication.CallbackFunction)Delegate.CreateDelegate(typeof(EditorApplication.CallbackFunction), method);
            EditorApplication.update -= callback;
            stopped++;
            names.Append(name).Append(" ");
        }
        return $"stopped={stopped}; watchers={names}";
    }
}
