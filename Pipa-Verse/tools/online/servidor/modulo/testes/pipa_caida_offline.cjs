'use strict';
// Executa os handlers reais com inventário, recibos e movimentos em memória.
const assert = require('node:assert/strict');
const test = require('node:test');
const crypto = require('node:crypto');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const ts = require('typescript');
const source = name => fs.readFileSync(path.join(__dirname, '../src', name + '.ts'), 'utf8');
const routes = new Map([...source('main').matchAll(/registerRpc\("(\w+)",\s*(\w+)\)/g)].map(m => [m[1],m[2]]));
const ctx = vm.createContext({ SISTEMA:'system', travaBeta(){}, catalogo:()=>({}) });
const src = ['config','util','carteira','equip','inventario','equip_servicos','pipa_caida'].map(source).join('\n');
vm.runInContext(ts.transpileModule(src, {compilerOptions:{target:ts.ScriptTarget.ES5}}).outputText, ctx);
const key = r => JSON.stringify([r.collection,r.userId,r.key]);
const db = new Map();
let seq, beforeCommit;
const put = r => db.set(key(r), structuredClone({...r,version:String(++seq)}));
const nk = {
    accountGetId:()=>({wallet:{}}),
    sha256Hash:s=>crypto.createHash('sha256').update(s).digest('hex'),
    storageRead:rows=>structuredClone(rows.map(r=>db.get(key(r))).filter(Boolean)),
    multiUpdate(accounts, writes, deletes, wallet) {
        assert.equal(accounts,null);
        assert.equal(wallet.length,0);
        const hook = beforeCommit;
        beforeCommit = null;
        if (hook) hook(writes);
        for (const w of writes) {
            const old = db.get(key(w));
            if (w.version==='*' ? old : w.version && old?.version!==w.version) throw Error('conflict');
        }
        writes.forEach(put);
        for (const d of deletes || []) db.delete(key(d));
    }
};
test.beforeEach(()=>{ db.clear(); seq=0; beforeCommit=null; });
function rpc(name, p, userId='A') {
    return JSON.parse(ctx[routes.get(name)]({userId,env:{TESTE_RELOGIO:'1'}},{warn(){}},nk,JSON.stringify(p)));
}
const cair = (perdaMm, user='A', extra={}) => rpc('equip_pipa_caiu',{pedidoId:'q',x:1,y:2,z:3,perdaMm,...extra},user);
const abandonar = (metrosMm, pedidoId='a', user='A', extra={}) =>
    rpc('equip_linha_abandonar',{pedidoId,quedaId:'q',metrosMm,...extra},user);
const linha = e => ctx.eqLinhaNoCarretel(e,ctx.eqDe(e,e.carretel));
const saldo = r => linha(r.equip).metros;
const fail = (fn,code) => assert.throws(fn,e=>e.code===code);
function alterar(fn) {
    const {inv,versao} = ctx.lerInventario(nk,'A');
    fn(inv.equip);
    put(ctx.gravacaoInventario('A',inv,versao));
}

test('queda, saldo e recibo privado no mesmo movimento, sem desconto repetido',()=>{
    const r = cair(1234);
    assert.equal(saldo(r),48.766);
    assert.equal(linha(r.equip).metrosCheio,50);
    assert.equal(r.pipa.local,'chao');
    assert.equal(db.size,4);
    const recibo = [...db.values()].find(r=>r.collection==='linha_queda');
    assert.equal(recibo.userId,'A');
    assert.equal(recibo.permissionRead,0);
    assert.equal(recibo.permissionWrite,0);
    assert.deepEqual(recibo.value,{linhaUid:linha(r.equip).uid,limiteMm:48766,abandonada:false});
    assert.equal(saldo(cair(50000)),48.766);
    assert.equal(saldo(abandonar(1)),48.765);
    const n = seq;
    assert.equal(saldo(abandonar(1)),48.765);
    assert.equal(saldo(abandonar(2000,'outro')),48.765);
    assert.equal(seq,n);
});
test('contrato antigo sem perda e recuperação pelo dono',()=>{
    const r = cair();
    assert.equal(saldo(r),50);
    const volta = rpc('equip_pipa_chao_pegar',{pedidoId:'pegar',uid:r.pipa.uid});
    assert.equal(volta.equip.pipa,r.pipa.uid);
    assert.equal(saldo(volta),50);
    assert.equal(saldo(abandonar(1000)),49);
    assert.equal(saldo(cair(0,'A',{pedidoId:'q2'})),49);
    assert.equal(saldo(abandonar(1000,'a2','A',{quedaId:'q2'})),48);
});
test('limites, tipos e autenticação sem gravação inválida',()=>{
    for (const v of [-1,0.5,10000001,'1',null]) fail(()=>cair(v),3);
    assert.equal(db.size,0);
    assert.equal(saldo(cair(10000000)),0);
    const n=seq;
    for (const v of [0,-1,0.5,'1',null,undefined]) fail(()=>abandonar(v),3);
    fail(()=>abandonar(1,''),3);
    fail(()=>abandonar(1,'a','A',{quedaId:''}),3);
    fail(()=>abandonar(1,'a',''),16);
    fail(()=>abandonar(1,'a','A',{quedaId:'inexistente'}),5);
    assert.equal(seq,n);
    alterar(e=>{linha(e).metros=50;});
    assert.equal(saldo(abandonar(50000)),50);
});
test('mesmo identificador em duas contas isola queda e abandono',()=>{
    cair(1000);
    fail(()=>abandonar(1000,'a','B',{userId:'A'}),5);
    cair(2000,'B');
    assert.equal(saldo(abandonar(3000,'a','B')),45);
    assert.equal(saldo(abandonar(1000)),48);
});
test('troca de carretel e recarga preservam UID e limite originais',()=>{
    const uid = linha(cair(40000).equip).uid;
    alterar(e=>{
        linha(e).metros=50;
        e.carretel=ctx.eqCriarCarretelComLinha(e,1,'teste').uid;
    });
    const r = abandonar(10000001,'a','A',{linhaUid:'outra'});
    assert.equal(saldo(r),50);
    assert.equal(ctx.eqDe(r.equip,uid).metros,40);
});
test('saldo atual menor que o limite não fica negativo',()=>{
    cair(0);
    alterar(e=>{linha(e).metros=0.002;});
    assert.equal(saldo(abandonar(3)),0);
});
test('sem linha na queda ou com linha removida nunca desconta da substituta',()=>{
    alterar(e=>{e.carretel='';});
    cair(5000);
    alterar(e=>{e.carretel=ctx.eqCriarCarretelComLinha(e,1,'teste').uid;});
    assert.equal(saldo(abandonar(5000)),50);
    cair(5000,'B');
    const {inv,versao}=ctx.lerInventario(nk,'B');
    inv.equip.itens=inv.equip.itens.filter(i=>i.tipo!=='linha');
    inv.equip.carretel=ctx.eqCriarCarretelComLinha(inv.equip,1,'teste').uid;
    put(ctx.gravacaoInventario('B',inv,versao));
    assert.equal(saldo(abandonar(5000,'a','B')),50);
});
test('falha no lote não deixa desconto, recibo ou movimento parcial',()=>{
    const falhar=()=>{throw Error('offline');};
    beforeCommit=falhar;
    fail(()=>cair(1000),10);
    assert.equal(db.size,0);
    cair(1000);
    const n=seq;
    beforeCommit=falhar;
    fail(()=>abandonar(1000),10);
    assert.equal(seq,n);
    assert.equal(saldo(abandonar(1000)),48);
});
test('corrida de queda e de abandono com pedidos distintos cobra uma vez',()=>{
    beforeCommit=()=>cair(1000);
    assert.equal(saldo(cair(1000)),49);
    beforeCommit=()=>abandonar(2000,'vencedor');
    assert.equal(saldo(abandonar(3000,'perdedor')),47);
    assert.equal([...db.values()].filter(r=>r.collection==='transacoes').length,2);
});
test('outro jogador ainda recebe somente uma pipa básica após o prazo',()=>{
    const uid=cair(1000,'A',{prazoTeste:0}).pipa.uid;
    const pegar=pedidoId=>rpc('pipa_chao_pegar_outro',{pedidoId,dono:'A',uid},'B');
    const r=pegar('pegar');
    assert.equal(r.pipa.origem,'achada_no_chao');
    assert.equal(saldo(r),50);
    fail(()=>pegar('outro'),9);
    assert.equal(saldo(abandonar(1000)),48);
});
