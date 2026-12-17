# P01 23/11/2026 (medido no Play): bike sem pedalar (W solto) parava no meio da subida da funbox e ficava parada na rampa
# ("TRAVOU" a 0,76 m, v = 0): fora do modo rampa a velocidade da bike só vinha da tecla, sem gravidade ao longo do chão.
# Edição pontual no Pedalar.cs. Ensaio: python aplicar_bike2.py <cópia.cs> <pasta_antes>
import sys, shutil, datetime
F = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts\Pedalar.cs"
A = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-23\p01_skate_rampa\antes"
if len(sys.argv) > 2: F, A = sys.argv[1], sys.argv[2]
t = open(F, encoding="utf-8", newline="").read()
shutil.copy(F, A + r"\Pedalar_" + datetime.datetime.now().strftime("%Y-%m-%d_%H%M") + "_bike2.cs")
velho = '''            if (pulando && frCru > -0.1f) v = vAntes;                                        // 03/11/2026: pulando segue para frente (não perde velocidade)'''
novo = '''            if (pulando && frCru > -0.1f) v = vAntes;                                        // 03/11/2026: pulando segue para frente (não perde velocidade)
            // P01 23/11: sem pedalar (W solto) a gravidade age ao longo do chão: desce a rampa ganhando velocidade e, se parar na
            // subida, volta de ré. Pedalando (W) o pedal segura a velocidade como antes. Parada em ladeira suave (< 8°) não anda
            // sozinha (o pé no chão segura).
            if (!pulando && man == null && frCru <= 0.1f && !descendo && cc.isGrounded)
            {
                bike.NoChao(transform.position, Tri.Rot(yaw), out var rotChao);
                float sy = (rotChao * Vector3.forward).y;                                      // seno da inclinação no rumo
                if (Mathf.Abs(v) > 0.3f || Mathf.Abs(sy) > 0.14f) v += -gravidadeRolar * sy * dt;
            }'''
velho = velho.replace("\n", "\r\n"); novo = novo.replace("\n", "\r\n")
if t.count(velho) != 1: sys.exit("ERRO: trecho aparece %dx" % t.count(velho))
t = t.replace(velho, novo)
open(F, "w", encoding="utf-8", newline="").write(t)
print("ok Pedalar.cs (bike2)")
