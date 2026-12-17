from pathlib import Path
import shutil,os,sys,statistics
d=Path(__file__).resolve().parent
root=d.parents[3]
os.chdir(root)
web=root.parent/'PipaVerse-Web'
src=root/'PipaVerse-Unity63/Assets/PipaVerse/Scripts'
dest=web/'Assets/PipaVerse/Scripts'
bak=d/'antes5'
pairs={}
def edit(rel,*changes):
 p=src/rel
 q=dest/rel
 b=bak/rel
 b.parent.mkdir(exist_ok=True,parents=True)
 if not b.exists():
  assert p.read_text('utf-8-sig')==q.read_text('utf-8-sig'),rel
  shutil.copy2(p,b)
 s=b.read_text('utf-8-sig')
 for a,c in changes:
  assert s.count(a)==1,(rel,a)
  s=s.replace(a,c)
 for f in [p,q]:
  buf=f.read_bytes()
  data=(s.replace('\n','\r\n') if b'\r\n' in buf else s).encode('utf-8-sig' if buf.startswith(b'\xef\xbb\xbf') else 'utf8')
  assert f.read_text('utf-8-sig') in [s,b.read_text('utf-8-sig')],rel
  pairs[f]=data
edit('Mundo/OrcamentoVideo.cs',
 ('        public static bool Minimo =>','''        // A RAM abaixo de 4 GiB inclui a faixa do Redmi MT6833 (3606 MiB).
        // 300/600 em cada eixo equivale a 1/4 dos pixels no mesmo aspecto.
        public static bool AndroidLeve => Celular && (RamMb <= 4096 || VramMb <= 1024);
        public static bool Minimo =>'''),
 ('Mathf.Min(desejado, TetoMb)','Mathf.Min(desejado, AndroidLeve ? Mathf.Min(TetoMb, RamMb <= 2048 ? 64f : 96f) : TetoMb)'),
 ('(Celular ? 480f : 600f)', '(AndroidLeve ? 300f : Celular ? 480f : 600f)'),
 ('            if (Celular) urp.upscalingFilter', '''            if (AndroidLeve)
            {
                QualitySettings.lodBias = Mathf.Min(QualitySettings.lodBias, 0.35f);
                QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
                QualitySettings.softParticles = false;
            }
            if (Celular) urp.upscalingFilter'''),
 ('Celular ? 32f : RAIO','AndroidLeve ? 24f : Celular ? 32f : RAIO'),
 ('Celular ? 15 : 30','AndroidLeve ? 8 : Celular ? 15 : 30'))
edit('Mundo/Horizonte.cs',
 ('return MORADORES[N];','return OrcamentoVideo.AndroidLeve ? 35f : MORADORES[N];'),
 ('return MIUDOS[N];','return OrcamentoVideo.AndroidLeve ? 22.5f : MIUDOS[N];'),
 ('return MIUDOS_WEB[N];','return OrcamentoVideo.AndroidLeve ? 20f : MIUDOS_WEB[N];'))
edit('Mundo/StreamingSetores.cs',('Visao => VISAO[NivelEf];','Visao => OrcamentoVideo.AndroidLeve ? 25f : VISAO[NivelEf];'))
edit('Mundo/LodPersonagens.cs',
 ('        void Update()','''        void Awake()
        {
            if (!Mundo.OrcamentoVideo.AndroidLeve) return;
            Perto = Mathf.Min(Perto, 17.5f);
            Medio = Mathf.Min(Medio, 45f);
        }

        void Update()'''))
edit('Morador.cs',('            passoCada = camDist < 40f ? 1 : camDist < 120f ? 2 : 4;', '''            // Mantém o tempo acumulado e o passo completo perto do jogador.
            float distanciaPasso = Mundo.OrcamentoVideo.AndroidLeve
                ? 2f * Mathf.Min(camDist, Vector3.Distance(transform.position, player)) : camDist;
            passoCada = distanciaPasso < 40f ? 1 : distanciaPasso < 120f ? 2 : 4;'''))
edit('Jogo.cs',
 ('            Application.targetFrameRate = -1;', '''            Application.targetFrameRate = Mundo.OrcamentoVideo.AndroidLeve ? 30 : -1;'''),
 ('            if (steps == MAX_STEPS) accumulator = 0f;', '''            if (steps == MAX_STEPS) accumulator = 0f;
            if (steps > 0 && moradoresLigados && Mundo.OrcamentoVideo.AndroidLeve)
                SincronizarMoradores();'''),
 ('        void PassoFixo(float dt)', '''        void SincronizarMoradores()
        {
            PM_MoradoresVisual.Begin();
            foreach (var mo in moradores) mo.SincronizarVisual();
            PM_MoradoresVisual.End();
        }

        void PassoFixo(float dt)'''),
 ('''                foreach (var mo in moradores) mo.PassoFixo(dt, jogador.Posicao);
                PM_MoradoresFixo.End();
                PM_MoradoresVisual.Begin();
                foreach (var mo in moradores) mo.SincronizarVisual();
                PM_MoradoresVisual.End();''','''                var posMoradores = jogador.Posicao;
                foreach (var mo in moradores) mo.PassoFixo(dt, posMoradores);
                PM_MoradoresFixo.End();
                if (!Mundo.OrcamentoVideo.AndroidLeve) SincronizarMoradores();'''),
 ('            foreach (var mo in moradores) if (moradoresLigados) mo.Atualizar(dt, rig.camera.transform.position, jogador.Posicao);','''            if (moradoresLigados && moradores.Count > 0)
            {
                var cameraMoradores = rig.camera.transform.position;
                var jogadorMoradores = jogador.Posicao;
                foreach (var mo in moradores) mo.Atualizar(dt, cameraMoradores, jogadorMoradores);
            }'''))
edit('Mundo/DiagnosticoDesempenho.cs',('Windows: {SystemInfo.operatingSystem}', 'Sistema: {SystemInfo.operatingSystem}'),('            Escrever(linha +', '''            if (OrcamentoVideo.AndroidLeve)
                linha += $" | Android leve {Screen.width}x{Screen.height} escala {PerfilGrafico.EscalaAtual:F3} LOD {QualitySettings.lodBias:F2} texturas {QualitySettings.streamingMipmapsMemoryBudget:F0} MB";
            Escrever(linha +'''))
for f,b in pairs.items():f.write_bytes(b)
print(len(pairs)//2)
rows=[[x.strip() for x in l.split('|')] for l in (d/'redmi2.txt').read_text().splitlines() if l.startswith('ReeloCity')][-12:]
for i in [1,4,6,10,13]:
 print(i,statistics.median(float(r[i].replace(',','.')) for r in rows))
