# Frontier 1899 Chat Log Assistant

Lê, filtra, salva e copia o chat do Frontier 1899 a partir dos logs que o RedM grava no computador do jogador. Funciona com o jogo aberto e não envia nada pela internet; a única conexão é a consulta opcional de novas versões no GitHub.

## Como usar

1. Baixe o `FrontierParser.exe` na [página de versões](https://github.com/CaioPaulinoCosta/frontier-parser/releases/latest) e abra. Não precisa instalar (Windows 10 ou 11).
2. O diretório do RedM é encontrado sozinho. Se não for, clique em **Procurar** e escolha a pasta `RedM`.
3. Clique em **Ler chat** e depois em **Salvar como** ou **Copiar**. Com **Prévia ao vivo**, o texto se atualiza enquanto você joga.

O programa mostra a sessão mais recente que tenha chat do Frontier 1899, mesmo que o RedM já tenha sido aberto de novo.

- **Backup automático:** salva o chat quando o jogo fecha e, se você quiser, a cada poucos minutos. O programa precisa ficar aberto; ele pode ficar na bandeja.
- **Filtrar chatlog:** escolhe os tipos de mensagem e, no filtro avançado, as palavras ou nomes.

O programa não tem assinatura digital, então o Windows pode mostrar "O Windows protegeu o computador" na primeira vez. Baixe somente pela página oficial e use **Mais informações > Executar assim mesmo**.

## Desenvolvimento

Requer o SDK do .NET 10. O programa usa o .NET Framework 4.8, que já vem no Windows.

```powershell
dotnet test tests/Core.Tests
dotnet build src/App -c Release
```

O executável único fica em `src/App/bin/Release/net48/FrontierParser.exe`.

| Onde | O quê |
|---|---|
| `src/Core/LogReader.cs` | Formato das linhas gravadas por `ft_chat/client/chatlog.lua` |
| `src/Core/ChatFilter.cs` | Tipos de mensagem. Ao mudar o texto de um comando do chat, atualize a regra aqui |
| `src/Core/Links.cs` | Discord, site, Chatlog Studio e repositório. Endereço vazio oculta o ícone |
| `src/App/Theme.cs` | Cores da interface, modo claro e cor de destaque |
| `src/App/Frontier.xaml` | Aparência dos botões, campos, interruptores e janelas |
| `tools/titulos.py` | Gera os títulos em desenho vetorial. A fonte deles é comercial e não acompanha o projeto |
| `Directory.Build.props` | Versão do programa |

Para publicar, aumente `Version`, compile em Release e crie uma release com a tag `v` + versão (ex.: `v1.1.0`), anexando o `.exe`.

## Licença

Código sob a [licença MIT](LICENSE). O logo, o ícone, a textura e os títulos desenhados em `src/App/Assets` pertencem aos seus donos e não fazem parte da licença.
