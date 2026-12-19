// Assets/Scripts/Network/GameServer.cs
using Unity.Netcode;
using UnityEngine;

[DefaultExecutionOrder(-40)]
public class GameServer : NetworkBehaviour
{
    public HeroData[] heroes;
    public LanNetwork lan;

    public MatchState State { get; private set; } = new MatchState();

    public string Notice { get; private set; } = "";

    float nextEnemyAction;
    float noticeEnd;

    public bool Solo { get; private set; }
    public bool Available => Solo || (IsSpawned && lan.Connected);
    public bool Leader => Solo || lan.Hosting;
    public ulong UserId => Solo ? 0UL : lan.LocalId;

    public void StartSolo()
    {
        if (Solo || IsSpawned || !lan.CanStartSolo) return;
        lan.CancelSearch();
        Solo = true;
        State = new MatchState();
        State.players.Add(new PlayerData { client = 0 });
        Publish();
        Debug.Log("[AR_DEBUG] Одиночная кампания без сетевого подключения");
    }

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            State = new MatchState();

            foreach (ulong id in NetworkManager.ConnectedClientsIds)
                AddPlayer(id);

            AddPlayer(NetworkManager.ServerClientId);
        }

        SyncRequestRpc();

        Debug.Log("[AR_DEBUG] GameServer создан.");
    }

    public void AddPlayer(ulong id)
    {
        if (!IsServer ||
            State.screen != GameScreen.Lobby ||
            State.Player(id) != null ||
            State.players.Count >= 4)
            return;

        State.players.Add(new PlayerData
        {
            client = id,
            hero = -1,
            ready = false
        });

        Publish();
    }

    public void RemovePlayer(ulong id)
    {
        if (!IsServer)
            return;

        State.players.RemoveAll(p => p.client == id);

        if (State.screen == GameScreen.Battle ||
            State.screen == GameScreen.Intro)
        {
            State.screen = GameScreen.Defeat;

            State.Log("Игрок отключился. Экспедиция завершена.");
        }

        Publish();
    }

    [Rpc(SendTo.Server, RequireOwnership = false)]
    void SyncRequestRpc(RpcParams rpc = default)
    {
        ulong sender = rpc.Receive.SenderClientId;

        if (State.Player(sender) == null)
            AddPlayer(sender);

        Publish();
    }

    public void SelectHero(int hero)
    {
        if (Solo) ApplySelectHero(hero, 0UL);
        else if (IsSpawned) SelectHeroRpc(hero);
    }

    [Rpc(SendTo.Server, RequireOwnership = false)]
    public void SelectHeroRpc(int hero, RpcParams rpc = default)
    {
        ApplySelectHero(hero, rpc.Receive.SenderClientId);
    }

    void ApplySelectHero(int hero, ulong sender)
    {
        var player = State.Player(sender);

        if (player == null ||
            State.screen != GameScreen.Lobby ||
            hero < 0 ||
            hero >= heroes.Length)
            return;

        foreach (var other in State.players)
        {
            if (other.client != sender && other.hero == hero)
            {
                Tell(sender, "Персонаж уже занят");
                return;
            }
        }

        player.hero = hero;
        player.ready = Solo;

        Publish();
    }

    [Rpc(SendTo.Server, RequireOwnership = false)]
    public void ReadyRpc(bool ready, RpcParams rpc = default)
    {
        var player = State.Player(rpc.Receive.SenderClientId);

        if (player == null ||
            player.hero < 0 ||
            State.screen != GameScreen.Lobby)
            return;

        player.ready = ready;

        Publish();
    }

    public void StartGame()
    {
        if (Solo) ApplyStartGame(0UL);
        else if (IsSpawned) StartGameRpc();
    }

    [Rpc(SendTo.Server, RequireOwnership = false)]
    public void StartGameRpc(RpcParams rpc = default)
    {
        ApplyStartGame(rpc.Receive.SenderClientId);
    }

    void ApplyStartGame(ulong sender)
    {
        if (sender != 0UL ||
            State.screen != GameScreen.Lobby)
            return;

        if (Solo ? State.players.Count != 1 : State.players.Count < 2 || State.players.Count > 4)
        {
            Tell(sender, "Нужно 2–4 игрока");
            return;
        }

        foreach (var player in State.players)
        {
            if (player.hero < 0 || !player.ready)
            {
                Tell(sender, "Не все игроки готовы");
                return;
            }
        }

        State.level = 1;
        State.screen = GameScreen.Intro;
        State.logs.Clear();

        Publish();
    }

    public void BeginLevel()
    {
        if (Solo) ApplyBeginLevel(0UL);
        else if (IsSpawned) BeginLevelRpc();
    }

    [Rpc(SendTo.Server, RequireOwnership = false)]
    public void BeginLevelRpc(RpcParams rpc = default)
    {
        ApplyBeginLevel(rpc.Receive.SenderClientId);
    }

    void ApplyBeginLevel(ulong sender)
    {
        if (sender != 0UL ||
            State.screen != GameScreen.Intro)
            return;

        Campaign.CreateLevel(State, heroes);

        nextEnemyAction = Time.unscaledTime + 1.5f;

        Publish();
    }

    public void Command(int command, int target, int x, int y, int revision)
    {
        if (Solo) ApplyCommand(command, target, x, y, revision, 0UL);
        else if (IsSpawned) CommandRpc(command, target, x, y, revision);
    }

    [Rpc(SendTo.Server, RequireOwnership = false)]
    public void CommandRpc(
        int command,
        int target,
        int x,
        int y,
        int revision,
        RpcParams rpc = default)
    {
        ApplyCommand(command, target, x, y, revision, rpc.Receive.SenderClientId);
    }

    void ApplyCommand(int command, int target, int x, int y, int revision, ulong sender)
    {
        if (State.screen != GameScreen.Battle ||
            State.revision != revision)
            return;

        var actor = State.Active();

        if (actor == null ||
            actor.enemy ||
            actor.owner != sender ||
            actor.hp <= 0)
        {
            Tell(sender, "Сейчас ход другого игрока");
            return;
        }

        string error = Combat.Execute(
            State,
            heroes,
            actor,
            command,
            target,
            x,
            y
        );

        if (!string.IsNullOrEmpty(error))
        {
            Tell(sender, error);
            return;
        }

        Campaign.CheckOutcome(State);

        nextEnemyAction = Time.unscaledTime + 1.1f;

        Publish();
    }

    public void RestartCampaign()
    {
        if (Solo) ApplyRestartCampaign(0UL);
        else if (IsSpawned) RestartCampaignRpc();
    }

    [Rpc(SendTo.Server, RequireOwnership = false)]
    public void RestartCampaignRpc(RpcParams rpc = default)
    {
        ApplyRestartCampaign(rpc.Receive.SenderClientId);
    }

    void ApplyRestartCampaign(ulong sender)
    {
        if (sender != 0UL)
            return;

        if (State.screen != GameScreen.Victory &&
            State.screen != GameScreen.Defeat)
            return;

        var players = State.players;
        int revision = State.revision;

        State = new MatchState
        {
            players = players,
            revision = revision
        };

        foreach (var player in players)
            player.ready = Solo && player.hero >= 0;

        Publish();
    }

    void Update()
    {
        if (Time.unscaledTime > noticeEnd)
            Notice = "";

        if ((!Solo && (!IsSpawned || !IsServer)) ||
            State.screen != GameScreen.Battle ||
            Time.unscaledTime < nextEnemyAction)
            return;

        var actor = State.Active();

        if (actor == null || !actor.enemy)
            return;

        int serial=State.fxSerial;
        int oldX=actor.x, oldY=actor.y;
        EnemyAI.TakeTurn(State, actor);
        float travel=actor.x!=oldX || actor.y!=oldY ? .66f : 0f;
        float duration=serial!=State.fxSerial ? SpellBeat.Read(State).end : 0f;
        nextEnemyAction=Time.unscaledTime+Mathf.Max(1.2f,travel+duration+.08f);

        Campaign.CheckOutcome(State);

        if (State.screen == GameScreen.Battle)
            Combat.NextTurn(State);

        Publish();
    }

    void Publish()
    {
        if (Solo)
        {
            State.revision++;
            return;
        }
        if (!IsServer || !IsSpawned)
            return;

        State.revision++;

        string json = JsonUtility.ToJson(State);

        SnapshotRpc(json);

        Debug.Log(
            $"[AR_DEBUG] Состояние {State.revision}, " +
            $"уровень {State.level}, экран {State.screen}"
        );
    }

    [Rpc(SendTo.ClientsAndHost)]
    void SnapshotRpc(string json)
    {
        if (IsServer)
            return;

        var received = JsonUtility.FromJson<MatchState>(json);

        if (received != null && received.revision >= State.revision)
            State = received;
    }

    void Tell(ulong client, string text)
    {
        if (Solo)
        {
            Notice = text;
            noticeEnd = Time.unscaledTime + 3f;
        }
        else NoticeRpc(client, text);
    }

    [Rpc(SendTo.ClientsAndHost)]
    void NoticeRpc(ulong client, string text)
    {
        if (NetworkManager.LocalClientId != client)
            return;

        Notice = text;
        noticeEnd = Time.unscaledTime + 3f;

        Debug.Log("[AR_DEBUG] " + text);
    }
}
