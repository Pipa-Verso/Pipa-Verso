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
    var t=typeof(Jogo); var tela=t.GetField("tela",F); var menu=t.GetField("menu",F); var locked=t.GetField("everLocked",F); var enter=t.GetMethod("EntrarNoJogo",F);
    if(tela==null || menu==null || locked==null || enter==null) return "ABORTED: game screen contract missing";
    var menuObj=menu.GetValue(j); if(menuObj==null) return "ABORTED: menu missing";
    var show=menuObj.GetType().GetMethod("Mostrar",F,null,new[]{typeof(bool),typeof(bool),typeof(bool)},null);
    if(show==null) return "ABORTED: MenuInicial.Mostrar contract missing";
    show.Invoke(menuObj,new object[]{false,false,false}); enter.Invoke(j,null); locked.SetValue(j,true);
    var aberto=menuObj.GetType().GetProperty("Aberto",F); bool menuOpen=aberto!=null && (bool)aberto.GetValue(menuObj,null); return "SCREEN="+tela.GetValue(j)+" menuOpen="+menuOpen+" scene="+SceneManager.GetActiveScene().name+" SemGravar="+PipaVerse.Demo.EstadoDemo.SemGravar+"; no kite input sent";
  }
}


