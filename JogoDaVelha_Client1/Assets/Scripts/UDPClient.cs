
using UnityEngine;
using System.Net;
using System.Net.Sockets;
using System.Text;

public class UDPClient : MonoBehaviour
{
    [Header("Configuração da rede")]
    public string ipServidor = "10.57.1.104";
    public int portaServidor = 7777;

    private UdpClient cliente;
    private IPEndPoint servidor;

    private char meuSimbolo = '-';
    private char turno = 'X';
    private char resultado = 'N';

    private char[] tabuleiro = new char[9];

    private int jogadoresConectados = 0;

    private bool conectado = false;
    private bool servidorCheio = false;

    private float proximoEnvio;

    void Start()
    {
        for (int i = 0; i < 9; i++)
            tabuleiro[i] = '-';

        try
        {
            cliente = new UdpClient();

            servidor = new IPEndPoint(
                IPAddress.Parse(ipServidor),
                portaServidor
            );

            Debug.Log("Cliente iniciado!");
        }
        catch (System.Exception e)
        {
            Debug.LogError("Erro no cliente: " + e.Message);
        }
    }

    void Update()
    {
        if (cliente == null)
            return;

        if (!conectado && !servidorCheio &&
            Time.time >= proximoEnvio)
        {
            Enviar("HELLO");

            proximoEnvio = Time.time + 1f;
        }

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

    void ProcessarMensagem(string mensagem)
    {
        string[] partes = mensagem.Split('|');

        if (partes[0] == "WELCOME" && partes.Length >= 2)
        {
            meuSimbolo = partes[1][0];
            conectado = true;

            Debug.Log("Conectado! Você é o jogador " + meuSimbolo);
        }
        else if (partes[0] == "FULL")
        {
            servidorCheio = true;
            Debug.LogWarning("Servidor cheio!");
        }
        else if (partes[0] == "STATE" && partes.Length == 5)
        {
            turno = partes[1][0];
            resultado = partes[2][0];

            if (partes[3].Length == 9)
            {
                for (int i = 0; i < 9; i++)
                    tabuleiro[i] = partes[3][i];
            }

            int.TryParse(partes[4], out jogadoresConectados);
        }
    }

    void Enviar(string mensagem)
    {
        byte[] dados = Encoding.UTF8.GetBytes(mensagem);

        cliente.Send(
            dados,
            dados.Length,
            servidor
        );
    }

    void Jogar(int indice)
    {
        if (!conectado)
            return;

        if (jogadoresConectados < 2)
            return;

        if (resultado != 'N')
            return;

        if (turno != meuSimbolo)
            return;

        if (tabuleiro[indice] != '-')
            return;

        Enviar("MOVE|" + indice);
    }

    void Reiniciar()
    {
        if (conectado && resultado != 'N')
        {
            Enviar("RESET");
        }
    }

    void OnGUI()
    {
        GUIStyle titulo = new GUIStyle(GUI.skin.label);
        titulo.fontSize = 26;
        titulo.alignment = TextAnchor.MiddleCenter;
        titulo.fontStyle = FontStyle.Bold;

        GUI.Label(
            new Rect(0, 20, Screen.width, 45),
            "JOGO DA VELHA ONLINE",
            titulo
        );

        GUI.Label(
            new Rect(20, 75, 400, 30),
            conectado
                ? "Você é: " + meuSimbolo
                : servidorCheio
                    ? "Servidor cheio!"
                    : "Conectando ao servidor..."
        );

        GUI.Label(
            new Rect(20, 105, 400, 30),
            "Jogadores: " + jogadoresConectados + "/2"
        );

        string mensagemStatus;

        if (!conectado)
            mensagemStatus = "Aguardando conexão...";
        else if (jogadoresConectados < 2)
            mensagemStatus = "Aguardando outro jogador...";
        else if (resultado == 'X')
            mensagemStatus = "Jogador X venceu!";
        else if (resultado == 'O')
            mensagemStatus = "Jogador O venceu!";
        else if (resultado == 'D')
            mensagemStatus = "Empate!";
        else if (turno == meuSimbolo)
            mensagemStatus = "Sua vez de jogar!";
        else
            mensagemStatus = "Vez do jogador " + turno;

        GUI.Label(
            new Rect(0, 145, Screen.width, 35),
            mensagemStatus,
            titulo
        );

        float tamanho = Mathf.Min(
            110f,
            (Screen.width - 80f) / 3f,
            (Screen.height - 240f) / 3f
        );

        float inicioX = (Screen.width - tamanho * 3) / 2;
        float inicioY = 200;

        GUIStyle casa = new GUIStyle(GUI.skin.button);
        casa.fontSize = 42;
        casa.fontStyle = FontStyle.Bold;

        for (int i = 0; i < 9; i++)
        {
            int linha = i / 3;
            int coluna = i % 3;

            Rect area = new Rect(
                inicioX + coluna * tamanho,
                inicioY + linha * tamanho,
                tamanho - 4,
                tamanho - 4
            );

            GUI.enabled =
                conectado &&
                jogadoresConectados == 2 &&
                resultado == 'N' &&
                turno == meuSimbolo &&
                tabuleiro[i] == '-';

            if (GUI.Button(area, tabuleiro[i] == '-' ? "" : tabuleiro[i].ToString(), casa))
            {
                Jogar(i);
            }
        }

        GUI.enabled = true;

        if (resultado != 'N' && conectado)
        {
            if (GUI.Button(
                new Rect(Screen.width / 2 - 90,
                inicioY + tamanho * 3 + 20,
                180, 45),
                "Jogar novamente"))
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
            cliente = null;
        }
    }
}
