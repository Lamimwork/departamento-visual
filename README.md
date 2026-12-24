# Departamento visual

Estudo pessoal: um departamento de comunicação visto de duas formas, a partir do mesmo modelo de dados.

| Pasta | O que é |
| --- | --- |
| `campus/` | Campus isométrico: uma ilha por área, com o quadro de tarefas e o do que já foi feito, as pessoas e o que uma área manda para a outra. |
| `panorama/` | Panorama em 3D: o mesmo departamento como um sistema solar, com a equipe em volta de uma estrela, as áreas como planetas, os itens como luas e fios ligando as áreas. |
| `dados/` | `exemplo.json`, os dados de exemplo que as duas páginas mostram. |

Cada página é um HTML único, desenhado em canvas, sem biblioteca. Para ver, abra o `index.html` da pasta no navegador.

No ar: [campus](https://lamimwork.github.io/departamento-visual/campus/) e [panorama](https://lamimwork.github.io/departamento-visual/panorama/).

## Dados

Tudo aqui é inventado: a organização é a "ONG Exemplo", e as pessoas, as tarefas e as datas não existem. Dados reais nunca entram neste repositório.

O modelo é um só:

- `nos`: áreas (projeto ou sistema), pessoas e itens. Cada item pertence a uma área (`g`) e tem um estado (`e`): `rodando`, `construcao`, `travado`, `concluido` ou `nota`.
- `ligacoes`: `alimenta` (uma área manda algo para outra), `trava` (uma tarefa segura a outra) e `depende` (com quem está a tarefa).
- `hoje`, `onde` e `feitos`: por onde começar, onde cada pessoa está e o que já foi feito em cada área. Só o campus usa.
- `nucleo` e `datas`: o ponto central do mapa e as próximas datas. Só o panorama usa.

Cada HTML leva embutida uma cópia de `dados/exemplo.json`, para abrir sozinho.

## Licença

MIT. O texto está em `LICENSE`.
