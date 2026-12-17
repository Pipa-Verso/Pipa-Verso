# t19: aplica a edição mínima no Pedalar.cs e AjustesBike.cs ATUAIS do disco (preserva BOM e CRLF). Uso: python -I aplicar.py
import sys
S = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/"

def editar(caminho, trocas):
    raw = open(caminho, 'rb').read()
    bom = raw.startswith(b'\xef\xbb\xbf'); crlf = b'\r\n' in raw
    s = raw.decode('utf-8-sig').replace('\r\n', '\n')
    for a, b in trocas:
        if b in s:
            continue  # já aplicado
        if s.count(a) != 1:
            sys.exit(f"ERRO: trecho nao unico/ausente em {caminho}: {a[:80]!r}")
        s = s.replace(a, b)
    if crlf: s = s.replace('\n', '\r\n')
    open(caminho, 'wb').write((b'\xef\xbb\xbf' if bom else b'') + s.encode('utf-8'))
    print("ok", caminho)

ped = [
("        public static bool? PularSeguradoTeste;\n",
 "        public static bool? PularSeguradoTeste;\n"
 "        /// <summary>12/11/2026 (t19): testes automáticos — true = batida na parede pela regra antiga (perdia velocidade a cada quadro\n"
 "        /// de contato), para medir antes/depois no mesmo Play. Nunca ligado no jogo.</summary>\n"
 "        public static bool BatidaAntigaTeste;\n"),
("            if (Mathf.Abs(v) * cosI >= aj.velQuedaFrontal) { UltimoImpactoReal = Time.time; tAbsorveu = -9f; v *= 1f - cosI; return; }\n"
 "            v *= Mathf.Lerp(1f, aj.retemFrontal, cosI);\n",
 "            // 12/11/2026 (t19, Eduardo: \"só de encostar ele não podia diminuir a velocidade ... tem que jogar do lado e ele\n"
 "            // continuar, não cair por tudo e nem travar\"): era v *= Lerp(1; 0,35; cos) A CADA QUADRO de contato — raspando a 20°\n"
 "            // perdia 22% por quadro e parava em ~0,3 s. Agora: de frente = mais de aj.anguloFrontal (60°) com a parede.\n"
 "            // Só de frente E rápido é batida de verdade; de frente devagar some só a componente contra a parede; de raspão a\n"
 "            // velocidade fica toda e a bike vira para o rumo da parede (desliza).\n"
 "            bool antiga = BatidaAntigaTeste;                                           // só teste: a regra de antes, p/ medir antes/depois\n"
 "            bool deFrente = antiga || cosI >= Mathf.Sin(aj.anguloFrontal * Mathf.Deg2Rad);\n"
 "            if (deFrente && Mathf.Abs(v) * cosI >= aj.velQuedaFrontal) { UltimoImpactoReal = Time.time; tAbsorveu = -9f; v *= 1f - cosI; return; }\n"
 "            if (antiga) v *= Mathf.Lerp(1f, aj.retemFrontal, cosI);\n"
 "            else if (deFrente) v *= Mathf.Sqrt(Mathf.Max(0f, 1f - cosI * cosI));\n"),
("aj.alinharParede * cosI * Mathf.Min(Time.deltaTime, 0.1f)",
 "aj.alinharParede * (antiga ? cosI : 1f) * Mathf.Min(Time.deltaTime, 0.1f)"),
]
aju = [
("        public float velQuedaFrontal = 5.5f;\n",
 "        public float velQuedaFrontal = 5.5f;\n"
 "        /// <summary>12/11/2026 (t19): ângulo com a parede (°) acima do qual o toque é \"de frente\". Abaixo dele é raspão: a bike\n"
 "        /// desliza ao longo da parede sem perder velocidade e nunca cai.</summary>\n"
 "        public float anguloFrontal = 60f;\n"),
]
editar(S + "Bike/AjustesBike.cs", aju)
editar(S + "Pedalar.cs", ped)
