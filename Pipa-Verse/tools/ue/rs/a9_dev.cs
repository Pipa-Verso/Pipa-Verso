using UnityEngine; using UnityEngine.InputSystem;
public static class Script { public static string Run(){ var kb=Keyboard.current; var ms=Mouse.current; string s=$"kb={(kb!=null)} kbEnabled={kb?.enabled} ms={ms?.enabled} focus={Application.isFocused} runInBg={Application.runInBackground} bg={InputSystem.settings.backgroundBehavior} ed={InputSystem.settings.editorInputBehaviorInPlayMode}";
 if(kb!=null&&!kb.enabled) InputSystem.EnableDevice(kb); if(ms!=null&&!ms.enabled) InputSystem.EnableDevice(ms); return s; } }
