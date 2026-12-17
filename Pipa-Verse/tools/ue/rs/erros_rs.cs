public static class Script { public static string Run() {
var t = System.Type.GetType("UnityEditor.LogEntries, UnityEditor"); var sb = new System.Text.StringBuilder();
int n = (int)t.GetMethod("StartGettingEntries").Invoke(null, null);
var e = System.Activator.CreateInstance(System.Type.GetType("UnityEditor.LogEntry, UnityEditor"));
for (int i = 0; i < n; i++) { t.GetMethod("GetEntryInternal").Invoke(null, new object[] { i, e }); var msg = (string)e.GetType().GetField("message").GetValue(e); if (msg.Contains("error CS")) sb.AppendLine(msg.Split('\n')[0]); }
t.GetMethod("EndGettingEntries").Invoke(null, null);
return sb.Length == 0 ? "sem erros compilando=" + UnityEditor.EditorApplication.isCompiling : sb.ToString(); } }
