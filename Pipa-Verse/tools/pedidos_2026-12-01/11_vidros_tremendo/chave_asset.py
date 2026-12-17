# Para malhas .asset (YAML) do original: nome+triângulos de cada submalha-objeto e as geradas na cópia com a MESMA chave
# (reaproveitadas pelo WebLod/WebCirurgia) e a data delas x data da fonte. Só lê. uso: python chave_asset.py rel1.asset rel2.asset ...
import os, re, sys, glob, datetime
ORIG = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63"; GER = r"D:\Pipa Verse\PipaVerse-Web\Assets\WebGerado"
d = lambda t: datetime.datetime.fromtimestamp(t).strftime('%d/%m %H:%M')
for rel in sys.argv[1:]:
    c = os.path.join(ORIG, rel); g = open(c + ".meta").read().split("guid:")[1].split()[0]; mt = os.stat(c).st_mtime
    t = open(c, encoding="utf-8", errors="ignore").read()
    print(rel, "fonte", d(mt))
    for bloco in t.split("--- !u!43 ")[1:]:
        nome = re.search(r"m_Name: (.*)", bloco).group(1).strip()
        tris = sum(int(x) for x in re.findall(r"indexCount: (\d+)", bloco.split("m_Shapes")[0])) // 3
        limpo = re.sub(r'[<>:"/\|?*]', "_", nome)[:40]
        for h in glob.glob(os.path.join(GER, "*", f"{g}_{glob.escape(limpo)}_{tris}*.asset")):
            mh = os.stat(h).st_mtime
            print(("  VELHA (reaproveitada) " if mh < mt else "  ok "), nome, tris, os.path.relpath(h, GER), d(mh))
