
using UnityEngine;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Collections.Generic;

public class UDPServer : MonoBehaviour
{
    public int porta = 7777;

    private UdpClient servidor;
    private List<IPEndPoint> jogadores = new List<IPEndPoint>();

    private char[] tabuleiro = new char[9];

    private char turno = 'X';
    private char resultado = 'N';

    void Start()
    {
        for (int i = 0; i < 9; i++)
            tabuleiro[i] = '-';

        try
        {
            servidor = new UdpClient(porta);

            Debug.Log("Servidor iniciado na porta " + porta);
            Debug.Log("Aguardando jogadores...");
        }
        catch (System.Exception e)
        {
            Debug.LogError("Erro no servidor: " + e.Message);
        }
    }

    void Update()
    {
        if (servidor == null)
            return;

        while (servidor.Available > 0)
        {
            IPEndPoint origem = new IPEndPoint(IPAddress.Any, 0);

            byte[] dados = servidor.Receive(ref origem);
            string mensagem = Encoding.UTF8.GetString(dados);

            ProcessarMensagem(mensagem, origem);
        }
    }

    void ProcessarMensagem(string mensagem, IPEndPoint origem)
    {
        string[] partes = mensagem.Split('|');

        if (partes.Length == 0)
            return;

        if (partes[0] == "HELLO")
        {
            ConectarJogador(origem);
        }
        else if (partes[0] == "MOVE" && partes.Length == 2)
        {
            int indice;

            if (int.TryParse(partes[1], out indice))
                RealizarJogada(origem, indice);
        }
        else if (partes[0] == "RESET")
        {
            ReiniciarPartida(origem);
        }
    }

    void ConectarJogador(IPEndPoint origem)
    {
        int jogador = jogadores.FindIndex(
            x => x.Equals(origem)
        );

        if (jogador == -1)
        {
            if (jogadores.Count >= 2)
            {
                Enviar("FULL", origem);
                return;
            }

            jogadores.Add(origem);
            jogador = jogadores.Count - 1;

            Debug.Log("Jogador " + (jogador + 1) + " conectado: " + origem);
        }

        char simbolo = jogador == 0 ? 'X' : 'O';

        Enviar("WELCOME|" + simbolo, origem);

        EnviarEstado();
    }

    void RealizarJogada(IPEndPoint origem, int indice)
    {
        int jogador = jogadores.FindIndex(
            x => x.Equals(origem)
        );

        if (jogador == -1 || jogadores.Count < 2)
            return;

        if (resultado != 'N')
            return;

        char simbolo = jogador == 0 ? 'X' : 'O';

        if (simbolo != turno)
            return;

        if (indice < 0 || indice >= 9)
            return;

        if (tabuleiro[indice] != '-')
            return;

        tabuleiro[indice] = simbolo;

        Debug.Log("Jogador " + simbolo + " marcou a posição " + indice);

        VerificarVencedor();

        if (resultado == 'N')
        {
            turno = turno == 'X' ? 'O' : 'X';
        }

        EnviarEstado();
    }

    void VerificarVencedor()
    {
        int[,] combinacoes =
        {
            {0, 1, 2},
            {3, 4, 5},
            {6, 7, 8},
            {0, 3, 6},
            {1, 4, 7},
            {2, 5, 8},
            {0, 4, 8},
            {2, 4, 6}
        };

        for (int i = 0; i < 8; i++)
        {
            char a = tabuleiro[combinacoes[i, 0]];

            if (a != '-' &&
                a == tabuleiro[combinacoes[i, 1]] &&
                a == tabuleiro[combinacoes[i, 2]])
            {
                resultado = a;
                Debug.Log("Vencedor: " + a);
                return;
            }
        }

        bool cheio = true;

        foreach (char casa in tabuleiro)
        {
            if (casa == '-')
            {
                cheio = false;
                break;
            }
        }

        if (cheio)
        {
            resultado = 'D';
            Debug.Log("Empate!");
        }
    }

    void ReiniciarPartida(IPEndPoint origem)
    {
        if (!jogadores.Exists(x => x.Equals(origem)))
            return;

        if (resultado == 'N')
            return;

        for (int i = 0; i < 9; i++)
            tabuleiro[i] = '-';

        turno = 'X';
        resultado = 'N';

        Debug.Log("Partida reiniciada!");

        EnviarEstado();
    }

    void EnviarEstado()
    {
        string casas = new string(tabuleiro);

        string mensagem =
            "STATE|" + turno + "|" + resultado + "|" +
            casas + "|" + jogadores.Count;

        foreach (IPEndPoint jogador in jogadores)
        {
            Enviar(mensagem, jogador);
        }
    }

    void Enviar(string mensagem, IPEndPoint destino)
    {
        byte[] dados = Encoding.UTF8.GetBytes(mensagem);

        servidor.Send(dados, dados.Length, destino);
    }

    void OnGUI()
    {
        GUI.Label(
            new Rect(20, 20, 400, 30),
            "SERVIDOR UDP - JOGO DA VELHA"
        );

        GUI.Label(
            new Rect(20, 50, 400, 30),
            "Jogadores conectados: " + jogadores.Count + "/2"
        );
    }

    void OnDestroy()
    {
        if (servidor != null)
        {
            servidor.Close();
            servidor = null;
        }
    }
}
