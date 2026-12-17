using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var c = Camera.main; return c.name + ": " + string.Join(", ", c.GetComponents<MonoBehaviour>().Select(m => m.GetType().Name)) + " | pai " + (c.transform.parent ? c.transform.parent.name : "-"); } }
