import io
p = 'p06_medir_regr.cs'
s = io.open(p, encoding='utf-8').read()
BS = '\\'
def tr(a, b):
    global s
    assert s.count(a) == 1, a[:80]
    s = s.replace(a, b)

tr('            if (m != null) { parV = Mathf.Max(parV, m.Parado); if (m.Parado > 10f) vPar++; } }',
   '''            if (m != null) { parV = Mathf.Max(parV, m.Parado); if (m.Parado > 10f) vPar++;
              // 24/11 (item 9, física única): base de cada roda (centro - raio) x chão real do ChaoMundo, sem o próprio carro
              var vr = g.GetComponent<PipaVerse.VeiculoRodas>();
              if (vr != null && vr.rodas != null) foreach (var rd in vr.rodas) {
                if (rd == null || rd.roda == null) continue; var cR = rd.roda.position;
                if (!PipaVerse.ChaoMundo.Medir(new Vector3(cR.x, cR.y - rd.raio, cR.z), g.transform, out var yC, out _, out _, rd.raio + 0.3f)) continue;
                float fo = cR.y - rd.raio - yC; nRodas++;
                if (Mathf.Abs(fo) > Mathf.Abs(rodaPior)) { rodaPior = fo; rodaQuem = g.name + "/" + rd.roda.name; }
                if (fo > 0.01f) rodaFlut++; else if (fo < -0.01f) rodaEnt++; } } }''')
tr('          var carros = Carros(); int vista = 0, vPar = 0, ativosT = 0; float parV = 0f, parT = 0f;',
   '          var carros = Carros(); int vista = 0, vPar = 0, ativosT = 0, nRodas = 0, rodaFlut = 0, rodaEnt = 0; float parV = 0f, parT = 0f, rodaPior = 0f; string rodaQuem = "";')
tr('vista_parados10;parado_max_todos' + BS + 'n");',
   'vista_parados10;parado_max_todos;rodas_na_vista;roda_pior_m;roda_quem;rodas_flutuando;rodas_enterradas' + BS + 'n");')
tr('"{0:F1};{1};{2};{3};{4:F2};{5};{6:F3};{7};{8:F1};{9};{10:F1}", tt, vista, orcV, ativosT, fMin, pF, pMax, pP, parV, vPar, parT));',
   '"{0:F1};{1};{2};{3};{4:F2};{5};{6:F3};{7};{8:F1};{9};{10:F1};{11};{12:F3};{13};{14};{15}", tt, vista, orcV, ativosT, fMin, pF, pMax, pP, parV, vPar, parT, nRodas, rodaPior, rodaQuem, rodaFlut, rodaEnt));\n'
   '          totRodas += nRodas; totFlut += rodaFlut; totEnt += rodaEnt; if (Mathf.Abs(rodaPior) > Mathf.Abs(rodaPiorG)) { rodaPiorG = rodaPior; rodaQuemG = rodaQuem; }')
tr('var motivos = new Dictionary<string, int>();',
   'var motivos = new Dictionary<string, int>(); int totRodas = 0, totFlut = 0, totEnt = 0; float rodaPiorG = 0f; string rodaQuemG = "";')
tr('PipaVerse.TrafegoCidade.Reciclagens - rec0, orc));',
   'PipaVerse.TrafegoCidade.Reciclagens - rec0, orc + string.Format(ci, " rodas_medidas={0} roda_pior_cm={1:F1} ({2}) rodas_flutuando={3} rodas_enterradas={4}", totRodas, rodaPiorG * 100f, rodaQuemG, totFlut, totEnt)));')
io.open(p, 'w', encoding='utf-8').write(s)
print('ok')
