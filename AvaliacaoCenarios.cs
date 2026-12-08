using System.Collections.Generic;
using System.Linq;

namespace SuperRPG__CSharp_
{
    // Roda os melhores cromossomos do treino contra cada configuracao de monstros (media, facil, dificil).
    class AvaliacaoCenarios
    {
        public class Linha
        {
            public int Pontuacao;
            public int Andar;
            public int Mortos;
            public int Mortes;
            public int DanoSofrido;
            public int OuroGasto;
            public bool Alcancou;
            public string Escolhas;
        }

        public class Resultado
        {
            public string Cenario;
            public int Candidatos;
            public int Melhor;
            public int Pior;
            public double Media;
            public int AndarMelhor;
            public int MortesMelhor;
            public int Limparam;
            public List<Linha> Linhas = new List<Linha>();
        }

        public static List<Resultado> Executar(List<Populacao> candidatos, int andares, List<Dictionary<string, int>> linhasJson)
        {
            List<Resultado> resultados = new List<Resultado>();
            foreach (Cenario cenario in new[] { Cenario.Medio, Cenario.Facil, Cenario.Dificil })
            {
                Game jogo = new Game(andares * 3);
                CenariosMonstros.Preencher(jogo.monstro, cenario, andares, linhasJson);

                Resultado resultado = new Resultado { Cenario = CenariosMonstros.Nome(cenario) };
                foreach (Populacao candidato in candidatos)
                {
                    Populacao avaliado = new Populacao(candidato.escolhas);
                    AG.Avaliar(avaliado, jogo);
                    resultado.Linhas.Add(new Linha
                    {
                        Pontuacao = avaliado.fitnessSum,
                        Andar = avaliado.fitness[2] / 3000,
                        Mortos = avaliado.fitness[2] / 1000,
                        Mortes = avaliado.mortes,
                        DanoSofrido = avaliado.fitness[1],
                        OuroGasto = avaliado.fitness[4],
                        Alcancou = avaliado.alcancado,
                        Escolhas = avaliado.escolhas
                    });
                }

                resultado.Candidatos = resultado.Linhas.Count;
                resultado.Melhor = resultado.Linhas.Max(l => l.Pontuacao);
                resultado.Pior = resultado.Linhas.Min(l => l.Pontuacao);
                resultado.Media = resultado.Linhas.Average(l => l.Pontuacao);
                Linha melhor = resultado.Linhas.First(l => l.Pontuacao == resultado.Melhor);
                resultado.AndarMelhor = melhor.Andar;
                resultado.MortesMelhor = melhor.Mortes;
                resultado.Limparam = resultado.Linhas.Count(l => l.Alcancou);
                resultados.Add(resultado);
            }
            return resultados;
        }
    }
}
