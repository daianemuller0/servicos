# SV Desktop — janela própria + publicação dinâmica na rede

Mesma arquitetura do `application.desktop` de referência: **um único
processo** faz três papéis — servidor ASP.NET Core (Kestrel), janela nativa
(WinForms) e navegador embutido (WebView2). Fechar a janela encerra tudo.

## Fluxo de inicialização (com a barra de %)

```
SV.exe (lançador, na rede \\BZVCPFIL003\proj_ramires$\SV)
 ├─  5% verifica app\versao.txt na rede
 ├─ 10–90% se a versão local for outra: copia app\<versão>\ →
 │          %LOCALAPPDATA%\HowdenSV\<versão>\  (barra por bytes copiados)
 └─ 95% abre HowdenServicos.exe local e se fecha

HowdenServicos.exe (o app)
 ├─  5% splash "SV · Propostas de Serviço" aparece
 ├─ 15% BackendHost.CreateApp → Kestrel em http://127.0.0.1:5081
 │       (porta ocupada = outra instância → o Windows escolhe uma livre)
 ├─ 55% janela criada (atrás do splash)
 ├─ 70% WebView2: Fixed Version (pasta WebView2Runtime ao lado do exe)
 │       ou Evergreen do Windows/Edge; dados do usuário em
 │       %LOCALAPPDATA%\HowdenSV\WebView2UserData
 ├─ 85% Navigate → primeira tela do Blazor carrega
 └─ 100% splash fecha, janela na frente
```

## Navegador ou janela

Por padrão o sistema abre no **navegador padrão** da máquina (Edge/Chrome),
em `http://127.0.0.1:5081`. O servidor continua rodando com um **ícone perto
do relógio**: duplo clique reabre no navegador; botão direito → **Sair do SV**
encerra. Abrir o SV.exe de novo com ele já rodando só abre outra aba.

Para voltar à janela própria (WebView2), troque em `appsettings.Desktop.json`:
`"Desktop": { "AbrirEm": "Janela" }`.

## Atualização dinâmica

- A pasta `app\<versão>\` na rede é **imutável**: publicar cria uma pasta
  nova e só no fim troca o `versao.txt` — quem estiver copiando no meio de
  uma publicação nunca pega arquivo pela metade.
- Ninguém executa nada direto da rede (o lançador copia para a máquina),
  então **nenhum arquivo da rede fica travado** e você publica a qualquer
  hora. Quem está com o programa aberto continua na versão antiga e recebe
  a nova **ao fechar e abrir**.
- Sem rede? O lançador abre a última versão instalada na máquina.

## Base de dados

O desktop lê o MESMO `appsettings.json` do site (via ambiente `Desktop`):
a base continua em `\\BZVCPFIL003\proj_ramires$\DB\servicos`, compartilhada
por todos. O `appsettings.Desktop.json` só ajusta logging (e pode sobrepor
a pasta de dados se um dia precisar).

## Como publicar

Na sua máquina (na pasta do projeto):

```powershell
.\publicar.ps1
```

O script compila o app (auto-contido — as máquinas não precisam ter .NET),
compila o lançador, copia a versão nova para a rede, troca o `versao.txt` e
limpa versões antigas. O atalho dos usuários aponta para
`\\BZVCPFIL003\proj_ramires$\SV\SV.exe`.

## Arquivos

- `Program.cs` — bootstrap: splash → Kestrel → janela → shutdown ordenado.
- `SplashForm.cs` — tela de abertura com a barra de % de inicialização.
- `MainForm.cs` — janela WinForms com o WebView2 (menu Início / Recarregar F5).
- `../BackendHost.cs` — fábrica do servidor, compartilhada com o modo site.
- `../launcher/Program.cs` — o SV.exe da rede (verifica/copia versão e abre).
- `../publicar.ps1` — publicação em um comando.
