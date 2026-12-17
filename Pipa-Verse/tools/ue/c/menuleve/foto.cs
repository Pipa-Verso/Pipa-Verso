var nome = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/c/menuleve/foto_nome.txt").Trim();
UnityEngine.ScreenCapture.CaptureScreenshot("D:/Pipa Verse/Pipa-Verse/production/qa/evidence/" + nome); return "foto " + nome;
