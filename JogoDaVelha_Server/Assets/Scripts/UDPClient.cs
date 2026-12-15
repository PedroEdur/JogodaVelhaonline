
using UnityEngine;
using System.Net;
using System.Net.Sockets;
using System.Text;

public class UDPClient : MonoBehaviour
{
    public string ipServidor = "10.57.1.104";
    public int portaServidor = 7777;

    private UdpClient cliente;
    private IPEndPoint servidor;

    private char meuSimbolo = '-';
    private char turno = 'X';
    private char resultado = 'N';
    private string tabuleiro = "---------";

    private int quantidadeJogadores = 0;
    private bool conectado = false;
    private float tempoEnvio = 0;

    void Start()
    {
        try
        {
            servidor = new IPEndPoint(
                IPAddress.Parse(ipServidor),
                portaServidor
            );

            cliente = new UdpClient();
            cliente.Client.Blocking = false;

            Debug.Log("Cliente iniciado!");
        }
        catch (System.Exception e)
        {
            Debug.LogError("Erro ao iniciar cliente: " + e.Message);
        }
    }

    void Update()
    {
        if (cliente == null) return;

        // Tenta conectar ao servidor
        if (!conectado && Time.time >= tempoEnvio)
        {
            EnviarMensagem("HELLO");
            tempoEnvio = Time.time + 1f;
        }

        // Recebe mensagens do servidor
        try
        {
            while (cliente.Available > 0)
            {
                IPEndPoint origem = new IPEndPoint(
                    IPAddress.Any, 0
                );

                byte[] dados = cliente.Receive(ref origem);
                string mensagem = Encoding.UTF8.GetString(dados);

                ProcessarMensagem(mensagem);
            }
        }
        catch (SocketException e)
        {
            Debug.LogWarning("Erro de comunicação: " + e.Message);
        }
    }

    void EnviarMensagem(string mensagem)
    {
        byte[] dados = Encoding.UTF8.GetBytes(mensagem);
        cliente.Send(dados, dados.Length, servidor);
    }

    void ProcessarMensagem(string mensagem)
    {
        string[] partes = mensagem.Split('|');

        if (partes[0] == "WELCOME")
        {
            meuSimbolo = partes[1][0];
            conectado = true;

            Debug.Log("Conectado como jogador " + meuSimbolo);
        }
        else if (partes[0] == "FULL")
        {
            Debug.Log("Servidor cheio!");
        }
        else if (partes[0] == "STATE")
        {
            turno = partes[1][0];
            resultado = partes[2][0];
            tabuleiro = partes[3];
            quantidadeJogadores = int.Parse(partes[4]);
        }
    }

    void Jogar(int indice)
    {
        if (!conectado) return;
        if (quantidadeJogadores < 2) return;
        if (resultado != 'N') return;
        if (turno != meuSimbolo) return;
        if (tabuleiro[indice] != '-') return;

        EnviarMensagem("MOVE|" + indice);
    }

    void Reiniciar()
    {
        if (conectado && resultado != 'N')
        {
            EnviarMensagem("RESET");
        }
    }


    void OnGUI()
    {
        GUI.Label(
            new Rect(20, 120, 400, 30),
            "JOGO DA VELHA - CLIENT 1"
        );

        GUI.Label(
            new Rect(20, 155, 400, 30),
            conectado ? "Conectado como: " + meuSimbolo : "Conectando..."
        );

        GUI.Label(
            new Rect(20, 185, 400, 30),
            "Jogadores conectados: " + quantidadeJogadores + "/2"
        );

        string mensagem = "";

        if (quantidadeJogadores < 2)
            mensagem = "Aguardando outro jogador...";
        else if (resultado == 'X' || resultado == 'O')
            mensagem = "Vencedor: " + resultado;
        else if (resultado == 'E')
            mensagem = "Empate!";
        else
            mensagem = turno == meuSimbolo ? "Sua vez!" : "Vez do adversario";

        GUI.Label(
            new Rect(20, 220, 400, 30),
            mensagem
        );

        for (int i = 0; i < 9; i++)
        {
            int coluna = i % 3;
            int linha = i / 3;

            string texto = tabuleiro[i] == '-'
                ? ""
                : tabuleiro[i].ToString();

            if (GUI.Button(
                new Rect(20 + coluna * 80, 260 + linha * 80, 75, 75),
                texto
            ))
            {
                Jogar(i);
            }
        }

        if (resultado != 'N')
        {
            if (GUI.Button(
                new Rect(20, 510, 230, 40),
                "Jogar novamente"
            ))
            {
                Reiniciar();
            }
        }
    }


    void OnDestroy()
    {
        if (cliente != null)
        {
            cliente.Close();
        }
    }
}
