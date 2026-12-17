using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using PipaVerse;
public static class Script {
  const BindingFlags F=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
  public static string Run(){
    if(!Application.isPlaying || SceneManager.GetActiveScene().name!="ReeloCity" || GameObject.Find("ReeloCityBairros")==null) return "ABORTED: requires active ReeloCity Play";
    if(!PipaVerse.Demo.EstadoDemo.SemGravar) return "ABORTED: SemGravar=false";
    var j=UnityEngine.Object.FindFirstObjectByType<Jogo>(); if(j==null || j.gameObject.scene!=SceneManager.GetActiveScene()) return "ABORTED: Jogo missing/outside active scene";
    var t=typeof(Jogo); var noQuarto=t.GetProperty("NoQuarto",F); var vindo=t.GetField("vindoDoQuarto",F); var continuar=t.GetMethod("ContinuarExplorando",F); var locked=t.GetField("everLocked",F);
    if(noQuarto==null || (bool)noQuarto.GetValue(j,null) || vindo==null || continuar==null || locked==null) return "ABORTED: external-scene transition contract missing/NoQuarto=true";
    vindo.SetValue(j,true); continuar.Invoke(j,null); locked.SetValue(j,true);
    var tela=t.GetField("tela",F); var menu=t.GetField("menu",F); bool menuOpen=false;
    var m=menu?.GetValue(j); var aberto=m?.GetType().GetProperty("Aberto",F); if(aberto!=null) menuOpen=(bool)aberto.GetValue(m,null);

    return "SCREEN="+tela?.GetValue(j)+" menuOpen="+menuOpen+" scene="+SceneManager.GetActiveScene().name+" NoQuarto="+noQuarto.GetValue(j,null)+" SemGravar="+PipaVerse.Demo.EstadoDemo.SemGravar+"; normal city continuation, room route bypassed for external test; no kite input";
  }
}

