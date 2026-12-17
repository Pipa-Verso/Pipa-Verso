using System.Linq; using UnityEngine; using UnityEditor; using UnityEngine.InputSystem;
public static class Script { public static string Run() { return "devices="+string.Join(",",InputSystem.devices.Select(d=>d.name+":"+d.layout))+" mouse="+(Mouse.current==null?"null":Mouse.current.name); } }
