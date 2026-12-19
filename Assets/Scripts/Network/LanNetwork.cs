// Assets/Scripts/Network/LanNetwork.cs
using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LanNetwork : MonoBehaviour
{
    public NetworkManager manager;
    public UnityTransport transport;
    public GameServer game;

    public const ushort GamePort = 7777;
    const int DiscoveryPort = 47777;

    const string Signature = "BLACK_BELL_AR_1";

    public string Status { get; private set; } = "Выберите режим";
    public string FoundIP { get; private set; } = "";
    public string LocalIP { get; private set; } = "";

    UdpClient discovery;

    float nextBroadcast;
    float searchEnd;
    float connectionEnd;

    bool searching;
    bool connecting;
    bool leaving;

    public bool CanStartSolo => !connecting && !leaving && !manager.IsListening && !manager.ShutdownInProgress;
    public void CancelSearch()
    {
        CloseDiscovery();
        FoundIP = "";
    }

    public void PrepareNetwork()
    {
        LocalIP = GetLocalIP();
    }

    public bool Connected =>
        manager != null && manager.IsConnectedClient;

    public bool Hosting =>
        manager != null && manager.IsHost;

    public ulong LocalId =>
        manager != null ? manager.LocalClientId : 0;

    void Start()
    {
        Application.targetFrameRate = 60;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;

        manager.ConnectionApprovalCallback = Approve;
        manager.OnClientConnectedCallback += ConnectedClient;
        manager.OnClientDisconnectCallback += DisconnectedClient;


    }

    void Approve(
        NetworkManager.ConnectionApprovalRequest request,
        NetworkManager.ConnectionApprovalResponse response)
    {
        bool lobby = game.State == null ||
                     game.State.screen == GameScreen.Lobby;

        bool allowed = lobby &&
                       manager.ConnectedClientsIds.Count < 4;

        response.Approved = allowed;
        response.CreatePlayerObject = false;
        response.Pending = false;

        if (!allowed)
            response.Reason = "Лобби заполнено или игра уже началась.";
    }

    public void Host()
    {
        if (game.Solo || manager.IsListening || manager.ShutdownInProgress)
            return;

        CloseDiscovery();

        transport.SetConnectionData(
            "127.0.0.1",
            GamePort,
            "0.0.0.0"
        );

        try
        {
            if (!manager.StartHost())
            {
                Status = "Не удалось создать игру";
                return;
            }

            Status = "Хост: " + LocalIP;

            discovery = new UdpClient(AddressFamily.InterNetwork);
            discovery.EnableBroadcast = true;

            nextBroadcast = 0;

            Debug.Log("[AR_DEBUG] Хост запущен.");
        }
        catch (Exception e)
        {
            Status = manager.IsHost
                ? "Автопоиск недоступен. Используйте IP."
                : "Ошибка создания игры";

            Debug.LogWarning("[AR_DEBUG] " + e.Message);
        }
    }

    public void Join(string address)
    {
        if (game.Solo || manager.IsListening || manager.ShutdownInProgress)
            return;

        address = address.Trim();

        if (!IPAddress.TryParse(address, out var ip) ||
            ip.AddressFamily != AddressFamily.InterNetwork)
        {
            Status = "Введите IPv4, например 192.168.1.15";
            return;
        }

        CloseDiscovery();

        transport.SetConnectionData(address, GamePort);

        try
        {
            connecting = true;
            connectionEnd = Time.unscaledTime + 12f;

            Status = "Подключение к " + address;

            if (!manager.StartClient())
            {
                connecting = false;
                Status = "Ошибка подключения";
            }
        }
        catch (Exception e)
        {
            connecting = false;
            Status = "Ошибка подключения";

            Debug.LogWarning("[AR_DEBUG] " + e.Message);
        }
    }

    public void Search()
    {
        if (game.Solo || manager.IsListening)
            return;

        CloseDiscovery();

        FoundIP = "";

        try
        {
            discovery = new UdpClient(AddressFamily.InterNetwork);

            discovery.Client.SetSocketOption(
                SocketOptionLevel.Socket,
                SocketOptionName.ReuseAddress,
                true
            );

            discovery.Client.Bind(
                new IPEndPoint(IPAddress.Any, DiscoveryPort)
            );

            discovery.Client.Blocking = false;

            searching = true;
            searchEnd = Time.unscaledTime + 8f;

            Status = "Поиск ведущего по Wi-Fi...";
        }
        catch (Exception e)
        {
            Status = "Автопоиск недоступен. Введите IP.";

            Debug.LogWarning("[AR_DEBUG] " + e.Message);

            CloseDiscovery();
        }
    }

    void Update()
    {
        if (connecting && Time.unscaledTime > connectionEnd)
        {
            connecting = false;

            if (manager.IsListening)
                manager.Shutdown();

            Status = "Хост не отвечает";
        }

        if (discovery == null)
            return;

        try
        {
            if (manager.IsHost &&
                game.State != null &&
                game.State.screen == GameScreen.Lobby &&
                Time.unscaledTime >= nextBroadcast)
            {
                nextBroadcast = Time.unscaledTime + 1f;

                byte[] data = Encoding.UTF8.GetBytes(Signature);

                discovery.Send(
                    data,
                    data.Length,
                    new IPEndPoint(IPAddress.Broadcast, DiscoveryPort)
                );
            }

            if (!searching)
                return;

            if (Time.unscaledTime > searchEnd)
            {
                Status = "Хост не найден. Введите IP.";

                CloseDiscovery();
                return;
            }

            int processed = 0;

            while (discovery.Available > 0 && processed++ < 10)
            {
                var sender = new IPEndPoint(IPAddress.Any, 0);

                byte[] data = discovery.Receive(ref sender);

                if (Encoding.UTF8.GetString(data) != Signature)
                    continue;

                FoundIP = sender.Address.ToString();

                Status = "Найден хост: " + FoundIP;

                CloseDiscovery();

                Debug.Log("[AR_DEBUG] Найден хост " + FoundIP);

                break;
            }
        }
        catch (SocketException e)
        {
            Debug.LogWarning("[AR_DEBUG] UDP: " + e.Message);

            CloseDiscovery();

            Status = "Используйте подключение по IP";
        }
    }

    void ConnectedClient(ulong id)
    {
        if (id == manager.LocalClientId)
        {
            connecting = false;

            Status = manager.IsHost
                ? "Хост: " + LocalIP
                : "Подключено";
        }

        if (manager.IsServer && game.IsSpawned)
            game.AddPlayer(id);

        Debug.Log("[AR_DEBUG] Подключён игрок " + id);
    }

    void DisconnectedClient(ulong id)
    {
        if (leaving)
            return;

        if (manager.IsServer && id != NetworkManager.ServerClientId)
        {
            if (game != null && game.IsSpawned)
                game.RemovePlayer(id);

            return;
        }

        connecting = false;

        Status = string.IsNullOrEmpty(manager.DisconnectReason)
            ? "Соединение потеряно"
            : manager.DisconnectReason;

        CloseDiscovery();

        Debug.LogWarning("[AR_DEBUG] " + Status);
    }

    public void Leave()
    {
        if (leaving)
            return;

        leaving = true;

        CloseDiscovery();

        StartCoroutine(Restart());
    }

    System.Collections.IEnumerator Restart()
    {
        if (manager != null)
        {
            if (manager.IsListening) manager.Shutdown();

            while (manager != null && manager.ShutdownInProgress)
                yield return null;

            if (manager != null)
                Destroy(manager.gameObject);
        }

        yield return null;

        SceneManager.LoadScene("Game");
    }

    void CloseDiscovery()
    {
        searching = false;

        discovery?.Close();
        discovery = null;
    }

    static string GetLocalIP()
    {
        try
        {
            foreach (var address in Dns.GetHostAddresses(Dns.GetHostName()))
            {
                if (address.AddressFamily == AddressFamily.InterNetwork &&
                    !IPAddress.IsLoopback(address))
                {
                    return address.ToString();
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("[AR_DEBUG] " + e.Message);
        }

        return "Смотрите IP в настройках Wi-Fi";
    }

    void OnDestroy()
    {
        CloseDiscovery();

        if (manager == null)
            return;

        manager.OnClientConnectedCallback -= ConnectedClient;
        manager.OnClientDisconnectCallback -= DisconnectedClient;
    }
}
