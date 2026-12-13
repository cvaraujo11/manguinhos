# Manguinhos

Simulador de carreira em infraestrutura de TI para PC. Você começa no último ano do ensino médio, com um homelab em casa em Manguinhos, no Rio de Janeiro, atendendo os primeiros clientes do bairro. A história segue para a Ciência da Computação e a Empresa Júnior da universidade, que atende uma instituição de pesquisa em saúde no bairro, e depois para um concurso numa grande empresa pública de tecnologia. A lore está em [docs/LORE.md](docs/LORE.md).

Feito em **Godot 4 (.NET/C#)**. O escopo está em [docs/ESCOPO.md](docs/ESCOPO.md); os documentos do Game NODO que deram origem ao projeto estão em [docs/referencia/](docs/referencia/).

## Organização

| Pasta | Conteúdo |
|---|---|
| `src/Manguinhos.Motor/` | Regras da simulação em C# puro, sem Godot: máquinas, arquivos, rede, DNS, serviço, evidências e etapas do episódio. |
| `tests/Manguinhos.Motor.Testes/` | Testes do motor, num executável sem pacotes externos. |
| `game/` | Projeto Godot 4: o quarto em 3D, o jogador em primeira pessoa e a estação NODO na tela do computador. |
| `docs/` | Escopo atual e documentos de referência do Game NODO. |

## Rodar os testes do motor

Precisa do .NET 8 SDK.

```sh
dotnet run --project tests/Manguinhos.Motor.Testes
```

## Abrir o jogo

1. Instale o **Godot 4.5 ou mais novo, versão .NET**, e o .NET 8 SDK.
2. No Godot, importe `game/project.godot`.
3. Clique em **Build** (canto superior direito) e depois em **Run** (F5).

Controles: WASD ou setas para andar, mouse para olhar, **E** para interagir (computador, roteador), **F** pressionado para inspecionar, **C** para o celular, **Esc** para levantar da cadeira ou guardar o celular. O jogo abre com o tutorial de abertura ([docs/PRIMEIROS_PASSOS.md](docs/PRIMEIROS_PASSOS.md)), que pode ser pulado na tela inicial.

Se o seu Godot for mais novo que 4.5, ajuste a versão em `game/Manguinhos.csproj` (`Godot.NET.Sdk/x.y.z`) para a versão instalada.

### Rodar pelo terminal

Na raiz do repositório, importe os recursos e compile o C# antes de iniciar:

```sh
godot --headless --editor --path game --import
dotnet build game/Manguinhos.csproj
godot --path game
```

Repita a importação quando houver recursos novos ou alterados e a compilação quando mudar o C#. A pasta `game/.godot/` é gerada localmente e não acompanha o clone do repositório.

Ao usar o VS Code por SSH, o terminal precisa acessar uma sessão gráfica para abrir a janela. Nesta VM, a sessão RDP atual usa `:10.0`:

```sh
export DISPLAY=:10.0
export XAUTHORITY="$HOME/.Xauthority"
godot --path game
```

A janela aparece no desktop remoto da VM. O número da tela pode mudar ao recriar a sessão; confira os sockets em `/tmp/.X11-unix/` (`X10` corresponde a `:10.0`).

### Validar interações, ritmo, salvamento e acessibilidade

Depois de importar e compilar, execute o teste em um diretório de dados temporário para preservar a partida local. Os comandos abaixo partem da raiz do repositório no Linux.

```sh
XDG_DATA_HOME="$(mktemp -d)" godot --headless --path game --script "$PWD/tests/godot/interacoes.gd"
XDG_DATA_HOME="$(mktemp -d)" godot --headless --path game --script "$PWD/tests/godot/ritmo.gd"
XDG_DATA_HOME="$(mktemp -d)" godot --headless --path game --script "$PWD/tests/godot/ritmo.gd" -- tutorial
bash tests/godot/salvamento.sh
perfil_teste="$(mktemp -d)"
XDG_DATA_HOME="$perfil_teste" godot --headless --path game --script "$PWD/tests/godot/acessibilidade.gd"
XDG_DATA_HOME="$perfil_teste" godot --headless --path game --script "$PWD/tests/godot/acessibilidade.gd" -- reabrir
```

O teste de salvamento usa quatro processos com dados temporários para conferir gravação, recuperação e falhas de escrita. O teste de interações visita os cinco ambientes e verifica a aproximação, o alcance, os obstáculos, o cabo do quarto e a abertura da porta. Para registrar imagens, rode em uma sessão gráfica sem `--headless` e defina `FOTOS_MANGUINHOS` com o caminho absoluto de uma pasta existente para as capturas.

## Build de teste no itch.io

A build de teste sai para Linux e Windows (x86_64) pelos presets de `game/export_presets.cfg` e vai para o itch.io com `ferramentas/publicar_itch.sh`. O envio é manual e só depois do merge das threads do M2b. A página fica em rascunho ou restrita: nada de divulgação.

### Uma vez só

1. **Modelos de exportação.** No Godot 4.7.2 .NET: *Editor → Gerenciar Modelos de Exportação → Baixar e Instalar*. Eles ficam em `~/.local/share/godot/export_templates/4.7.2.stable.mono/`.
2. **butler.** Baixe de <https://itch.io/docs/butler/installing.html> (Linux: `https://broth.itch.zone/butler/linux-amd64/LATEST/archive/default`), descompacte, dê `chmod +x butler` e ponha num diretório do `PATH` (por exemplo `~/.local/bin`). Confira com `butler -V`.
3. **Projeto no itch.io.** Em <https://itch.io/game/new>:
   - *Kind of project*: **Downloadable**; *Pricing*: **No payments**.
   - Não suba arquivos pela página; o butler cuida disso.
   - Em *Visibility & access*, escolha **Draft** (só você vê) ou **Restricted** (só você e quem tiver a senha ou a chave de download). Nunca **Public** nesta fase.
   - Salve. O endereço fica `https://USUARIO.itch.io/SLUG`; o alvo do envio é `USUARIO/SLUG` (o usuário do itch.io, que pode ser diferente do GitHub).
4. **Chave da API.** Gere em <https://itch.io/user/settings/api-keys>. Guarde num gerenciador de senhas ou num arquivo fora do repositório com `chmod 600`. Ela nunca entra no repositório, em `.env` versionado nem em commit.

### Cada envio

Na raiz do repositório, com a `main` atualizada:

```sh
git switch main && git pull
read -rs BUTLER_API_KEY && export BUTLER_API_KEY   # cola a chave; não aparece na tela nem no histórico
export ITCH_PROJETO=USUARIO/SLUG
export GODOT=/caminho/para/Godot_v4.7.2-stable_mono_linux.x86_64

ferramentas/publicar_itch.sh --exportar --simular   # exporta e confere sem enviar
ferramentas/publicar_itch.sh                         # envia as builds já exportadas
unset BUTLER_API_KEY
```

- `--exportar` gera `builds/linux/` e `builds/windows/` (a pasta `builds/` é ignorada pelo git). Sem ela, o script usa o que já estiver em `builds/`; também dá para exportar pelo editor em *Projeto → Exportar*.
- `--simular` roda o butler com `--dry-run`: nada é enviado.
- `--so-linux` e `--so-windows` enviam um canal só.
- Os canais se chamam `linux` e `windows`, e o itch.io marca a plataforma pelo nome. A versão mostrada no itch.io é o commit (`git describe`).
- O script para antes de enviar se faltar a chave, o alvo, o butler, o executável, o `.pck` ou a pasta `data_Manguinhos_*` com as assemblies do C#.

Depois do envio, confira em <https://itch.io/dashboard> se a página continua em **Draft** ou **Restricted**. Para chamar testadores numa página restrita, use *Edit game → Visibility & access → Restricted* com senha, ou gere chaves de download em *Distribute*.

O executável de Windows não é assinado e sai com o ícone padrão do Godot (`application/modify_resources=false`, para exportar do Linux sem rcedit nem Wine). O Windows pode mostrar o aviso do SmartScreen; para testar, *Mais informações → Executar assim mesmo*.

## Demo de teste • Três dias no bairro

A jornada vai de sábado a segunda, com chamados da gráfica, servidor de casa, simulado do Colégio Imperial e balanço final. O jogo tem salvamento local. Consulte o [guia da demo](docs/DEMO.md) para os horários, a espera opcional pelo menu de pausa e o roteiro de validação.

Para gerar as duas builds locais depois da importação e da compilação, instale os modelos de exportação .NET correspondentes ao editor e execute na raiz do repositório:

```sh
mkdir -p builds/linux builds/windows
godot --headless --path game --export-release Linux
godot --headless --path game --export-release Windows
```

Distribua cada pasta inteira com uma cópia de `docs/DEMO.md`. O envio ao itch.io continua separado da exportação.
