# Identidades institucionais nos portais

Primeira aplicação em código em 18/10/2026, para avaliação visual no PC. Responde à orientação de dar identidade própria às instituições e à densidade das referências em `referencia/navegador/`. Não muda os nomes nem os vínculos definidos na lore.

| Instituição | Marca e paleta | Composição |
|---|---|---|
| Colégio Imperial | Escudo geométrico com frontão e três colunas; verde profundo `#254f45`, creme `#f5f0e4` e detalhe dourado. Evoca o colégio tradicional do Centro sem reproduzir brasão real | Cabeçalho institucional, navegação horizontal, portal em duas colunas e seções com régua superior. Edital em coluna contínua, com requisitos e situação da candidata |
| Universidade Federal da Guanabara | Monograma U com linhas de água; azul `#183e68`, papel azulado `#eef3f9`, ciano. Nome abreviado UFGB acompanhado do nome completo | Navegação lateral em janela larga; conteúdo acadêmico em sequência vertical, marcado por régua lateral. A navegação volta ao topo em janela estreita |
| Fundação Manguinhos / Telecentro | Dois módulos conectados por um eixo e nós; terracota `#9d442e`, papel quente `#fbf1e6`, ocre. Fundação assina a marca; telecentro identifica o serviço | Navegação horizontal, oficinas e rede em duas colunas quando houver espaço, seções com régua inferior. Integração entre território, formação e infraestrutura |

Os símbolos são SVGs próprios em `game/assets/identidade/`, escaláveis e sem dependência de fontes externas. Adwaita Sans permanece como família embarcada; peso, escala e assinatura compõem as marcas tipográficas. A Empresa Pública mantém sua própria marca no crédito de desenvolvimento e sustentação, sem substituir a instituição responsável pelo conteúdo.

A moldura do navegador — endereço, histórico, favoritos e controles — pertence ao MouriscoOS e segue GNOME/Adwaita. As superfícies editoriais dos sites conservam suas cores institucionais nos temas claro e escuro. O estado HTTP e a sessão continuam visíveis como texto; as cores das instituições não representam disponibilidade ou autorização.

O diretório inicial usa grade quando há largura. Editais preservam leitura contínua; as demais grades passam a uma coluna com janela estreita ou texto ampliado. Links e ações continuam consultando o motor existente. Nenhum botão representa serviço ainda inexistente.

Esta é a base das três identidades presentes na web simulada. Guanabara Jr. e aplicações futuras devem receber desdobramentos próprios quando suas páginas forem implementadas. Esta entrega não acrescenta downloads, cursos ou estados de inscrição fictícios para preencher a tela.

## Verificação visual em 18/10/2026

Com Xvfb disponível, as capturas reais dos três portais foram inspecionadas em 1280×720. O cabeçalho foi compactado, a identificação HTTP passou para a moldura do navegador e as páginas iniciais passaram a priorizar as seções de conteúdo, com a ação do processo seletivo depois delas. A suíte verifica também meia janela com texto ampliado, rolagem e restauração entre processos. A validação técnica não substitui a avaliação das marcas pelo usuário.
