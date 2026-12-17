'use strict';
// Handlers locais em memória. O armazenamento simula o lote condicional do Nakama.
const assert = require('node:assert/strict');
const crypto = require('node:crypto');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const mod = path.resolve(__dirname, '../../online/servidor/modulo');
const ts = require(path.join(mod, 'node_modules/typescript'));
const source = name => fs.readFileSync(path.join(mod, 'src', name + '.ts'), 'utf8');
const routes = new Map([...source('main').matchAll(/registerRpc\("([a-z_]+)",\s*(\w+)\)/g)]
    .map(m => [m[1], m[2]]));
const js = ts.transpileModule(['config','util','servidor','lobby'].map(source).join('\n'),
    {compilerOptions:{target:ts.ScriptTarget.ES5}}).outputText;
const env = {SEGREDO_CIDADE:crypto.randomBytes(24).toString('hex')};
let db, seq, now, beforeCommit, faixa;
const ctx = vm.createContext({
    Date:{now:()=>now}, SISTEMA:'system', COL_JOGADOR:'jogador',
    travaBeta(){}
});
vm.runInContext(js,ctx);
const key = r => JSON.stringify([r.collection,r.userId,r.key]);
const nk = {
    accountsGetId: ids => ids.filter(id=>faixa[id]!==null).map(userId=>({
        user:{userId,metadata:{faixa:faixa[userId] || '18mais'}}
    })),
    sha256Hash: s => crypto.createHash('sha256').update(s).digest('hex'),
    storageRead: rows => structuredClone(rows.map(r=>db.get(key(r))).filter(Boolean)),
    storageDelete: rows => rows.forEach(r=>db.delete(key(r))),
    storageWrite(rows) {
        if (rows.some(r=>r.collection==='fatear')) {
            assert.equal(rows.length,2);
            assert.ok(rows.every(r=>r.collection==='fatear' && r.userId==='system' &&
                r.permissionRead===0 && r.permissionWrite===0 && r.version));
            assert.ok(!JSON.stringify(rows).includes(env.SEGREDO_CIDADE));
            const hook=beforeCommit;
            beforeCommit=null;
            if (hook) hook();
        }
        for (const r of rows) {
            const prev=db.get(key(r));
            if (r.version==='*' ? prev : r.version && r.version!==prev?.version) throw Error('conflict');
        }
        for (const r of rows) db.set(key(r), structuredClone({...r,version:String(++seq)}));
    }
};
function rpc(name, data, userId) {
    const fn=ctx[routes.get(name)];
    assert.equal(typeof fn,'function');
    return JSON.parse(fn({userId,env},{},nk,JSON.stringify(data)));
}
const salaId='publica:01', cidade='cidade-A', vooId='voo-1';
const auth={segredo:env.SEGREDO_CIDADE};
function status(id=cidade,sala=salaId) {
    rpc('servidor_cidade_status',{...auth,cidade:id,salaId:sala,faixa:'18mais',jogadores:4,
        endereco:'offline.invalid',porta:7000});
}
function reserve(id,users,modo='casual',dono='',vence=0) {
    const s={id,modo,dono,vence,reservas:{},ocupadasCidade:0,nome:id,codigo:'',criadaEm:now};
    assert.ok(ctx.reservar(nk,s,'*',users,24));
    ctx.darSala(nk,users,s);
}
const base={cidade,salaId,vooId,linhaMm:12000,rabiolaMm:1000,ator:'A'};
const event=(tipo,revisao,extra={})=>({...base,tipo,revisao,ordem:revisao+1,eventoId:'e'+revisao,...extra});
const start=(extra={})=>event('inicio',0,{participantes:['A','B','C'],...extra});
const send=p=>rpc('servidor_fatear_evento',{...auth,...p});
const read=(userId='A',id=vooId)=>rpc('fatear_estado',{vooId:id},userId);
const fail=(fn,code)=>assert.throws(fn,e=>e.code===code);
const cut=()=>{send(start()); return send(event('corte',1,{ator:'B',linhaMm:9000}));};
const loose=(tipo,rev,extra={})=>event(tipo,rev,{linhaMm:9000,ator:'B',...extra});
const records=()=>[...db.values()].filter(r=>r.collection==='fatear');
let total=0,failed=0;
function test(label,fn) {
    total++; db=new Map(); seq=0; now=1800000000000; beforeCommit=null; faixa={};
    try {
        status(); reserve(salaId,['A','B','C','D']);
        fn(); console.log('OK',label);
    } catch(e) {
        failed++; console.log('FALHA',label,e.code || e.name,e.stack?.match(/fatear_offline.cjs:\d+/)?.[0] || '');
    }
}
test('sem autenticação de cidade ou com sessão de jogador não há escrita',()=>{
    fail(()=>rpc('servidor_fatear_evento',start()),7);
    fail(()=>send({...start(),segredo:'errado'}),7);
    fail(()=>rpc('servidor_fatear_evento',{...auth,...start()},'A'),7);
    fail(()=>rpc('fatear_estado',{vooId}),16);
    assert.equal(records().length,0);
});
test('cidade precisa estar ativa e vinculada à sala',()=>{
    fail(()=>send(start({cidade:'outra'})),9);
    fail(()=>send(start({salaId:'publica:02'})),9);
    now+=31000; fail(()=>send(start()),9); status(); send(start());
    now+=31000; fail(()=>read(),9); fail(()=>send(event('corte',1)),9);
});
test('participantes distintos, reservados e da faixa correta',()=>{
    fail(()=>send(start({participantes:['A','A']})),3);
    fail(()=>send(start({participantes:[]})),3);
    fail(()=>send(start({participantes:['B']})),7);
    fail(()=>send(start({participantes:['A','X']})),7);
    faixa.B='ate8'; fail(()=>send(start()),7);
    faixa.B=null; fail(()=>send(start()),7);
    assert.equal(records().length,0);
});
test('consulta exclusiva de participante e sem comandos de cliente',()=>{
    const e=send(start());
    assert.deepEqual(read('C'),e); fail(()=>read('D'),5);
    assert.deepEqual(rpc('fatear_estado',{vooId,tipo:'coleta',ator:'C',contato:true},'A'),e);
    fail(()=>send(event('corte',1,{ator:'D'})),7);
    fail(()=>send(event('corte',1,{participantes:['D']})),3);
    assert.deepEqual(read(),e);
});
test('troca de instância mesmo com reserva antiga pendente',()=>{
    send(start()); status('cidade-B','publica:02'); reserve('publica:02',['B']);
    fail(()=>read('B'),7); fail(()=>send(event('corte',1,{ator:'B'})),7);
    fail(()=>send(start({cidade:'cidade-B',salaId:'publica:02',participantes:['B'],ator:'B'})),7);
    assert.equal(send(event('corte',1)).fase,'solta');
});
test('reserva individual removida e alteração de faixa revogam a consulta',()=>{
    send(start()); faixa.C='ate8'; fail(()=>read('C'),7);
    nk.storageDelete([{collection:'lobby',key:'minha_sala',userId:'B'}]);
    fail(()=>read('B'),7); fail(()=>send(event('corte',1,{ator:'B'})),7);
    fail(()=>send(event('corte',1,{ator:'C'})),7);
    assert.equal(read().revisao,1);
    assert.equal(send(event('corte',1)).fase,'solta');
});
test('fim da reserva e saída revogam leitura e escrita',()=>{
    send(start()); ctx.soltarSala(nk,'B'); fail(()=>read('B'),7); fail(()=>send(event('corte',1,{ator:'B'})),7);
    now+=900000; status(); fail(()=>read(),7); fail(()=>send(event('corte',1)),7);
});
test('saída de terceiro preserva recibos e coleta dos participantes ativos',()=>{
    const inicio=send(start()), p=event('corte',1,{ator:'B',linhaMm:9000}), corte=send(p);
    ctx.soltarSala(nk,'C');
    assert.deepEqual(send(start()),inicio);
    assert.deepEqual(send(p),corte);
    fail(()=>send({...p,linhaMm:8000}),6);
    fail(()=>send(start({participantes:['A','D'],ator:'D'})),7);
    assert.deepEqual(read(),corte);
    assert.equal(records().length,3);
    assert.equal(send(loose('coleta',2)).coletadaPor,'B');
    assert.equal(records().length,4);
});
test('recibos exigem ator autorizado e instância ativa mesmo após coleta',()=>{
    cut(); const p=loose('coleta',2), e=send(p);
    faixa.B='ate8'; fail(()=>send(p),7); delete faixa.B;
    now+=31000; fail(()=>send(p),9); status();
    fail(()=>send({...p,cidade:'outra'}),7);
    ctx.soltarSala(nk,'B'); fail(()=>send(p),7);
    assert.deepEqual(read(),e);
    ctx.soltarSala(nk,'A'); fail(()=>send(start()),7);
    assert.equal(records().length,4);
});
test('privada vencida e treino de outro dono são recusados',()=>{
    const id='privada:PV1234'; status('priv',id); reserve(id,['A','B','C'],'privada','A',now+5);
    send(start({cidade:'priv',salaId:id})); now+=5; fail(()=>read(),9);
    status('solo','treino:A'); reserve('treino:A',['A','B'],'treino','A');
    fail(()=>send(start({cidade:'solo',salaId:'treino:A',vooId:'outro',participantes:['A','B']})),7);
});
test('comprimentos inteiros, não negativos e sem aumento',()=>{
    for(const linhaMm of [0,-1,1.5,'10',null,2147483648]) fail(()=>send(start({linhaMm})),3);
    fail(()=>send(start({rabiolaMm:-1})),3);
    send(start()); fail(()=>send(event('corte',1,{linhaMm:12001})),9);
    fail(()=>send(event('rabiola',1,{rabiolaMm:1001})),9);
    fail(()=>send(event('rabiola',1,{rabiolaMm:1,linhaMm:1})),9);
    assert.equal(read().revisao,1);
});
test('ordem crescente, revisão exata e início único',()=>{
    fail(()=>send(event('corte',1)),5); send(start());
    fail(()=>send(start({eventoId:'novo'})),9);
    fail(()=>send(event('corte',1,{ordem:1})),9);
    fail(()=>send(event('corte',2)),9);
    fail(()=>send(event('corte',1,{revisao:0.1})),3);
    fail(()=>send(event('contato',1)),3);
    send(event('corte',1,{ordem:10})); fail(()=>send(event('fatear',2,{ordem:9,linhaMm:5})),9);
});
test('rabiola independente e três recortes consecutivos até zero',()=>{
    send(start()); const r=send(event('rabiola',1,{rabiolaMm:0}));
    assert.equal(r.fase,'controlada'); assert.equal(r.linhaMm,12000);
    send(event('corte',2,{rabiolaMm:0,linhaMm:8000}));
    for (const [i,linhaMm] of [7000,3000,0].entries())
        assert.equal(send(event('fatear',3+i,{rabiolaMm:0,linhaMm})).linhaMm,linhaMm);
    fail(()=>send(event('enrosco',6,{linhaMm:0,rabiolaMm:0})),9);
    assert.equal(read().fase,'solta');
});
test('transições inválidas e ruptura pelo responsável pelo enrosco',()=>{
    send(start());
    for(const tipo of ['fatear','enrosco','ruptura','coleta']) fail(()=>send(event(tipo,1)),9);
    send(event('corte',1,{linhaMm:9000}));
    for(const tipo of ['corte','ruptura','fatear']) fail(()=>send(loose(tipo,2)),9);
    const e=send(loose('enrosco',2)); assert.equal(e.enroscadaPor,'B');
    for(const tipo of ['ruptura','coleta']) fail(()=>send(loose(tipo,3,{ator:'C'})),9);
    const r=send(loose('ruptura',3)); assert.equal(r.fase,'solta'); assert.equal(r.enroscadaPor,'');
    assert.equal(send(loose('coleta',4,{ator:'C'})).coletadaPor,'C');
});
test('recibo original após eventos posteriores e conflito de eventoId',()=>{
    const primeiro=send(start()); const corte=send(event('corte',1));
    assert.deepEqual(send(start({participantes:['C','B','A']})),primeiro);
    fail(()=>send(event('corte',1,{linhaMm:1})),6);
    assert.deepEqual(read(),corte); assert.equal(records().length,3);
});
test('coleta de enroscada é terminal e não altera economia',()=>{
    const n=db.size; cut(); send(loose('enrosco',2));
    const p=loose('coleta',3), e=send(p); assert.equal(e.coletadaPor,'B');
    assert.deepEqual(send(p),e); assert.equal(e.enroscadaPor,'');
    fail(()=>send(loose('coleta',4)),9); fail(()=>send(loose('rabiola',4,{rabiolaMm:0})),9);
    assert.equal(db.size,n+5); assert.equal(records().length,5);
});
test('duas coletas na mesma versão, um vencedor e nenhum recibo do perdedor',()=>{
    cut(); let vencedor;
    beforeCommit=()=>{vencedor=send(loose('coleta',2,{ator:'C',eventoId:'outra'}));};
    fail(()=>send(loose('coleta',2)),9);
    assert.equal(vencedor.coletadaPor,'C'); assert.deepEqual(read(),vencedor);
    assert.equal(records().length,4);
});
test('mesma coleta concorrente devolve o mesmo recibo',()=>{
    cut(); const p=loose('coleta',2); let vencedor;
    beforeCommit=()=>{vencedor=send(p);};
    assert.deepEqual(send(p),vencedor); assert.equal(records().length,4);
});
test('falha de armazenamento não produz coleta nem recibo parcial',()=>{
    const e=cut(); beforeCommit=()=>{throw Error('indisponível');};
    assert.throws(()=>send(loose('coleta',2)),/indisponível/);
    assert.deepEqual(read(),e); assert.equal(records().length,3);
});
console.log(total-failed+'/'+total,'aprovados');
process.exitCode=failed?1:0;
