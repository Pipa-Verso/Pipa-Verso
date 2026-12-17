using UnityEngine; using System.Reflection;
public static class Script { const string ARG="@ARG@"; public static string Run(){ var e=Object.FindFirstObjectByType<PipaVerse.Historia.EscolhaUI>(); if(e==null) return "sem EscolhaUI";
 if(ARG=="abrir"){ e.Perguntar("Digo","(teste) O Digo te olha desconfiado.",new[]{"Admitir","Inventar"},k=>{}); return "aberta ativa="+e.Ativa; }
 e.Cancelar(); return "fechada ativa="+e.Ativa; } }
