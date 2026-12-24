# CLAUDE.md — departamento-visual

Estudo pessoal de visualização. Não é ferramenta de trabalho.

- **Um modelo de dados, duas formas de ver**: `campus/` e `panorama/` mostram o mesmo `dados/exemplo.json` (`nos` e `ligacoes` nas duas; `hoje`, `onde` e `feitos` só no campus; `nucleo` e `datas` só no panorama). Os ids e os nomes são os mesmos nas duas páginas.
- **HTML único, sem biblioteca**: cada página é um `index.html` com o código e uma cópia embutida dos dados de exemplo. Mudou o `exemplo.json`, muda a cópia embutida, e vice-versa.
- **Nunca dados reais aqui**: nenhum nome verdadeiro de instituição, pessoa, filial, sistema, campanha ou domínio, em dado, id, comentário, rótulo ou título. A organização é a "ONG Exemplo"; as pessoas são Ana, Bruno, Caio, Dora e Claude.
- **Antes de subir**: conferir a sintaxe do script com `node --check` e abrir a página por `py -3 -m http.server` (aba em segundo plano não desenha), com o console sem erro.
- Responder em português do Brasil.
