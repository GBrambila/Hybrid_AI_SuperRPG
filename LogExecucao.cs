using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

namespace SuperRPG__CSharp_
{
    /// <summary>Grava em uma pasta propria os logs de uma execucao: configuracao, evolucao do treino e candidatos finais.</summary>
    class LogExecucao : IDisposable
    {
        static readonly CultureInfo Cultura = CultureInfo.InvariantCulture;
        static readonly Encoding Codificacao = new UTF8Encoding(true);

        readonly string arquivoTreino;
        readonly string arquivoCandidatos;
        readonly TextWriter consoleOriginal;
        StreamWriter arquivoConsole;

        public string Pasta { get; private set; }

        public LogExecucao(string pastaBase = "logs")
        {
            Pasta = CriarPasta(AppDomain.CurrentDomain.BaseDirectory, pastaBase);

            arquivoTreino = Path.Combine(Pasta, "treino.csv");
            arquivoCandidatos = Path.Combine(Pasta, "candidatos_finais.csv");

            File.WriteAllText(arquivoTreino,
                "tempo_s;geracao;ciclos_tabu_sem_melhora;melhor_antes_tabu;melhor_tabu;melhor_global;" +
                "media_populacao;cromos_com_melhor;andar_melhor;alcancou" + Environment.NewLine,
                Codificacao);

            consoleOriginal = Console.Out;
        }

        static string CriarPasta(string raiz, string pastaBase)
        {
            string raizLogs = Path.Combine(raiz, pastaBase);
            string nome = "execucao_" + DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string pasta = Path.Combine(raizLogs, nome);
            for (int i = 2; Directory.Exists(pasta); i++)
                pasta = Path.Combine(raizLogs, nome + "_" + i);

            Directory.CreateDirectory(pasta);
            return pasta;
        }

        /// <summary>Passa a gravar tudo o que vai para o console em execucao.txt.</summary>
        public void IniciarCapturaConsole()
        {
            arquivoConsole = new StreamWriter(Path.Combine(Pasta, "execucao.txt"), false, Codificacao) { AutoFlush = true };
            Console.SetOut(new EscritorDuplo(consoleOriginal, arquivoConsole));
        }

        /// <summary>Grava os valores de Program.Constants e informacoes extras do treino.</summary>
        public void RegistrarConfiguracao(params KeyValuePair<string, string>[] extras)
        {
            StringBuilder texto = new StringBuilder();
            texto.AppendLine("# Configuracao do treino");
            texto.AppendLine("data_hora = " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            foreach (FieldInfo campo in typeof(Program.Constants).GetFields(BindingFlags.Public | BindingFlags.Static))
                texto.AppendLine(campo.Name + " = " + Convert.ToString(campo.GetValue(null), Cultura));
            foreach (KeyValuePair<string, string> extra in extras)
                texto.AppendLine(extra.Key + " = " + extra.Value);
            texto.AppendLine("pasta_logs = " + Pasta);

            File.WriteAllText(Path.Combine(Pasta, "config.txt"), texto.ToString(), Codificacao);
        }

        /// <summary>Acrescenta uma linha em treino.csv com a situacao da populacao logo apos um ciclo do Tabu.</summary>
        public void RegistrarTabu(int geracao, int ciclosSemMelhora, int melhorAntesTabu, int melhorTabu,
                                  Populacao[] populacao, List<int> fitness)
        {
            int melhorGlobal = fitness.Max();
            Populacao melhorCromo = populacao[fitness.IndexOf(melhorGlobal)];

            string linha = string.Join(";", new[]
            {
                Utilities.tempo().ToString("F2", Cultura),
                geracao.ToString(Cultura),
                ciclosSemMelhora.ToString(Cultura),
                melhorAntesTabu.ToString(Cultura),
                melhorTabu.ToString(Cultura),
                melhorGlobal.ToString(Cultura),
                fitness.Average().ToString("F2", Cultura),
                fitness.Count(f => f == melhorGlobal).ToString(Cultura),
                AndarAlcancado(melhorCromo).ToString(Cultura),
                melhorCromo.alcancado ? "sim" : "nao"
            });

            File.AppendAllText(arquivoTreino, linha + Environment.NewLine, Codificacao);
        }

        public static List<Populacao> MelhoresCandidatos(Populacao[] populacao, List<int> fitness)
        {
            int melhor = fitness.Max();
            return Enumerable.Range(0, fitness.Count)
                .Where(i => fitness[i] == melhor)
                .Select(i => populacao[i])
                .GroupBy(p => p.escolhas)
                .Select(grupo => grupo.First())
                .ToList();
        }

        /// <summary>Grava todos os cromossomos empatados na maior pontuacao final.</summary>
        public void RegistrarFinal(Populacao[] populacao, List<int> fitness)
        {
            int melhor = fitness.Max();
            List<Populacao> candidatos = MelhoresCandidatos(populacao, fitness);

            StringBuilder texto = new StringBuilder();
            texto.AppendLine("pontuacao;pontuacao_medio;andar;mortes;dano_causado;dano_sofrido;monstros_mortos;penalidade_mortes;ouro_gasto;alcancou;escolhas");
            foreach (Populacao candidato in candidatos)
            {
                List<int> partes = candidato.fitness;
                texto.AppendLine(string.Join(";", new[]
                {
                    candidato.fitnessSum.ToString(Cultura),
                    partes.Sum().ToString(Cultura),
                    AndarAlcancado(candidato).ToString(Cultura),
                    candidato.mortes.ToString(Cultura),
                    partes[0].ToString(Cultura),
                    partes[1].ToString(Cultura),
                    partes[2].ToString(Cultura),
                    partes[3].ToString(Cultura),
                    partes[4].ToString(Cultura),
                    candidato.alcancado ? "sim" : "nao",
                    candidato.escolhas
                }));
            }

            File.WriteAllText(arquivoCandidatos, texto.ToString(), Codificacao);

            Console.WriteLine($"\nMelhor pontuacao final: {melhor} | candidatos com a mesma pontuacao: {candidatos.Count}");
        }

        /// <summary>Grava a avaliacao dos melhores planos nas configuracoes de monstros facil/dificil/medio.</summary>
        public void RegistrarCenarios(List<AvaliacaoCenarios.Resultado> resultados)
        {
            StringBuilder resumo = new StringBuilder();
            resumo.AppendLine("cenario;candidatos;melhor;pior;media;andar_melhor;mortes_melhor;limpou");
            StringBuilder detalhe = new StringBuilder();
            detalhe.AppendLine("cenario;indice;pontuacao;andar;monstros_mortos;mortes;dano_sofrido;ouro_gasto;alcancou;escolhas");

            foreach (AvaliacaoCenarios.Resultado r in resultados)
            {
                resumo.AppendLine(string.Join(";", new[]
                {
                    r.Cenario,
                    r.Candidatos.ToString(Cultura),
                    r.Melhor.ToString(Cultura),
                    r.Pior.ToString(Cultura),
                    r.Media.ToString("F1", Cultura),
                    r.AndarMelhor.ToString(Cultura),
                    r.MortesMelhor.ToString(Cultura),
                    r.Limparam.ToString(Cultura)
                }));

                for (int i = 0; i < r.Linhas.Count; i++)
                {
                    AvaliacaoCenarios.Linha l = r.Linhas[i];
                    detalhe.AppendLine(string.Join(";", new[]
                    {
                        r.Cenario,
                        i.ToString(Cultura),
                        l.Pontuacao.ToString(Cultura),
                        l.Andar.ToString(Cultura),
                        l.Mortos.ToString(Cultura),
                        l.Mortes.ToString(Cultura),
                        l.DanoSofrido.ToString(Cultura),
                        l.OuroGasto.ToString(Cultura),
                        l.Alcancou ? "sim" : "nao",
                        l.Escolhas
                    }));
                }
            }

            File.WriteAllText(Path.Combine(Pasta, "cenarios.csv"), resumo.ToString(), Codificacao);
            File.WriteAllText(Path.Combine(Pasta, "cenarios_candidatos.csv"), detalhe.ToString(), Codificacao);

            Console.WriteLine("\n\n=== Melhores planos por cenario de monstros ===");
            Console.WriteLine("cenario    cands     melhor       pior      media  andar  mortes  limpou");
            foreach (AvaliacaoCenarios.Resultado r in resultados)
                Console.WriteLine($"{r.Cenario,-8} {r.Candidatos,6} {r.Melhor,10} {r.Pior,10} " +
                                  $"{r.Media.ToString("F1", Cultura),10} {r.AndarMelhor,6} {r.MortesMelhor,7} {r.Limparam,7}");
        }

        // fitness[2] conta 1000 por monstro derrotado (3 por andar)
        static int AndarAlcancado(Populacao cromo)
        {
            return cromo.fitness[2] / 3000;
        }

        public void Dispose()
        {
            Console.SetOut(consoleOriginal);
            if (arquivoConsole != null)
            {
                arquivoConsole.Dispose();
                arquivoConsole = null;
            }
        }

        class EscritorDuplo : TextWriter
        {
            readonly TextWriter primeiro;
            readonly TextWriter segundo;

            public EscritorDuplo(TextWriter primeiro, TextWriter segundo)
            {
                this.primeiro = primeiro;
                this.segundo = segundo;
            }

            public override Encoding Encoding
            {
                get { return primeiro.Encoding; }
            }

            public override void Write(char value)
            {
                primeiro.Write(value);
                segundo.Write(value);
            }

            public override void Write(string value)
            {
                primeiro.Write(value);
                segundo.Write(value);
            }

            public override void WriteLine(string value)
            {
                primeiro.WriteLine(value);
                segundo.WriteLine(value);
            }

            public override void WriteLine()
            {
                primeiro.WriteLine();
                segundo.WriteLine();
            }

            public override void Flush()
            {
                primeiro.Flush();
                segundo.Flush();
            }
        }
    }
}
