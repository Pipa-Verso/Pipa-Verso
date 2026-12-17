var sb = new System.Text.StringBuilder();
foreach (var n in new[]{"Cuboid_493","Cuboid_237","Cuboid_582","Cuboid_887","Cuboid_908"}) sb.AppendLine(PipaVerse.Editor.EscadasLaje.Diagnosticar(n));
System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/diag_laje.txt", sb.ToString());
return "ok";
