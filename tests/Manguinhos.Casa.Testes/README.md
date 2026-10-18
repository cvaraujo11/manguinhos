# Verificação da cena experimental da casa

Na raiz do repositório, com Godot .NET e .NET 8 instalados:

```bash
godot --headless --editor --path game --import
dotnet build game/Manguinhos.csproj
godot --headless --path game --script ../tests/Manguinhos.Casa.Testes/verificar_rotas.gd
godot --headless --path game --script ../tests/Manguinhos.Casa.Testes/verificar_escada.gd
```

O primeiro teste percorre segmentos horizontais das rotas entre os cômodos nos dois sentidos, com a cápsula real do jogador e colisões ativas. Grava `/tmp/rotas-casa.json`; para mudar o destino, acrescente `-- --relatorio /caminho/relatorio.json`. Um bloqueio faz o processo retornar 1.

O teste da escada envia ações de movimento ao jogador por quadros de física e verifica a chegada à laje com apoio no piso. Ele cobre a subida, que não pode ser verificada por uma varredura horizontal em altura constante. O resultado aparece no stdout e o processo retorna 1 se o percurso não atingir o destino.

Os testes usam uma cena separada da partida principal e não iniciam um jogo novo nem solicitam gravação de save. A conferência de geometria/texturas dos dez modelos é independente:

```bash
~/ia3d-env/bin/python ferramentas/ia3d/verificar_prontidao.py game/assets/modelos/ia/casa
```
