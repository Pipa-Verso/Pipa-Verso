p = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Editor\ExportarGodot\ExportarGodotAvatar.cs"
s = open(p, encoding="utf-8").read()
errado = "f.Replace('" + "\\" + "', '/')"          # f.Replace('\', '/')  (inválido)
certo = "f.Replace('" + "\\\\" + "', '/')"         # f.Replace('\\', '/')
n = s.count(errado)
s = s.replace(errado, certo)
open(p, "w", encoding="utf-8").write(s)
print("trocados:", n)
