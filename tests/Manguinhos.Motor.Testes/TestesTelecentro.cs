using System.Collections.Immutable;
using System.Text.Json.Nodes;
using Manguinhos.Motor;

public static class TestesTelecentro
{
    static void Exigir(bool ok,string mensagem) { if(!ok) throw new Exception(mensagem); }
    static Mundo A(Mundo m,Acao a)
    {
        var r=Homelab.Aplicar(m,a);Exigir(r.Aceita,r.Saida);return r.Mundo;
    }

    public static void Registrar(Action<string,Action> teste)
    {
        teste("telecentro: 13 identidades e endereços únicos, rede independente de casa/gráfica",()=>
        {
            var m=Homelab.CriarMundo() with { Local=Local.Telecentro,RoteadorLigado=false,Grafica=new EstadoGrafica { RoteadorTravado=true } };
            Exigir(RedeTelecentro.Postos.Length==13&&RedeTelecentro.Postos.Select(p=>p.Ip).Distinct().Count()==13,"cadastro inconsistente");
            foreach(var p in RedeTelecentro.Postos)
            {
                Exigir(Computadores.Perfil(p.Id).Local==Local.Telecentro,"local incorreto");
                var r=Homelab.Aplicar(m,new Acao.Comando(p.Id,"ip addr",p.Id));
                Exigir(r.Aceita&&r.Saida.Contains(p.Ip),"ip herdou a rede de casa");
                Exigir(WebSimulada.Consultar(m,p.Id,"http://telecentro.sistemas").Status==200,"web depende da gráfica/casa");
            }
        });
        teste("telecentro: postos públicos não acessam arquivos da equipe nem máquinas de casa",()=>
        {
            var m=Homelab.CriarMundo() with { Local=Local.Telecentro };
            var p=MaquinaId.Pc01Telecentro;
            Exigir(!Homelab.Aplicar(m,new Acao.Comando(MaquinaId.PcEquipe01Telecentro,"cat /etc/hosts",p)).Aceita,"público acessou equipe");
            Exigir(!Homelab.Aplicar(m,new Acao.Comando(MaquinaId.Pc,"cat /etc/hosts",p)).Aceita,"acessou casa");
            Exigir(!Homelab.Aplicar(m,new Acao.Comando(p,"ping 10.42.20.30",p)).Aceita,"ping cruzou segmentação");
            Exigir(Homelab.Aplicar(m,new Acao.Comando(p,"ping 10.42.10.11",p)).Aceita,"rede pública indisponível");
        });
        teste("telecentro: arquivos e desktop próprios voltam após troca de local e save",()=>
        {
            var p=MaquinaId.Pc01Telecentro;var m=A(Homelab.CriarMundo(),new Acao.IrPara(Local.Telecentro));
            m=A(m,new Acao.Editar(p,"/home/telecentro/notas.txt","pesquisa local",p));
            m=A(m,new Acao.GuardarEstacao(p,Computadores.Estado(m,p) with { Escuro=true,Usuario=Computadores.Protagonista }));
            m=A(m,new Acao.Navegar(p,"http://telecentro.sistemas"));
            m=A(A(m,new Acao.IrPara(Local.Quarto)),new Acao.IrPara(Local.Telecentro));
            var l=Save.Restaurar(Save.Serializar(EstadoJogo.Novo() with { Mundo=m }));Exigir(l.Aceito,l.Mensagem);
            m=l.Estado!.Mundo;
            Exigir(m.Ler(p,"/home/telecentro/notas.txt")=="pesquisa local"&&Computadores.Estado(m,p).Escuro&&Computadores.Estado(m,p).Navegacao.Count==1,"estado perdido");
            Exigir(!Computadores.Estado(m,MaquinaId.Pc02Telecentro).Escuro&&Computadores.Estado(m,MaquinaId.Pc02Telecentro).Usuario is null,"estado vazou");
            Exigir(m.Geracao==1,"notas do telecentro invalidaram evidência de casa");
        });
        teste("telecentro: visitar e entrar na conta não concede vínculo nem aprovação",()=>
        {
            var id=MaquinaId.PcEquipe01Telecentro;var m=A(Homelab.CriarMundo(),new Acao.IrPara(Local.Telecentro));
            m=A(m,new Acao.GuardarEstacao(id,Computadores.Estado(m,id) with { Usuario=Computadores.Protagonista }));
            Exigir(WebSimulada.Consultar(m,id,"http://telecentro.sistemas/gestao").Status==403,"vínculo concedido pela visita");
            Exigir(WebSimulada.Consultar(m,id,"http://universidade.sistemas/pesquisa").Status==403,"ingresso universitário automático");
            Exigir(m.Web.Servicos.Values.All(s=>s.Inscricoes.Count==0),"inscrição inventada");
        });
        teste("telecentro: migração de estacoes-1 preserva desktop e acrescenta só dados ausentes",()=>
        {
            var e=EstadoJogo.Novo();
            var antigos=e.Mundo.Estacoes.Where(p=>!RedeTelecentro.Contem(p.Key)).ToImmutableSortedDictionary();
            antigos=antigos.SetItem(MaquinaId.Pc,antigos[MaquinaId.Pc] with { Escuro=true });
            var arquivos=e.Mundo.Arquivos.Where(p=>!RedeTelecentro.Postos.Any(t=>p.Key.StartsWith(t.Id+":"))).ToImmutableDictionary();
            e=e with { Mundo=e.Mundo with { Estacoes=antigos,Arquivos=arquivos } };
            var json=JsonNode.Parse(Save.Serializar(e))!;json["versaoConteudo"]="estacoes-1";
            var l=Save.Restaurar(json.ToJsonString());Exigir(l.Aceito,l.Mensagem);
            Exigir(l.Estado!.Mundo.Estacoes.Count==Computadores.Perfis.Length,"postos ausentes");
            Exigir(l.Estado.Mundo.Estacoes[MaquinaId.Pc].Escuro&&!l.Estado.Mundo.Estacoes[MaquinaId.Pc].ImportarPreferenciasLegadas,"aparência antiga sobrescrita");
            Exigir(l.Estado.Mundo.Ler(MaquinaId.Pc10Telecentro,"/etc/hosts") is not null,"arquivos ausentes");
        });
        teste("telecentro: horário de sábado e saída livre para casa",()=>
        {
            Exigir(Calendario.Fechado(Local.Telecentro,Calendario.MinutoDe(1,8)) is null,"fechado no sábado");
            Exigir(Calendario.Fechado(Local.Telecentro,Calendario.MinutoDe(2,9)) is not null,"aberto no domingo");
            Exigir(Calendario.Fechado(Local.Telecentro,Calendario.MinutoDe(3,18)) is not null,"aberto depois do horário");
            var m=Homelab.CriarMundo() with { Local=Local.Telecentro };
            Exigir(A(m,new Acao.IrPara(Local.Quarto)).Local==Local.Quarto,"não saiu");
        });
    }
}
