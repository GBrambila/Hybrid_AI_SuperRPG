using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SuperRPG__CSharp_
{
    class AG
    {
        List<int> paisInd;
        readonly Game cenarioMedio, cenarioFacil, cenarioDificil;

        public AG(Game cenarioMedio, Game cenarioFacil, Game cenarioDificil)
        {
            paisInd = new List<int>();
            this.cenarioMedio = cenarioMedio;
            this.cenarioFacil = cenarioFacil;
            this.cenarioDificil = cenarioDificil;
        }
        public void popular(ref Populacao[] populacao)
        {
            for (int i = 0; i < populacao.Length; i++)
            {
                populacao[i] = new Populacao();
            }
        }

        // Semeia parte da populacao com politicas prontas. Com o gene de intencao, "comprar tudo o que der
        // + pots/cristais no maximo" e uma ficha valida: o shop resolve o que cada andar consegue pagar.
        // Isso coloca desde a geracao 0 planos de ataque/defesa maximos + HP alto, que a mutacao sozinha
        // levaria muitas geracoes para montar.
        public void semear(ref Populacao[] populacao)
        {
            int escolhas = Program.Constants.QuantOptions;
            string[] politicas = new string[escolhas * 3];
            for (int escolha = 0; escolha < escolhas; escolha++)
            {
                politicas[escolha * 3] = Politica(escolha, 100, 100);
                politicas[escolha * 3 + 1] = Politica(escolha, 100, 0);
                politicas[escolha * 3 + 2] = Politica(escolha, 0, 100);
            }

            int quant = (int)(populacao.Length * Program.Constants.PercentualSemeadura);
            for (int i = 0; i < quant; i++)
            {
                Populacao semente = new Populacao(politicas[i % politicas.Length]);
                semente.definirEscolhas();
                populacao[i] = semente;
            }
        }

        static string Politica(int escolha, int pots, int cristais)
        {
            StringBuilder texto = new StringBuilder();
            for (int f = 0; f < Program.Constants.QuantFloor; f++)
            {
                texto.Append(escolha).Append(',');
                texto.Append(Math.Min(pots, Utilities.teto(f * 7, 100))).Append(',');
                texto.Append(Math.Min(cristais, Utilities.teto(f * 4, 100))).Append(',');
            }
            return texto.ToString().TrimEnd(',');
        }

        // Nota de treino = media ponderada dos tres cenarios de monstros (medio, facil, dificil).
        // O cenario medio e o que repara os genes; os outros rodam em copias.
        public List<int> avaliacao(ref Populacao[] populacao)
        {
            List<int> fitness = new List<int>(populacao.Length);
            for (int i = 0; i < populacao.Length; i++)
            {
                Populacao cromo = populacao[i];
                int notaMedio = Avaliar(cromo, cenarioMedio);

                Populacao emFacil = new Populacao(cromo.escolhas);
                int notaFacil = Avaliar(emFacil, cenarioFacil);

                Populacao emDificil = new Populacao(cromo.escolhas);
                int notaDificil = Avaliar(emDificil, cenarioDificil);

                cromo.alcancadoFacil = emFacil.alcancado;
                cromo.alcancadoDificil = emDificil.alcancado;
                cromo.fitnessSum = (notaMedio * Program.Constants.PesoMedio
                                  + notaFacil * Program.Constants.PesoFacil
                                  + notaDificil * Program.Constants.PesoDificil) / 100;
                fitness.Add(cromo.fitnessSum);
            }
            return fitness;
        }

        // Roda um cromossomo em um cenario: aplica as compras andar por andar, repara os genes com o que
        // de fato aconteceu e devolve o fitness daquele cenario.
        public static int Avaliar(Populacao cromo, Game cenario)
        {
            Atributos player = new Atributos();
            cenario.ReiniciarAlcance();

            for (int f = 0; f < Program.Constants.QuantFloor; f++)
            {
                int[] compra = new int[3] { int.Parse(cromo.gene[f * 3]), int.Parse(cromo.gene[f * 3 + 1]), int.Parse(cromo.gene[f * 3 + 2]) };
                cenario.Shop(f, ref compra, player);  //Execucao da compra e do turno (batalhas)
                // A escolha de equipamento NAO e reescrita: se a compra nao coube no ouro daquele andar, o gene
                // guarda a intencao e a busca pode evoluir o gasto dos andares anteriores ate ela se pagar.
                // Pots/cristais continuam limitados ao que da para comprar (sao quantidades).
                cromo.gene[f * 3 + 1] = compra[1].ToString();
                cromo.gene[f * 3 + 2] = compra[2].ToString();
            }

            cromo.alcancado = cenario.alcancou;
            cromo.fitness = player.fitness;
            cromo.mortes = player.morreu;
            cromo.fitnessSum = player.fitness.Sum();
            cromo.definirEscolhas();
            return cromo.fitnessSum;
        }

        public void selecao(ref Populacao[] populacao, Output saida, List<int> fitness)
        {
            Populacao cromo1, cromo2;

            paisInd.Clear();
            int winner, index1, index2;
            do
            {
                index1 = Utilities.rnd.Next(populacao.Length);
                do index2 = Utilities.rnd.Next(populacao.Length);
                while (index1 == index2);
                cromo1 = populacao[index1];
                cromo2 = populacao[index2];
                winner = Utilities.rnd.Next(2); //Caso de empate, esse rnd vai decidir
                winner = cromo1.fitnessSum > cromo2.fitnessSum ? index1 : cromo2.fitnessSum > cromo1.fitnessSum ? index2 : winner == 0 ? index1 : index2;
                if (paisInd.Count == 0) paisInd.Add(winner);
                else if (!paisInd.Exists(x => x == winner)) paisInd.Add(winner);
            } while (paisInd.Count < Program.Constants.QuantFilhos);
        }

        public void classificacao(ref Populacao[] populacao, Output saida, List<int> fitness)
        {
            int S, P;
            int chosenOne = 0;
            paisInd.Clear();
            List<List<string>> classificacao = new List<List<string>>();
            classificacao = Utilities.ordenarListIndex(fitness);
            S = classificacao[1].Sum(x => int.Parse(x) + 1);
            do
            {
                P = Utilities.rnd.Next(S);
                for (int i = 0; S >= P; i++)
                {
                    P += i + 1;
                    if (S < P)
                    {
                        chosenOne = int.Parse(classificacao[1][i - 1]);
                    }
                }
                if (paisInd.Count == 0) paisInd.Add(chosenOne);
                else if (!paisInd.Exists(x => x == chosenOne)) paisInd.Add(chosenOne);
            } while (paisInd.Count < Program.Constants.QuantFilhos);
        }

        public void recombinacao(ref Populacao[] populacao, ref Populacao[] filho)
        {
            int particao, particao2;
            for (int j = 0; j < filho.Length; j += 2)
            {

                particao = Utilities.rnd.Next(1, Program.Constants.QuantFloor - 2) * 3;
                particao2 = Utilities.rnd.Next(particao / 3, Program.Constants.QuantFloor - 1) * 3;
                for (int i = 0; i < Program.Constants.QuantFloor * 3; i++)
                {
                    if (i < particao)
                    {
                        filho[j].gene[i] = populacao[paisInd[j]].gene[i];
                        filho[j + 1].gene[i] = populacao[paisInd[j + 1]].gene[i];
                    }
                    else if (i < particao2)
                    {
                        filho[j].gene[i] = populacao[paisInd[j + 1]].gene[i];
                        filho[j + 1].gene[i] = populacao[paisInd[j]].gene[i];
                    }
                    else
                    {
                        filho[j].gene[i] = populacao[paisInd[j]].gene[i];
                        filho[j + 1].gene[i] = populacao[paisInd[j + 1]].gene[i];
                    }
                }
                mutacao(ref filho[j]);
                mutacao(ref filho[j + 1]);
            }
        }
        void mutacao(ref Populacao filho)
        {
            for (int i = 0; i < Program.Constants.QuantFloor*3; i++)
            {
                if (Program.Constants.TaxaMutacao > Utilities.rnd.NextDouble())
                    mutarGene(ref filho.gene, i);
            }
        }

        // Limite de pots/pendants de um andar: cresce com a profundidade (mesma regra da populacao inicial).
        static int LimiteConsumivel(int gene)
        {
            return Utilities.teto((gene / 3) * (gene % 3 == 1 ? 7 : 4), 100);
        }

        void mutarGene(ref string[] gene, int i)
        {
            if (i % 3 == 0)
            {
                gene[i] = Utilities.rnd.Next(Program.Constants.QuantOptions).ToString(); //Escolha de armas e escudos vai ate 3
                return;
            }

            // O limite nao pode depender do valor atual: se o gene vale 0, rnd.Next(0) o deixaria travado em 0 para sempre.
            int limite = LimiteConsumivel(i);
            int atual = int.Parse(gene[i]);
            int novo;
            if (Program.Constants.TaxaMutacaoSalto > Utilities.rnd.NextDouble())
                novo = Utilities.rnd.Next(limite + 1); //salto: explora o intervalo todo do andar
            else
            {
                int passo = Math.Max(1, limite / 10);
                novo = atual + Utilities.rnd.Next(-passo, passo + 1); //passo local: ajuste fino
            }
            gene[i] = Utilities.clamp(novo, 0, limite).ToString();
        }

        public void sobrevivem(ref Populacao[] populacao, Populacao[] filho, Output saida, int geracao, ref List<int> fitness)
        {
            int decisao;
            bool repetido = false;
            int menor = fitness.IndexOf(fitness.Min());
            int fitMin = fitness.Min();
            int filhoFit;
            for (int i = 0; i < filho.Length; i++)
            {
                filhoFit = filho[i].fitnessSum;
                decisao = Utilities.rnd.Next(2);
                if (fitMin < filhoFit || fitMin == filhoFit && decisao == 1)
                {
                    for (int j = 0; j < populacao.Length; j++)
                    {
                        if (populacao[j].escolhas == filho[i].escolhas)
                        {
                            repetido = true;
                            break;
                        }

                    }
                    if (repetido != true)
                    {
                        populacao[menor] = filho[i];
                        fitness[menor] = filho[i].fitnessSum;
                        menor = fitness.IndexOf(fitness.Min());
                        fitMin = fitness.Min();

                    }
                    else
                    {
                        repetido = false;
                    }
                }

            }
            /* for (int j = 0; j < Program.Constants.TamanhoPopulacao; j++)
             {
                 Console.WriteLine(pop[i].escolhas + " " + pop[i].fitness + " " + pop[i].vitorias);
             }*/
            saida.outputs(fitness);
            int idxBest = fitness.IndexOf(fitness.Max());
            populacao[idxBest].fitness.ForEach(i => Console.Write("\t{0}", i));
            //Console.Write("    \t" + populacao[fitnessOfAll.IndexOf(fitnessOfAll.Max())].escolhas);
            int floorsCleared = populacao[idxBest].fitness[2] / 3000; // 3 monstros * 1000 cada
            Console.Write($"\tAndar:{floorsCleared}");
        }

        public void catastrofe(ref Populacao[] populacao, ref List<int> fitnessOfAll)
        {
            // Catastrofe = chacoalhar a busca, nao recomecar do zero: preserva a elite e substitui
            // apenas os piores por variantes mutadas da elite (mais alguns imigrantes aleatorios).
            List<int> piores = Utilities.ordenarListIndex(fitnessOfAll)[1].ConvertAll(x => int.Parse(x));
            int quantElite = Math.Max(1, (int)(populacao.Length * Program.Constants.PercentualElite));
            int quantSubstituir = Math.Min((int)(populacao.Length * Program.Constants.PercentualCatastrofe),
                                           populacao.Length - quantElite);
            if (quantSubstituir <= 0)
                return;

            int quantImigrantes = (int)(quantSubstituir * Program.Constants.PercentualImigrantes);
            Populacao[] novosMembros = new Populacao[quantSubstituir];
            for (int i = 0; i < quantSubstituir; i++)
            {
                if (i < quantImigrantes)
                    novosMembros[i] = new Populacao();
                else
                {
                    int elite = populacao.Length - 1 - Utilities.rnd.Next(quantElite); // fim da lista = melhores
                    novosMembros[i] = variar(populacao[piores[elite]]);
                }
            }

            avaliacao(ref novosMembros);

            for (int i = 0; i < quantSubstituir; i++)
            {
                populacao[piores[i]] = novosMembros[i];
                fitnessOfAll[piores[i]] = novosMembros[i].fitnessSum;
            }
        }

        Populacao variar(Populacao pai)
        {
            Populacao variante = new Populacao(pai.escolhas ?? string.Empty);
            for (int i = 0; i < Program.Constants.MutacoesCatastrofe; i++)
                mutarGene(ref variante.gene, Utilities.rnd.Next(Program.Constants.QuantFloor * 3));
            return variante;
        }
    }
}
