using System;
using System.Collections.Generic;
using System.Linq;

namespace SuperRPG__CSharp_
{
    class Tabu
    {
        Populacao[] Vizinhos = new Populacao[Program.Constants.QuantVizinhos];
        // Memoria de curto prazo: solucoes visitadas recentemente
        readonly List<string> ListaTabu = new List<string>();

        public int countToBTMax = 0;
        public double BTMax = Utilities.chao((int)(4500 - 1000 * Math.Log10(Program.Constants.TamanhoPopulacao)), 0, 500);

        string atual;                 // solucao corrente (de onde a vizinhanca e gerada)
        public string melhorSol;      // melhor solucao encontrada pelo Tabu
        public int melhorFitness;

        public Tabu(string escolhas, int fitness)
        {
            atual = escolhas;
            melhorSol = escolhas;
            melhorFitness = fitness;
            ListaTabu.Add(escolhas);
        }

        public void GerarVizinhanca(int increaseMut)
        {
            int mutacoes = increaseMut + 1;
            for (int j = 0; j < Vizinhos.Length; j++)
            {
                string[] vizinho = atual.Split(',');
                for (int i = 0; i < mutacoes; i++)
                {
                    int andar = Utilities.rnd.Next(Program.Constants.QuantFloor);
                    int item = Utilities.rnd.Next(3);
                    int valor = item == 0
                        ? Utilities.rnd.Next(Program.Constants.QuantOptions)
                        : Utilities.rnd.Next(Utilities.teto(andar * (item == 1 ? 7 : 4), 100));
                    vizinho[andar * 3 + item] = valor.ToString();
                }
                Vizinhos[j] = new Populacao(String.Join(",", vizinho));
                Vizinhos[j].definirEscolhas();
            }
        }

        public void AvaliarVizinhanca(AG ag)
        {
            List<List<string>> listaVizinhos = Utilities.ordenarListIndex(ag.avaliacao(ref Vizinhos), 1);

            // Melhor vizinho nao-tabu (ou tabu com aspiracao: melhor que o melhor ja conhecido)
            int idxMovido = -1;
            for (int i = 0; i < listaVizinhos[1].Count; i++)
            {
                int idx = int.Parse(listaVizinhos[1][i]);
                Populacao vizinho = Vizinhos[idx];
                bool tabu = ListaTabu.Contains(vizinho.escolhas);
                bool aspira = vizinho.fitnessSum > melhorFitness;
                if (!tabu || aspira)
                {
                    idxMovido = idx;
                    break;
                }
            }

            if (idxMovido >= 0)
            {
                ListaTabu.Add(Vizinhos[idxMovido].escolhas);
                if (ListaTabu.Count > Program.Constants.QuantFilhos)
                    ListaTabu.RemoveAt(0);

                atual = Vizinhos[idxMovido].escolhas;

                if (Vizinhos[idxMovido].fitnessSum > melhorFitness)
                {
                    melhorSol = atual;
                    melhorFitness = Vizinhos[idxMovido].fitnessSum;
                    Console.WriteLine(melhorFitness);
                    countToBTMax = 0;
                }
            }

            countToBTMax++;
        }

        public Populacao[] PopulacaoFinal(AG ag)
        {
            // elite[0] = melhor solucao do Tabu, elite[1] = solucao corrente
            Populacao[] elite = new Populacao[2];
            elite[0] = new Populacao(melhorSol);
            elite[1] = new Populacao(atual);

            ag.avaliacao(ref elite);

            return elite;
        }
    }
}
