# Manguinhos · Desenvolvimento na AWS e importação para Linux

Use a **VM** para compilar, importar os recursos do Godot, executar a regressão e exportar a demo. Use o **computador local** para guardar o código, testar o executável na RX 580 e comparar as versões.

- **Para jogar a M5.2 já baixada**, vá ao [passo 6](#6-jogar-no-linux).
- **Para baixar uma nova versão compilada**, faça o [passo 1](#1-conectar-e-conferir-as-duas-cópias) e os passos 4 a 6.
- **Para trazer alterações de código feitas na VM**, siga os passos 1 e 2 e depois o [passo 3B](#3b-trazer-commits-da-vm-para-o-computador).
- **Para abrir o projeto no editor**, siga o [passo 7](#7-abrir-o-código-no-godot-local).

## Referência da retomada em 19/12/2026

| Item | Valor conferido |
|---|---|
| Projeto local | `/home/eu/Documentos/GitHub/manguinhos` |
| Projeto na VM | `/home/ubuntu/manguinhos` |
| Repositório | `https://github.com/cvaraujo11/manguinhos.git` |
| Branch nas duas máquinas | `dev/retomada-demo` |
| Revisão usada no build da M5.2 | `806cbe6`, sobre a `main` em `c7c3e9d` |
| VM de desenvolvimento | EC2 `c7i.2xlarge`, Ubuntu 24.04, 8 vCPUs, 16 GB, 100 GB gp3, `us-east-1` |
| Ferramentas na VM | Godot 4.8 .NET, modelos `4.8.stable.mono`, SDK .NET 10.0.405 |
| Linux anterior | `builds/linux/` |
| Linux da M5.2 | `builds/m52/linux/` |

A VM usa renderização por software. A validação gráfica da M5.2 foi feita na RX 580 local. A G5 estava pendente de cota. A configuração SSH de 13/12 aponta para a VM anterior, já excluída.

### Ferramentas padrão após a migração de 19/12/2026

Na VM, `godot` e `godot-mono` usam a distribuição .NET de Godot 4.8 estável. O inicializador em `/usr/local/bin/godot48` configura `DOTNET_ROOT` e o caminho do SDK para o editor e os subprocessos. O comando `dotnet` aponta para `/opt/dotnet-10.0.405/dotnet`. Os modelos correspondentes ficam em `~/.local/share/godot/export_templates/4.8.stable.mono/`. O registro x64 em `/etc/dotnet/install_location_x64` também aponta para o SDK 10, para que os executáveis do motor iniciem diretamente. Para reproduzir uma revisão antiga, a VM mantém `godot47` e `/usr/bin/dotnet` disponíveis separadamente.

Na primeira abertura de um checkout novo, compile o projeto C# e importe os recursos antes de iniciar o jogo. Use um perfil temporário no teste de inicialização para preservar os dados da partida.

```bash
cd ~/manguinhos
dotnet build game/Manguinhos.csproj &&
  godot --headless --editor --path game --import &&
  XDG_DATA_HOME="$(mktemp -d)" godot --headless --path game --quit --verbose
```

## 1. Conectar e conferir as duas cópias

Execute os blocos em **Bash no computador local**, na mesma sessão. Os comandos com `ssh` executam a parte entre aspas na VM. Ao abrir outro terminal, repita este bloco.

```bash
cd /home/eu/Documentos/GitHub/manguinhos
CONF="$HOME/.ssh/manguinhos-aws-1219.conf"
RAMO=dev/retomada-demo
export GIT_SSH_COMMAND="ssh -F $CONF"

git status -sb
git log -1 --oneline
ssh -F "$CONF" manguinhos '
  cd ~/manguinhos && git status -sb && git log -1 --oneline &&
  godot --version && dotnet --version && df -h /
'
```

O arquivo de configuração define o apelido `manguinhos`, o usuário `ubuntu`, o endereço, a chave privada e o arquivo de chaves conhecidas. Mantenha esses arquivos em `~/.ssh/`, fora do Git. Para uma sessão interativa, execute `ssh -F "$CONF" manguinhos`. Digite `exit` para voltar ao terminal local. Isso mantém a instância ligada.

Antes de transferir código, confira a branch e as linhas abaixo dela em `git status -sb`. Se houver alterações inesperadas, inspecione `git diff`, `git diff --cached` e os arquivos novos. Preserve o trabalho na máquina de origem antes de atualizar a outra.

## 2. Desenvolver e registrar as mudanças

Na M5.2, editamos localmente, enviamos os arquivos em trabalho à VM para testes e sincronizamos o commit com um `git bundle`. Para repetir o fluxo com menos risco de sobrescrever arquivos, os passos abaixo transferem **commits**. Se precisar testar antes de concluir uma etapa, crie um commit de trabalho na branch de desenvolvimento.

Na máquina em que editou o projeto, execute estes comandos dentro do repositório.

```bash
git status -sb
git diff
git add -p
```

Inclua arquivos novos explicitamente com `git add caminho/do/arquivo`. Revise também os arquivos `.uid` e `.import` criados pelo Godot. Deixe de fora `.godot/`, `bin/`, `obj/`, `builds/`, chaves e perfis de jogador. Para mudanças nas regras do motor, inclua testes e rode `dotnet run --project tests/Manguinhos.Motor.Testes` antes do commit.

```bash
git diff --cached --check
git diff --cached --stat
git commit -m "Descreva a alteração desta etapa"
git status -sb
```

Escolha **3A** ou **3B** conforme a origem da alteração. Se as duas cópias já têm o mesmo commit e estão limpas, pule para o passo 4. O GitHub só recebe mudanças quando alguém faz uma publicação explícita. Clonar a `main` não recupera automaticamente a branch de trabalho.

## 3A. Enviar commits locais à VM

No computador local, o bloco abaixo gera um pacote apenas com os commits que faltam na VM. O envio exige que a VM esteja na branch esperada e que sua revisão seja ancestral da revisão local. O pacote inclui o histórico das alterações, inclusive exclusões de arquivos rastreados.

```bash
(
  set -euo pipefail
  test "$(git branch --show-current)" = "$RAMO"
  test -z "$(git status --porcelain)"
  base=$(ssh -F "$CONF" manguinhos 'git -C ~/manguinhos rev-parse HEAD')
  if test "$base" = "$(git rev-parse HEAD)"; then
    echo "Os commits já coincidem. Confira o status do passo 1."
    exit 0
  fi
  git merge-base --is-ancestor "$base" HEAD
  pasta=$(mktemp -d)
  trap 'rm -f "$pasta/etapa.bundle" && rmdir "$pasta"' EXIT
  git bundle create "$pasta/etapa.bundle" HEAD "^$base"
  ssh -F "$CONF" manguinhos '
    set -eu
    cd ~/manguinhos
    test "$(git branch --show-current)" = dev/retomada-demo
    test -z "$(git status --porcelain)"
    pacote=$(mktemp)
    cat > "$pacote"
    git bundle verify "$pacote"
    git fetch "$pacote" HEAD
    rm -f "$pacote"
    git merge --ff-only FETCH_HEAD
    git status -sb
  ' < "$pasta/etapa.bundle"
  test "$(git rev-parse HEAD)" = "$(ssh -F "$CONF" manguinhos 'git -C ~/manguinhos rev-parse HEAD')"
  echo "Revisão sincronizada"
)
```

Se a VM também tiver commits próprios, faça primeiro o `fetch` do passo 3B e compare os históricos. Se o Git não reconhecer a revisão de origem, confira se os dois clones têm o histórico completo.

## 3B. Trazer commits da VM para o computador

Use este caminho quando o código tiver sido alterado e commitado na VM. O Git lê diretamente o clone remoto pelo SSH configurado no passo 1. Alterações sem commit e arquivos ignorados ficam na VM.

```bash
git fetch manguinhos:/home/ubuntu/manguinhos "refs/heads/$RAMO:refs/remotes/vm/$RAMO"
git log --left-right --oneline "HEAD...vm/$RAMO"
git diff --stat "HEAD..vm/$RAMO"
```

Na listagem, `<` indica commits exclusivos da máquina local e `>` indica commits exclusivos da VM. Confira o resultado antes de integrar.

```bash
(
  set -e
  test "$(git branch --show-current)" = "$RAMO"
  test -z "$(git status --porcelain)"
  git merge --ff-only "vm/$RAMO"
  git status -sb
  git log -1 --oneline
)
```

Se houver commits dos dois lados, o avanço direto será recusado. Preserve ambas as revisões e resolva a divergência em uma branch de integração. Evite `reset --hard`, cópias por cima da pasta inteira e `rsync --delete`.

## 4. Compilar, testar e exportar na VM

Os scripts abaixo estão em `/home/ubuntu/bin` na VM atual. Eles foram instalados durante o provisionamento e ficam fora do repositório. Execute uma etapa por vez. Prossiga somente se a anterior passar.

```bash
ssh -F "$CONF" manguinhos '~/bin/validar-manguinhos'
```

O script testa o motor, compila `game/Manguinhos.csproj`, importa os recursos com o editor em modo headless e executa as suítes do MouriscoOS e do Godot. A referência da migração para Godot 4.8 é de **1.002 verificações aprovadas**, sendo 195 do motor, 639 do desktop e 168 do Godot. O total pode mudar com os próximos testes.

Desde 21/12/2026, quando as duas suítes passam, o validador da VM chama `~/bin/limpar-copia-desktop`. Ele remove apenas `game/.godot` e `game/assets` da cópia temporária indicada na última linha de `~/logs/desktop.log`. Preserva capturas, logs, perfis e código. Para depurar com a cópia completa, execute `MANTER_COPIA_DESKTOP=1 ~/bin/validar-manguinhos` na VM. Rodar `verificar.sh` diretamente também mantém a cópia completa.

```bash
ssh -F "$CONF" manguinhos '~/bin/exportar-manguinhos'
```

O segundo script usa os presets `Linux` e `Windows` de `game/export_presets.cfg`. Gera as pastas `~/manguinhos/builds/linux/` e `~/manguinhos/builds/windows/`, copia [DEMO.md](DEMO.md) como `LEIA-ME.md` e chama `~/bin/testar-linux-manguinhos`. Esse teste abre o executável em tela virtual, captura o menu e clica em **Sair**. Se o menu mudar, confira a captura e as coordenadas do clique. O executável Windows requer validação própria no Windows.

Se uma etapa falhar, confira os logs antes de repetir a execução, pois os scripts substituem os registros anteriores.

```bash
ssh -F "$CONF" manguinhos 'tail -n 12 ~/logs/{motor,build,import,desktop,godot,export-linux,export-windows,linux-execucao}.log'
```

Se precisar gerar **somente Linux** após a validação, use este bloco no lugar do segundo script:

```bash
ssh -F "$CONF" manguinhos '
  set -e
  cd ~/manguinhos
  mkdir -p builds/linux
  godot --headless --path game --export-release Linux
  cp docs/DEMO.md builds/linux/LEIA-ME.md
  ~/bin/testar-linux-manguinhos
'
```

## 5. Importar o build Linux e conferir a integridade

Após a exportação, gere o manifesto na VM. Ele fica um nível acima da pasta Linux para não incluir a si próprio. Não faça outra exportação enquanto a transferência estiver em andamento.

```bash
ssh -F "$CONF" manguinhos 'bash -s' <<'REMOTO'
set -euo pipefail
cd ~/manguinhos/builds/linux
test -x Manguinhos.x86_64
test -s Manguinhos.pck
test -d data_Manguinhos_linuxbsd_x86_64
find . -type f -print0 | sort -z | xargs -0 sha256sum > ../linux.sha256
wc -l ../linux.sha256
REMOTO
```

No computador local, escolha um destino novo. O exemplo usa a revisão da VM e um identificador único. O `rsync` copia o diretório completo e mantém as permissões de execução.

```bash
(
  set -euo pipefail
  revisao=$(ssh -F "$CONF" manguinhos 'git -C ~/manguinhos rev-parse --short HEAD')
  mkdir -p builds
  destino=$(mktemp -d "$PWD/builds/${revisao}-XXXXXX")
  echo "Destino: $destino"
  rsync -az --partial --stats -e "ssh -F $CONF" \
    manguinhos:manguinhos/builds/{linux,linux.sha256} "$destino/"
  cd "$destino/linux"
  sha256sum --quiet -c ../linux.sha256
  test -x Manguinhos.x86_64
  echo "Build conferido em $PWD"
)
```

Em caso de interrupção, reutilize a pasta indicada em **Destino** para repetir o `rsync` e a conferência. O manifesto da M5.2 contém 190 arquivos. Novas versões podem ter outra quantidade. Se o checksum falhar, refaça a cópia antes de jogar.

## 6. Jogar no Linux

Execute a M5.2 já instalada com os comandos abaixo.

```bash
cd /home/eu/Documentos/GitHub/manguinhos/builds/m52/linux
sha256sum --quiet -c ../linux.sha256 && ./Manguinhos.x86_64
```

Para outra revisão, use a pasta impressa no final do passo 5. Mantenha juntos o executável, o `Manguinhos.pck` e a pasta `data_Manguinhos_linuxbsd_x86_64/`. A versão exportada roda sem abrir o editor.

- **Teste isolado**, sem alterar as partidas habituais: `XDG_DATA_HOME=$(mktemp -d) ./Manguinhos.x86_64`.
- **Compatibilidade gráfica**: `./Manguinhos.x86_64 --rendering-method gl_compatibility`. SSAO e SSIL ficam indisponíveis.
- **Perfil habitual**: o Godot usa normalmente `~/.local/share/godot/app_userdata/Manguinhos/`. Diferentes builds podem compartilhar esses saves. Faça uma cópia antes de testar migrações.

Na M5.2, abra `builds/m52/comparar.html` no navegador para ver as capturas locais. Para reproduzir as medições, consulte [ILUMINACAO.md](ILUMINACAO.md).

## 7. Abrir o código no Godot local

Este passo é opcional para quem só quer jogar. Depois de sincronizar o código, use o Godot 4.8 **.NET** e o SDK .NET 10. O primeiro processamento dos recursos pode demorar.

```bash
cd /home/eu/Documentos/GitHub/manguinhos
godot --version
dotnet --version
dotnet build game/Manguinhos.csproj &&
  godot --headless --editor --path game --import &&
  godot --editor --path game
```

Pela interface, escolha **Importar** e selecione `game/project.godot`. O Godot reconstrói o cache `game/.godot/` em cada máquina. Para validar gráficos, confira o adaptador informado pelo Godot. `llvmpipe` indica renderização pela CPU.

## 8. Preservar o trabalho antes de substituir a VM

1. Rode o passo 1 e confira arquivos novos, alterações sem commit e branches remotas de trabalho. Registre os arquivos que devem ser preservados e traga os commits pelo passo 3B.
2. Guarde as exportações desejadas pelo passo 5. Copie também os scripts externos e, se necessário, os logs e as capturas.
3. Confira o backup no computador. O bloco abaixo salva o histórico Git da VM e os quatro scripts auxiliares em uma pasta privada fora do projeto. O bundle não contém alterações sem commit, caches ou builds.

```bash
(
  set -euo pipefail
  umask 077
  backup=$(mktemp -d "$HOME/manguinhos-vm-XXXXXX")
  echo "Backup: $backup"
  ssh -F "$CONF" manguinhos 'git -C ~/manguinhos bundle create - --all' > "$backup/repositorio.bundle"
  git -C /home/eu/Documentos/GitHub/manguinhos bundle verify "$backup/repositorio.bundle"
  scp -F "$CONF" manguinhos:bin/{validar-manguinhos,limpar-copia-desktop,exportar-manguinhos,testar-linux-manguinhos} "$backup/"
)
```

Em uma VM nova, reinstale Git, SDK .NET 10, Godot 4.8 .NET e os modelos correspondentes, além de `rsync`, Xvfb, Xauth, xdotool, ImageMagick e os drivers gráficos. Restaure os scripts em `~/bin/` com permissão de execução. Para recuperar um clone sem depender de publicação no GitHub, copie o bundle para a nova VM e execute nela `git clone -b dev/retomada-demo ~/repositorio.bundle ~/manguinhos` em um destino livre. Em seguida, ajuste o remoto com `git -C ~/manguinhos remote set-url origin https://github.com/cvaraujo11/manguinhos.git`.

Se o SSH expirar, confira o estado da EC2, o endereço público e a regra TCP 22 para seu IP atual. Se a chave do servidor mudar, valide a impressão digital no console da EC2 antes de atualizar o arquivo de hosts conhecidos. Mantenha a verificação estrita ativa.

**A VM permanece ligada** até ordem expressa do desenvolvedor. Encerrar o terminal SSH não interrompe a cobrança da instância.
