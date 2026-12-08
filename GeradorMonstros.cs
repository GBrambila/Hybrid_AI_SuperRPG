namespace SuperRPG__CSharp_
{
    // Do andar 14 em diante o jogo original nao muda mais a regra: cada andar tem 3 monstros
    // abstratos gerados por formula, entao o treino pode ter quantos andares quiser.
    static class GeradorMonstros
    {
        public const int UltimoAndarFixo = 13;                     // andares 0..13 vem do Monstros.json
        public const int MinimoLinhas = (UltimoAndarFixo + 1) * 3; // 42

        // setAbstract(10 + (andar-14)*12, 0, ceil(500/(andar-13)), 30 + (andar-13)*3)
        public static Monstro Abstrato(int andar)
        {
            int nivel = andar - UltimoAndarFixo;   // andar 14 -> 1
            int ouro = (500 + nivel - 1) / nivel;  // teto(500 / nivel)
            return new Monstro(10 + (andar - 14) * 12, 0, 30 + nivel * 3, ouro);
        }

        public static int QuantidadeGerada(int andares, int linhasJson)
        {
            int total = andares * 3;
            int doJson = linhasJson < total ? linhasJson : total;
            return total - doJson;
        }
    }
}
