# M5.1 · Jogabilidade da demo

Em 13/12/2026, a M5.1.6 integrou a validação da jornada de três dias às verificações de interação, ritmo, salvamento e acessibilidade. O [guia da demo](DEMO.md) descreve os controles e as regras para os jogadores.

## Resultado na VM Linux

| Suíte | Verificações aprovadas |
|---|---:|
| Motor | 184 |
| MouriscoOS, computadores e telecentro | 271 |
| Interação, ritmo e tutorial | 26 |
| Acessibilidade e persistência de preferências | 25 |
| Salvamento e recuperação | 22 |
| Jornada, balanço e saída | 55 |
| **Total** | **583** |

A primeira partida executou o tutorial, respondeu à gráfica, diagnosticou o cabo no terminal, restabeleceu a conexão, visitou a gráfica e fez o simulado no laboratório. A segunda pulou o tutorial e perdeu a prova. Ambas chegaram ao balanço e reabriram o resultado em outro processo. Os testes aceleram o relógio, posicionam a câmera e acionam controles programaticamente.

A validação também cobriu o cancelamento da saída após falha de gravação e o fechamento durante uma viagem. A suíte final não registrou erros de script nem avisos de recursos em uso ao encerrar. Os testes de falha de escrita provocam avisos intencionais em perfis temporários.

## Reprodução

Use a raiz do repositório no Linux com Godot 4.7.2 .NET, .NET 8, Python 3, rsync, Xvfb e xauth. Importe os recursos conforme o [README](../README.md) antes da primeira execução.

```sh
dotnet run --project tests/Manguinhos.Motor.Testes
dotnet build game/Manguinhos.csproj
GODOT_CMD=godot bash tests/Manguinhos.Desktop.Testes/verificar.sh
bash tests/godot/verificar.sh
```

## Antes da distribuição pública

Os ZIPs de Linux e Windows passaram na verificação SHA-256 e na leitura integral dos arquivos. A versão Linux exportada reabriu uma partida concluída e encerrou normalmente. A VM usou renderização por software e áudio Dummy. Ainda faltam execução nativa no Windows, avaliação de desempenho em hardware real, escuta do áudio e uma sessão com alguém que desconheça o jogo.
