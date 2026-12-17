# 30/11 b19: devolve ProjectSettings.asset do original ao do git (HEAD) mantendo SÓ o bloco m_BuildTargetIcons que o i04 gravou
# (lei editor-salva-projectsettings: o editor regrava símbolos/versões ao abrir); VersionControlSettings volta ao HEAD.
import io, subprocess, sys
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-29\i04_icone"); from aplicar import bloco_icones
R = r"D:\Pipa Verse\Pipa-Verse"; P = R + r"\PipaVerse-Unity63\ProjectSettings\ProjectSettings.asset"
atual = io.open(P, encoding="utf-8", newline="").read()
head = subprocess.run(["git", "-C", R, "show", "HEAD:PipaVerse-Unity63/ProjectSettings/ProjectSettings.asset"], capture_output=True).stdout.decode("utf-8")
bo = bloco_icones(atual); ls, a, b = bloco_icones(head)
novo = "".join(ls[:a] + bo[0][bo[1]:bo[2]] + ls[b:])
io.open(P, "w", encoding="utf-8", newline="").write(novo)
subprocess.run(["git", "-C", R, "checkout", "--", "PipaVerse-Unity63/ProjectSettings/VersionControlSettings.asset"])
print("ProjectSettings: HEAD + bloco do ícone (%d linhas); guid do ícone citado %d vezes" % (bo[2] - bo[1], novo.count("083c5a1e6fcf41e7ad798ceb33cca296")))
