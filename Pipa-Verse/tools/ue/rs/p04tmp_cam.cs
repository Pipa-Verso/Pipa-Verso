// P04 (teste): põe a Camera.main num ponto olhando outro (se ninguém a mexe, ela fica). 752 2.2 30 760 1.0 45 = "px py pz ax ay az"
using UnityEngine;
public static class Script { const string ARG = "752 2.2 30 760 1.0 45";
  public static string Run() { var a = ARG.Split(' '); var ci = System.Globalization.CultureInfo.InvariantCulture; float F(int i) => float.Parse(a[i], ci);
    var c = Camera.main; var p = new Vector3(F(0), F(1), F(2)); var alvo = new Vector3(F(3), F(4), F(5));
    c.transform.SetPositionAndRotation(p, Quaternion.LookRotation(alvo - p, Vector3.up)); return "cam " + c.transform.position.ToString("F1"); } }
