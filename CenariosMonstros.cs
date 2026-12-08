using System.Collections.Generic;

namespace SuperRPG__CSharp_
{
    enum Cenario
    {
        Facil,
        Medio,
        Dificil
    }

    // Configuracoes de monstros para testar os melhores planos no fim do treino.
    // Medio = Monstros.json (media das faixas do original). Facil/Dificil = extremos das mesmas faixas:
    // Facil usa o menor ataque/hp e o maior ouro; Dificil usa o maior ataque/hp e o menor ouro. Onde o
    // original sorteia o tipo do monstro, Facil/Dificil usam o tipo mais fraco/mais forte (o bau de 1%
    // nao entra em nenhum cenario). Do andar 14 em diante a formula do original nao tem sorteio.
    static class CenariosMonstros
    {
        struct Fixo
        {
            public readonly int Atk, Def, Hp, Ouro;

            public Fixo(int atk, int def, int hp, int ouro)
            {
                Atk = atk;
                Def = def;
                Hp = hp;
                Ouro = ouro;
            }
        }

        static Fixo F(int atk, int def, int hp, int ouro)
        {
            return new Fixo(atk, def, hp, ouro);
        }

        // Mesma sequencia de monstros do cenario medio; muda apenas o sorteio de cada faixa do original:
        // Facil = menor ataque/hp e maior ouro, Dificil = maior ataque/hp e menor ouro. Assim o cenario
        // facil e sempre <= medio <= dificil, sem trocar o tipo dos monstros (que mudaria o ouro dos andares).
        // Blob 1-3/5-8, FerociousBlob 2-4/7-10, Spider 100-200, Dragon 28-32/7-9/45-55, Corpse 0-300.
        static readonly Fixo[][] Facil =
        {
            new[] { F(1,0,3,8), F(1,0,3,8), F(1,0,3,8) },                                  // 0
            new[] { F(1,0,3,8), F(2,0,2,10), F(2,0,2,10) },                                // 1
            new[] { F(2,0,2,10), F(4,1,5,15), F(4,1,5,15) },                               // 2
            new[] { F(5,3,5,20), F(5,3,5,20), F(4,1,5,15) },                               // 3
            new[] { F(5,3,5,20), F(6,1,7,25), F(6,1,7,25) },                               // 4
            new[] { F(6,1,7,25), F(8,1,10,40), F(8,1,10,40) },                             // 5
            new[] { F(8,1,10,40), F(8,1,10,40), F(8,1,10,40) },                            // 6
            new[] { F(9,2,15,9), F(9,2,15,9), F(10,5,25,200) },                            // 7
            new[] { F(10,2,30,8), F(10,2,30,8), F(10,2,30,8) },                            // 8
            new[] { F(10,5,25,200), F(9,2,15,9), F(10,5,25,200) },                         // 9
            new[] { F(20,3,10,120), F(12,6,30,120), F(14,4,20,120) },                      // 10
            new[] { F(10,5,25,200), F(10,5,25,200), F(10,5,25,200) },                      // 11
            new[] { F(0,0,10,140), F(0,0,10,140), F(99,0,12,0) },                          // 12
            new[] { F(0,0,0,300), F(0,0,0,300), F(28,7,45,1000) },                         // 13
        };

        static readonly Fixo[][] Dificil =
        {
            new[] { F(3,0,3,5), F(3,0,3,5), F(3,0,3,5) },                                  // 0
            new[] { F(3,0,3,5), F(4,0,2,7), F(4,0,2,7) },                                  // 1
            new[] { F(4,0,2,7), F(4,1,5,15), F(4,1,5,15) },                                // 2
            new[] { F(5,3,5,20), F(5,3,5,20), F(4,1,5,15) },                               // 3
            new[] { F(5,3,5,20), F(6,1,7,25), F(6,1,7,25) },                               // 4
            new[] { F(6,1,7,25), F(8,1,10,40), F(8,1,10,40) },                             // 5
            new[] { F(8,1,10,40), F(8,1,10,40), F(8,1,10,40) },                            // 6
            new[] { F(9,2,15,9), F(9,2,15,9), F(10,5,25,100) },                            // 7
            new[] { F(10,2,30,8), F(10,2,30,8), F(10,2,30,8) },                            // 8
            new[] { F(10,5,25,100), F(9,2,15,9), F(10,5,25,100) },                         // 9
            new[] { F(20,3,10,120), F(12,6,30,120), F(14,4,20,120) },                      // 10
            new[] { F(10,5,25,100), F(10,5,25,100), F(10,5,25,100) },                      // 11
            new[] { F(0,0,10,140), F(0,0,10,140), F(99,0,12,0) },                          // 12
            new[] { F(0,0,0,0), F(0,0,0,0), F(32,9,55,1000) },                             // 13
        };

        public static string Nome(Cenario cenario)
        {
            if (cenario == Cenario.Facil)
                return "facil";
            if (cenario == Cenario.Dificil)
                return "dificil";
            return "medio";
        }

        public static void Preencher(Monstro[] destino, Cenario cenario, int andares, List<Dictionary<string, int>> linhasJson)
        {
            for (int andar = 0; andar < andares; andar++)
            {
                for (int slot = 0; slot < 3; slot++)
                {
                    int i = andar * 3 + slot;
                    if (cenario == Cenario.Medio)
                    {
                        if (i < linhasJson.Count)
                        {
                            Dictionary<string, int> row = linhasJson[i];
                            destino[i] = new Monstro(row.ContainsKey("1") ? row["1"] : 0,
                                                     row.ContainsKey("0") ? row["0"] : 0,
                                                     row.ContainsKey("3") ? row["3"] : 0,
                                                     row.ContainsKey("7") ? row["7"] : 0);
                        }
                        else
                            destino[i] = GeradorMonstros.Abstrato(andar);
                    }
                    else if (andar <= GeradorMonstros.UltimoAndarFixo)
                    {
                        Fixo fixo = (cenario == Cenario.Facil ? Facil : Dificil)[andar][slot];
                        destino[i] = new Monstro(fixo.Atk, fixo.Def, fixo.Hp, fixo.Ouro);
                    }
                    else
                        destino[i] = GeradorMonstros.Abstrato(andar);
                }
            }
        }
    }
}
