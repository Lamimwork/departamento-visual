# Protetor de tela (Windows)

O panorama como protetor de tela: a cena anda sozinha de sistema em sistema, para num planeta, mostra num cartão a lista de tarefas dele, às vezes mergulha numa tarefa que espera alguém, e segue. De tempos em tempos mostra o que está com uma pessoa, tudo o que espera alguém ou as próximas datas. Qualquer tecla, clique ou movimento do mouse encerra.

É o mesmo passeio que a página faz com a tecla **P**.

## O que precisa

- Windows 10 ou 11.
- O WebView2 Runtime, da Microsoft (o motor do Edge). Já vem no Windows 11 e em quase todo Windows 10.

Não há o que instalar para compilar: o script usa o compilador de C# que já vem no Windows e baixa do NuGet o pacote oficial `Microsoft.Web.WebView2`, numa versão fixa. Antes de usar as três DLLs do pacote, ele confere se a assinatura digital é válida e da Microsoft.

O repositório não traz o protetor pronto, só o código-fonte. Um `.scr` baixado da internet sem assinatura faz o Windows desconfiar, com razão. Compilado na sua máquina, a partir de um código que você pode ler, isso não acontece.

## Montar

No PowerShell, dentro desta pasta:

```powershell
# com os dados de exemplo
powershell -NoProfile -ExecutionPolicy Bypass -File montar.ps1

# com os seus dados (veja ../adaptar/roteiro.txt para montar o arquivo)
powershell -NoProfile -ExecutionPolicy Bypass -File montar.ps1 -Dados C:\caminho\meus-dados.json
```

O resultado vai para `%LOCALAPPDATA%\PanoramaProtetor`: o `Panorama.scr`, três DLLs e um `config.txt`.

| Opção | Para quê |
| --- | --- |
| `-Dados <arquivo.json>` | Os seus dados no lugar do exemplo. |
| `-Pagina <arquivo.html>` | Outra página no lugar de `panorama/index.html`. |
| `-Telas todas` | Mostra o panorama em todos os monitores. O padrão é só no principal, com os outros apagados. |
| `-Saida <pasta>` | Outra pasta de destino. |
| `-Instalar` | Ao terminar, abre as configurações de proteção de tela do Windows com o Panorama escolhido. |

## Ativar

Clique com o botão direito em `Panorama.scr` e escolha **Instalar**, ou rode o script com `-Instalar`. Nos dois casos o Windows abre as configurações de proteção de tela: ajuste o tempo de espera e confirme.

Para só ver como fica, dê dois cliques no `Panorama.scr`.

## Os dados

O `config.txt` guarda o caminho da página e do arquivo de dados, não uma cópia. O protetor lê os dois toda vez que começa:

- atualizou o `meus-dados.json`, o protetor já mostra o novo;
- mudou o repositório ou o arquivo de lugar, rode o `montar.ps1` de novo.

Se o arquivo de dados tiver algum problema, o protetor mostra o exemplo e avisa no canto da tela. Para saber qual é o problema, arraste o arquivo para a página do panorama ou rode `node adaptar/confere.mjs meus-dados.json`.

**Atenção:** protetor de tela aparece num computador sem ninguém na frente. O que estiver no seu arquivo (tarefas, nomes, o que está parado) fica à vista de quem passar.

## Remover

Escolha outro protetor nas configurações do Windows e apague a pasta `%LOCALAPPDATA%\PanoramaProtetor`.

## Para quem for mexer no código

- `Protetor.cs` é o programa: uma janela sem borda por monitor e um WebView2 com a página. Ele avisa a página de que ela é um protetor (`window.PANORAMA_PROTETOR = true`) e entrega o arquivo de dados em `window.PANORAMA_DADOS_B64`. A página só abre o endereço dela mesma; qualquer outra navegação é cancelada.
- O compilador que vem no Windows só aceita C# 5.
- `montar.ps1` roda no Windows PowerShell 5.1 e precisa ficar salvo em UTF-8 com BOM.
- Há dois modos de teste, sem tela cheia: `/janela [segundos]` abre numa janela comum, e `/foto <arquivo.png> [segundos]` fotografa a página e sai. Um `.scr` chamado pelo nome, no terminal, é aberto pelo Windows em tela cheia e perde os argumentos. Para passar argumentos, crie o processo direto:

```powershell
$p = New-Object Diagnostics.ProcessStartInfo
$p.FileName = "$env:LOCALAPPDATA\PanoramaProtetor\Panorama.scr"
$p.Arguments = '/janela 20'
$p.UseShellExecute = $false
[Diagnostics.Process]::Start($p)
```

Testado no Windows 11, com um monitor, nos modos de teste. A tela cheia em mais de um monitor ainda não foi conferida.
