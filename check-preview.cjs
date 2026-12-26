// Ejecutar desde la raíz con Node.js. El DOM simulado cubre solo las entradas del visor.
const fs = require('node:fs');
const vm = require('node:vm');
const assert = require('node:assert/strict');

const html = fs.readFileSync('PhasePlot.html', 'utf8');
const nodes = Object.fromEntries([...html.matchAll(/id="(\w+)"/g)].map(m => [m[1], {}]));
nodes.stages.value = html.match(/<textarea[^>]*>(.*?)<\/textarea>/)[1];
nodes.start.value = html.match(/<input id="start"[^>]+value="(.*?)"/)[1];
const context = {document: {getElementById(id) { assert.ok(nodes[id]); return nodes[id]; }}};
vm.runInNewContext(html.match(/<script>([\s\S]*)<\/script>/)[1], context);
const csvText = vm.runInContext('csvText', context);

assert.equal(nodes.duration.textContent, '300 u. t.');
assert.equal(nodes.high.textContent, '450 °C');
assert.equal(nodes.low.textContent, '20 °C');
assert.equal(nodes.count.textContent, 5);
const prior = nodes.graph.innerHTML;
assert.equal(fs.readFileSync('docs/profile.svg', 'utf8'), prior);
assert.equal(csvText(context.series(nodes.start.value, nodes.stages.value)),
    'tiempo_acumulado,temperatura_final\n0,20\n60,200\n100,200\n180,450\n220,450\n300,80\n');

for (const bad of ['', '50', '-1,20', '1501,20', '32,19', '20,10001', '20,', '1.2,2,3',
                   '200,21+', 'NaN,20', 'Infinity,24', '20,x', '<x>,21']) {
    assert.throws(() => context.series('0', bad));
}
assert.throws(() => context.series('1550', '0,20'));
assert.equal(context.series('20', '0,20+1500,10000')[2].t, 10020);
assert.equal(context.series('0', '1.25,30.5')[1].y, 1.25);

nodes.stages.value = 'abc';
nodes.stages.oninput();
assert.equal(nodes.csv.disabled, true);
context.render();
assert.equal(nodes.graph.innerHTML, prior);
for (let i = 0; i < 3; i++) {
    nodes.preset.value = String(i);
    nodes.preset.onchange();
    assert.equal(nodes.csv.disabled, false);
    assert.equal(nodes.count.textContent, [5, 2, 6][i]);
}
console.log('Visor verificado. Cálculo, errores de entrada, gráfico, CSV y tres ejemplos.');
