// Confere um arquivo de dados do Panorama fora da página, com as mesmas regras dela:
// as regras são lidas de panorama/index.html (o trecho entre "confere:início" e "confere:fim"),
// então não há uma segunda cópia para manter.
//
// uso: node adaptar/confere.mjs meus-dados.json
// sai com 0 se o arquivo serve, 1 se há problema, 2 se o comando foi mal usado.
import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

const arquivo = process.argv[2];
if (!arquivo){ console.error('uso: node adaptar/confere.mjs meus-dados.json'); process.exit(2); }

const pagina = readFileSync(fileURLToPath(new URL('../panorama/index.html', import.meta.url)), 'utf8');
const trecho = pagina.match(/\/\* confere:início[\s\S]*?\*\/([\s\S]*?)\/\* confere:fim \*\//);
if (!trecho){ console.error('Não achei as regras em panorama/index.html.'); process.exit(2); }
const confereDados = new Function(trecho[1] + '\nreturn confereDados;')();

let dados;
try { dados = JSON.parse(readFileSync(arquivo, 'utf8').replace(/^\uFEFF/, '')); }
catch (e){ console.error('O arquivo não é um JSON válido: ' + e.message); process.exit(1); }

const problemas = confereDados(dados);
if (problemas.length){
  console.error(`${problemas.length} problema(s) em ${arquivo}:\n- ` + problemas.join('\n- '));
  process.exit(1);
}

// Avisos: não impedem o uso, mas o mapa fica melhor sem eles.
const avisos = [], nos = dados.nos, lig = dados.ligacoes || [];
const areas = nos.filter(n => n.t === 'projeto');
if (areas.length > 16) avisos.push(`${areas.length} áreas: acima de 14 o mapa fica apertado.`);
for (const a of nos){
  const filhos = nos.filter(n => n.g === a.id).length;
  if (filhos > 12) avisos.push(`"${a.id}" tem ${filhos} itens: acima de 9 a lista não cabe inteira no cartão.`);
}
for (const n of nos){
  if (n.n.length > 34) avisos.push(`"${n.id}": nome com ${n.n.length} caracteres; até uns 28 lê melhor.`);
  if (n.e === 'travado' && n.t === 'item' && !lig.some(l => l.b === n.id && (l.k === 'trava' || l.k === 'depende')))
    avisos.push(`"${n.id}" espera alguém, mas nenhuma ligação diz quem ou o quê.`);
}

const conta = t => nos.filter(n => n.t === t).length;
console.log(`Tudo certo: ${conta('projeto')} áreas, ${conta('item')} itens, ${conta('pessoa')} pessoas, ${conta('sistema')} sistemas, ${lig.length} ligações.`);
if (avisos.length) console.log('Avisos:\n- ' + avisos.join('\n- '));
