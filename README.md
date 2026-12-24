# Departamento visual

Estudo pessoal: um departamento de comunicação visto de duas formas, a partir do mesmo modelo de dados.

| Pasta | O que é |
| --- | --- |
| `campus/` | Campus isométrico: uma ilha por área, com o quadro de tarefas e o do que já foi feito, as pessoas e o que uma área manda para a outra. |
| `panorama/` | Panorama em 3D: o mesmo departamento como um sistema solar, com a equipe em volta de uma estrela, as áreas como planetas, os itens como luas e fios ligando as áreas. |
| `dados/` | `exemplo.json`, os dados de exemplo que as duas páginas mostram. |
| `adaptar/` | Para ver o seu trabalho no panorama: o roteiro que se entrega a um assistente de IA e o conferidor do arquivo de dados. |
| `protetor/` | O panorama como protetor de tela do Windows. |

Cada página é um HTML único, desenhado em canvas, sem biblioteca. Para ver, abra o `index.html` da pasta no navegador.

No ar: [campus](https://lamimwork.github.io/departamento-visual/campus/) e [panorama](https://lamimwork.github.io/departamento-visual/panorama/).

## Use o panorama com os seus dados

O panorama abre com um departamento de exemplo. Para ver o seu no lugar, são três passos:

1. **Passeie pelo exemplo.** Arraste para girar, clique num planeta, role para mergulhar. A tecla **P** começa o passeio: a cena anda sozinha de sistema em sistema e mostra as listas de cada um.
2. **Monte o seu arquivo.** Entregue o [`adaptar/roteiro.txt`](adaptar/roteiro.txt) ao seu assistente de IA, na pasta onde estão os seus arquivos de trabalho (planilhas, listas de tarefas, anotações, o que houver). Ele pergunta o que precisa saber, lê as suas áreas, tarefas e processos e escreve o `meus-dados.json`.
3. **Traga o arquivo para a página.** Arraste o `.json` para o panorama, ou use **Mais → Carregar o meu arquivo**. A página confere o arquivo e, se algo estiver errado, lista os problemas para você devolver ao assistente.

O arquivo fica guardado só no seu navegador. A página não envia nada a lugar nenhum, e **Mais → Voltar ao exemplo** o apaga.

Com o Node.js instalado, dá para conferir o arquivo antes, com as mesmas regras da página:

```
node adaptar/confere.mjs meus-dados.json
```

Se você copiar este repositório para guardar o seu trabalho, mantenha o `meus-dados.json` fora dele: o `.gitignore` já ignora arquivos com esse nome.

## Protetor de tela

O passeio também vira protetor de tela do Windows, com o exemplo ou com os seus dados. As instruções estão em [`protetor/`](protetor/README.md).

## Dados

Tudo aqui é inventado: a organização é a "ONG Exemplo", e as pessoas, as tarefas e as datas não existem. Dados reais nunca entram neste repositório.

O modelo é um só:

- `nos`: áreas (projeto ou sistema), pessoas e itens. Cada item pertence a uma área (`g`) e tem um estado (`e`): `rodando`, `construcao`, `travado`, `concluido` ou `nota`.
- `ligacoes`: `alimenta` (uma área manda algo para outra), `trava` (uma tarefa segura a outra) e `depende` (com quem está a tarefa).
- `hoje`, `onde` e `feitos`: por onde começar, onde cada pessoa está e o que já foi feito em cada área. Só o campus usa.
- `nucleo` e `datas`: o ponto central do mapa e as próximas datas. Só o panorama usa.

Cada HTML leva embutida uma cópia de `dados/exemplo.json`, para abrir sozinho. O formato campo a campo está no [`adaptar/roteiro.txt`](adaptar/roteiro.txt).

## Licença

MIT. O texto está em `LICENSE`.
