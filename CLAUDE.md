# CLAUDE.md — departamento-visual

Estudo pessoal de visualização. Não é ferramenta de trabalho.

- **Um modelo de dados, duas formas de ver**: `campus/` e `panorama/` mostram o mesmo `dados/exemplo.json` (`nos` e `ligacoes` nas duas; `hoje`, `onde` e `feitos` só no campus; `nucleo` e `datas` só no panorama). Os ids e os nomes são os mesmos nas duas páginas.
- **HTML único, sem biblioteca**: cada página é um `index.html` com o código e uma cópia embutida dos dados de exemplo. Mudou o `exemplo.json`, muda a cópia embutida, e vice-versa.
- **Nunca dados reais aqui**: nenhum nome verdadeiro de instituição, pessoa, filial, sistema, campanha ou domínio, em dado, id, comentário, rótulo ou título. A organização é a "ONG Exemplo"; as pessoas são Ana, Bruno, Caio, Dora e Claude.
- **Antes de subir**: conferir a sintaxe do script com `node --check` e abrir a página por `py -3 -m http.server` (aba em segundo plano não desenha), com o console sem erro.
- **Dados de quem usa (só no panorama)**: a pessoa traz um `meus-dados.json` e a página o mostra no lugar do exemplo. Cada coisa mora num lugar só:
  - as regras do arquivo, em `confereDados`, dentro de `panorama/index.html`, entre as marcas `confere:início` e `confere:fim`; o `adaptar/confere.mjs` lê esse trecho, não tem cópia;
  - o roteiro para o assistente de IA, em `adaptar/roteiro.txt`; a página o busca na hora de copiar, não o embute. Mudou uma regra em `confereDados`, o roteiro muda junto;
  - o que só existe na página pública (boas-vindas, chegada do arquivo) fica entre as marcas `só na versão pública` e no último `<script>`.
- **Passeio e protetor de tela**: o passeio (tecla P) é do motor do panorama. O `protetor/` só hospeda a página num WebView2 e combina com ela por duas variáveis: `window.PANORAMA_PROTETOR` e `window.PANORAMA_DADOS_B64`. O `Protetor.cs` é C# 5 (o compilador que vem no Windows); o `montar.ps1` roda no PowerShell 5.1 e fica em UTF-8 com BOM. Nunca rodar o `.scr` em tela cheia para testar: usar `/foto` e `/janela`, como diz `protetor/README.md`.
- `meus-dados*.json`, `protetor/pacotes/` e `*.scr` não entram no repositório (`.gitignore`).
- Responder em português do Brasil.
