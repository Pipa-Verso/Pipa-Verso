// o12b: religa o Canvas "Menus" desligado só para a foto
using UnityEngine;
public static class Script { public static string Run() { var m = GameObject.Find("Menus"); var c = m != null ? m.GetComponent<Canvas>() : null; if (c != null) c.enabled = true; return "Menus=" + (c != null && c.enabled); } }
