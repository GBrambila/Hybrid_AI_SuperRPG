using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace SuperRPG__CSharp_
{   

    class Program
    {
        public static class Constants
        {
            public const int QuantOptions = 4;
            // Numero de andares do treino. Pode ser passado por argumento (ex.: "SuperRPG.exe 60").
            // Os andares 0..13 vem do Monstros.json; do 14 em diante o jogo original repete o mesmo padrao.
            public static int QuantFloor = 26;
            public static int UltimoAndar
            {
                get { return QuantFloor - 1; }
            }
            public const int TamanhoPopulacao = 1000;
            public const float TaxadeCruzamento = 0.5f;
            public const float TaxaMutacao = 0.08f;
            public const float TaxaMutacaoSalto = 0.2f;   // chance de a mutacao sortear o valor inteiro (exploracao)
            public const int QuantFilhos = (int)(TamanhoPopulacao * TaxadeCruzamento);
            public const int QuantVizinhos = (int)(TamanhoPopulacao * TaxadeCruzamento);
            // Limite de mortes do plano: a morte reseta o HP (permite seguir explorando); ao chegar no limite
            // a simulacao do plano para e os andares restantes valem 0.
            // 1 = jogo original (a 1a morte encerra o plano) e limita a busca aos andares baixos.
            public const int MaxMortes = 3;
            // Cada morte custa PenalidadeMorte x andares restantes, com teto de MaxAndaresPenalidade andares:
            // morrer no comeco pesa muito mais, mas morrer no meio nao inviabiliza runs longas (sem o teto,
            // um plano profundo que morre no andar 19 de 30 paga mais do que ganha nos andares seguintes).
            public const int PenalidadeMorte = 500;
            public const int MaxAndaresPenalidade = 6;
            // Pesos (%) dos cenarios de monstros na nota de treino (somam 100).
            public const int PesoMedio = 50;
            public const int PesoFacil = 25;
            public const int PesoDificil = 25;
            public const float PercentualCatastrofe = 0.25f;  // fracao da populacao substituida (so os piores)
            public const float PercentualElite = 0.05f;       // fracao dos melhores preservada intacta
            public const float PercentualImigrantes = 0.2f;   // fracao dos substitutos sorteada do zero
            public const int MutacoesCatastrofe = 6;          // genes alterados em cada variante da elite
            public const float PercentualSemeadura = 0.10f;   // fracao da populacao inicial com politicas prontas
            public const int MaxCandidatosCenario = 100;      // melhores planos testados nos cenarios facil/dificil/medio
            public const int MaxSemMelhoraGA = 500;      // geracoes sem melhora antes de chamar o Tabu
            public const int MaxCiclosTabu = 3;          // ciclos AG<->Tabu sem melhora global antes de encerrar
        }

        static string CaminhoMonstros()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string[] candidatos =
            {
                Path.Combine(baseDir, "Monstros.json"),
                Path.Combine(baseDir, "data", "Monstros.json"),
                "Monstros.json",
                Path.Combine("data", "Monstros.json")
            };
            foreach (string candidato in candidatos)
            {
                if (File.Exists(candidato))
                    return candidato;
            }
            throw new FileNotFoundException("Monstros.json nao encontrado. Ele deve estar em data\\ e e copiado para o diretorio de saida no build.");
        }

        static bool MelhorLimpou(Populacao[] pop, List<int> fitness)
        {
            // "Limpou" = venceu os tres cenarios: com a nota sendo a media deles, vencer so o medio
            // pararia a busca antes de o plano ficar robusto.
            Populacao melhor = pop[fitness.IndexOf(fitness.Max())];
            return melhor.alcancado && melhor.alcancadoFacil && melhor.alcancadoDificil;
        }

        static Game CriarCenario(Cenario cenario, List<Dictionary<string, int>> linhas)
        {
            Game jogo = new Game(Constants.QuantFloor * 3);
            CenariosMonstros.Preencher(jogo.monstro, cenario, Constants.QuantFloor, linhas);
            return jogo;
        }

        public static void Main(string[] args)
        {
            int andares;
            if (args.Length > 0)
            {
                if (int.TryParse(args[0], out andares) && andares >= GeradorMonstros.UltimoAndarFixo + 1)
                    Constants.QuantFloor = andares;
                else
                    Console.WriteLine($"Argumento ignorado: informe o numero de andares (>= {GeradorMonstros.UltimoAndarFixo + 1}); recebido: {args[0]}");
            }

            using (LogExecucao log = new LogExecucao())
            {
                Output saida = new Output();
                log.IniciarCapturaConsole();

                string caminhoMonstros = CaminhoMonstros();
                var linhas = JsonConvert.DeserializeObject<List<Dictionary<string, int>>>(File.ReadAllText(caminhoMonstros));
                if (linhas == null || linhas.Count < GeradorMonstros.MinimoLinhas)
                    throw new InvalidOperationException(
                        $"Monstros.json precisa ter pelo menos {GeradorMonstros.MinimoLinhas} monstros (andares 0..{GeradorMonstros.UltimoAndarFixo}); " +
                        $"os andares seguintes sao gerados. Encontrados: {(linhas == null ? 0 : linhas.Count)}.");

                log.RegistrarConfiguracao(
                    new KeyValuePair<string, string>("monstros_json", caminhoMonstros),
                    new KeyValuePair<string, string>("linhas_monstros_json", linhas.Count.ToString()),
                    new KeyValuePair<string, string>("quantidade_monstros", (Constants.QuantFloor * 3).ToString()),
                    new KeyValuePair<string, string>("ultimo_andar", Constants.UltimoAndar.ToString()),
                    new KeyValuePair<string, string>("andares_gerados", GeradorMonstros.QuantidadeGerada(Constants.QuantFloor, linhas.Count).ToString()),
                    new KeyValuePair<string, string>("seed_random", "nao fixada (Random sem semente)"));

                Game cenarioMedio = CriarCenario(Cenario.Medio, linhas);
                Game cenarioFacil = CriarCenario(Cenario.Facil, linhas);
                Game cenarioDificil = CriarCenario(Cenario.Dificil, linhas);

                AG ag = new AG(cenarioMedio, cenarioFacil, cenarioDificil);
                Populacao[] pop = new Populacao[Constants.TamanhoPopulacao];
                Populacao[] filho = new Populacao[Constants.QuantFilhos];
                ag.popular(ref pop);
                ag.semear(ref pop);
                ag.popular(ref filho);

                List<int> fitnessTotal = ag.avaliacao(ref pop);
                int ciclosTabuSemMelhora = 0;

                for (int geracao = 0; ciclosTabuSemMelhora < Constants.MaxCiclosTabu && !MelhorLimpou(pop, fitnessTotal); geracao++)
                {
                    ag.classificacao(ref pop, saida, fitnessTotal);

                    ag.recombinacao(ref pop, ref filho);

                    ag.avaliacao(ref filho);

                    ag.sobrevivem(ref pop, filho, saida, geracao, ref fitnessTotal);

                    filho = new Populacao[Constants.QuantFilhos];

                    ag.popular(ref filho);

                    if (MelhorLimpou(pop, fitnessTotal))
                        break;

                    if (saida.denovo >= Constants.MaxSemMelhoraGA)
                    {
                        saida.denovo = 0;
                        Console.WriteLine("\n\nTABU");

                        int melhorAntesDoTabu = fitnessTotal.Max();
                        int idxBest = fitnessTotal.IndexOf(melhorAntesDoTabu);
                        Tabu tabu = new Tabu(pop[idxBest].escolhas, pop[idxBest].fitnessSum);

                        do
                        {
                            tabu.GerarVizinhanca((int)(tabu.countToBTMax * 0.01));

                            tabu.AvaliarVizinhanca(ag);

                        } while (tabu.countToBTMax < tabu.BTMax);

                        ag.sobrevivem(ref pop, tabu.PopulacaoFinal(ag), saida, geracao, ref fitnessTotal);

                        bool melhorou = tabu.melhorFitness > melhorAntesDoTabu;
                        bool limpou = MelhorLimpou(pop, fitnessTotal);

                        if (melhorou)
                            ciclosTabuSemMelhora = 0;
                        else
                            ciclosTabuSemMelhora++;

                        log.RegistrarTabu(geracao, ciclosTabuSemMelhora, melhorAntesDoTabu, tabu.melhorFitness, pop, fitnessTotal);

                        if (limpou)
                            break;

                        if (!melhorou && ciclosTabuSemMelhora < Constants.MaxCiclosTabu)
                            ag.catastrofe(ref pop, ref fitnessTotal);
                    }
                }

                int idxMelhorFinal = fitnessTotal.IndexOf(fitnessTotal.Max());
                saida.descricaoCromo(pop[idxMelhorFinal].gene);
                Console.WriteLine("\n\n" + pop[idxMelhorFinal].escolhas);
                log.RegistrarFinal(pop, fitnessTotal);

                List<Populacao> melhores = LogExecucao.MelhoresCandidatos(pop, fitnessTotal);
                if (melhores.Count > Constants.MaxCandidatosCenario)
                    melhores = melhores.Take(Constants.MaxCandidatosCenario).ToList();
                log.RegistrarCenarios(AvaliacaoCenarios.Executar(melhores, Constants.QuantFloor, linhas));

                Console.WriteLine("\n\nLogs salvos em: " + log.Pasta);
            }

            Console.ReadLine();
        }
    }
}
