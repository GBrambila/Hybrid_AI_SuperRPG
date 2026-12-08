using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SuperRPG__CSharp_
{
    class Game
    {
        public Monstro[] monstro;
        Atributos playerFloor;
        public bool alcancou = false;
        int derrotadosTotal = 0;
        public int[] weapon = new int[] { 2, 3, 4, 5, 6, 7, 8, 8, 10, 10, 12, 12, 14, 14, 16, 16, 18, 20, 20, 20, 30,30,30,30,30,30,30,30 };
        public int[] pW = new int[] { 10, 15, 20, 30, 40, 50, 100, 100, 180, 180, 250, 250, 400, 400, 600, 600, 1000, 1500, 1500, 1500, 2000, 2000, 2000, 2000, 2000, 2000, 2000, 2000, 2000 };
        public int[] shield = new int[] { 1, 2, 3, 4, 5, 6, 6, 8, 8, 10, 10, 12, 12, 14, 14, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16 };
        public int[] pS = new int[] { 10, 15, 20, 30, 40, 50, 50, 100, 100, 180, 180, 250, 250, 400, 400, 600, 600, 600, 600, 600, 600, 600, 600, 600, 600, 600, 600, 600, 600 };
        public int[] pot = new int[] { 8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 50, 50, 50, 50, 50, 50, 50, 50, 50, 50, 50, 50, 50, 50, 50 };
        public int[] pP = new int[] { 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 25, 25, 25, 25, 25, 25, 25, 25, 25, 25, 25, 25, 25 };
        public int[] crystal = new int[] { 0, 0, 0, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 20, 20, 20, 20, 20, 20, 20, 20, 20, 20, 20, 20, 20, 20 };
        public int[] pC = new int[] { 0, 0, 0, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 100, 100, 100, 100, 100, 100, 100, 100, 100, 100, 100, 100, 100, 100 };
        
        //"Começa do", "quant de creat","quant de creat"
        // "Slime", "ASlimes", "Demons", "ADemons","Skelectons","ASkelectons","Spider Swarms"

        public Game(int rows)
        {
            monstro = new Monstro[rows];
        }

        // As tabelas de preco param no andar 20 (arma), 16 (escudo) e 14 (pocoes/cristais) e dai em
        // diante repetem o mesmo valor, entao o ultimo indice vale para qualquer andar.
        static int Idx(int floor, int[] tabela)
        {
            return floor < tabela.Length ? floor : tabela.Length - 1;
        }

        int DanoArma(int floor) { return weapon[Idx(floor, weapon)]; }
        int PrecoArma(int floor) { return pW[Idx(floor, pW)]; }
        int DefesaEscudo(int floor) { return shield[Idx(floor, shield)]; }
        int PrecoEscudo(int floor) { return pS[Idx(floor, pS)]; }
        int CuraPot(int floor) { return pot[Idx(floor, pot)]; }
        int PrecoPot(int floor) { return pP[Idx(floor, pP)]; }
        int BonusCristal(int floor) { return crystal[Idx(floor, crystal)]; }
        int PrecoCristal(int floor) { return pC[Idx(floor, pC)]; }

        // Limpa o sinal de sucesso para uma nova leva de avaliações
        public void ReiniciarAlcance()
        {
            alcancou = false;
            derrotadosTotal = 0;
        }
        public void Shop(int floor, ref int[] compra, Atributos player)
        {
            playerFloor = player;
            int coins = playerFloor.coins;

            // Compra invalida (item ja possuido ou ouro insuficiente) virou "nao comprar" em vez de sortear
            // de novo: assim o gene executado e sempre o mesmo e a avaliacao fica deterministica.
            compra[0] = ResolverCompraEquipamento(floor, compra[0]);
            if (compra[0] == 1 || compra[0] == 3)
            {
                playerFloor.coins -= PrecoArma(floor);
                playerFloor.ataque = DanoArma(floor);
            }
            if (compra[0] == 2 || compra[0] == 3)
            {
                playerFloor.coins -= PrecoEscudo(floor);
                playerFloor.defesa = DefesaEscudo(floor);
            }

            if (compra[1] > potsPossiveis(floor))
                compra[1] = potsPossiveis(floor);
            for (int j = 0; j < compra[1]; j++)
            {
                comprarPot(floor);
            }
            if (compra[2] > crystalsPossiveis(floor))
                compra[2] = crystalsPossiveis(floor);
            for (int k = 0; k < compra[2]; k++)
            {
                comprarCrystal(floor);
            }
            playerFloor.fitness[4] -= (coins - playerFloor.coins) / 5;

            Turn(floor);
        }

        // Retorna o que da para comprar de fato: o pedido inteiro, so a arma, so o escudo ou nada.
        int ResolverCompraEquipamento(int floor, int escolha)
        {
            bool querArma = escolha == 1 || escolha == 3;
            bool querEscudo = escolha == 2 || escolha == 3;
            int danoArma = DanoArma(floor), precoArma = PrecoArma(floor);
            int defEscudo = DefesaEscudo(floor), precoEscudo = PrecoEscudo(floor);
            bool armaPossivel = querArma && playerFloor.ataque < danoArma && playerFloor.coins >= precoArma;
            bool escudoPossivel = querEscudo && playerFloor.defesa < defEscudo && playerFloor.coins >= precoEscudo;

            if (escolha == 3 && armaPossivel && escudoPossivel && playerFloor.coins >= precoArma + precoEscudo)
                return 3;
            if (armaPossivel)
                return 1;
            if (escudoPossivel)
                return 2;
            return 0;
        }

        public void Turn(int floor)
        {
            for (int ordinal = 0; ordinal < 3 && playerFloor.morreu < Program.Constants.MaxMortes; ordinal++)
            {
                int indMonstro = floor * 3+ordinal;
                monstro[indMonstro].definirStatus(playerFloor);
                playerFloor.definirDano(monstro[indMonstro]);

                while (monstro[indMonstro].hpatual > 0)
                {
                    if (playerFloor.dano > 0)
                    {
                        playerFloor.fitness[0] += playerFloor.dano;
                        monstro[indMonstro].hpatual -= playerFloor.dano;
                    }
                    if (monstro[indMonstro].hpatual > 0 && monstro[indMonstro].dano > 0)
                    {
                        playerFloor.fitness[1] -= monstro[indMonstro].dano;
                        playerFloor.hpatual -= monstro[indMonstro].dano;

                    }
                    if (playerFloor.hpatual <= 0 || playerFloor.dano <= 0)
                    {
                        playerFloor.hpatual = playerFloor.hp;
                        playerFloor.morreu++;
                        // Morrer cedo custa caro: a penalidade cresce com os andares que ainda faltam (com teto),
                        // refletindo o fato de a 3a morte truncar a simulacao.
                        int andaresRestantes = Math.Min(Program.Constants.QuantFloor - floor, Program.Constants.MaxAndaresPenalidade);
                        playerFloor.fitness[3] -= Program.Constants.PenalidadeMorte * andaresRestantes;
                        if (playerFloor.dano <= 0)
                        {
                            break;
                        }
                    }
                }

                if (monstro[indMonstro].hpatual <= 0)
                {
                    derrotadosTotal++;
                    // Como no original, as moedas do monstro só entram quando ele morre.
                    playerFloor.coins += monstro[indMonstro].drop;
                    playerFloor.fitness[2] += 1000;
                }
                
            }

            // Sucesso = derrotou todos os monstros do jogo (pular monstro nao conta)
            if (floor == Program.Constants.UltimoAndar && derrotadosTotal == Program.Constants.QuantFloor * 3)
                alcancou = true;
        }

        public int potsPossiveis(int floor)
        {
            int cura = CuraPot(floor);
            int hpFaltante = playerFloor.hp - playerFloor.hpatual;
            int quantPot = hpFaltante / cura;

            quantPot += Utilities.checarResto(hpFaltante, cura);

            int quantPotByPrice = playerFloor.coins / PrecoPot(floor);

            if (quantPot <= quantPotByPrice)
                return quantPot;
            else
                return quantPotByPrice;
        }

        public void comprarPot(int floor)
        {
            playerFloor.coins -= PrecoPot(floor);
            playerFloor.hpatual += CuraPot(floor);
            if (playerFloor.hpatual > playerFloor.hp)
                playerFloor.hpatual = playerFloor.hp;
        }

        public int crystalsPossiveis(int floor)
        {
            if (floor < 3)
                return 0;
            int quantCrystals = playerFloor.coins / PrecoCristal(floor);
            return quantCrystals;
        }

        public void comprarCrystal(int floor)
        {
            playerFloor.coins -= PrecoCristal(floor);
            playerFloor.hp += BonusCristal(floor);
            playerFloor.hpatual += BonusCristal(floor);
        }
    }

}
