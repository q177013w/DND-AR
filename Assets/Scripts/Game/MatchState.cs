// Assets/Scripts/Game/MatchState.cs
using System;
using System.Collections.Generic;
using UnityEngine;

public enum GameScreen
{
    Lobby,
    Intro,
    Battle,
    Victory,
    Defeat
}

public enum GameCommand
{
    Move,
    Attack,
    Skill,
    EndTurn
}

[Serializable]
public class PlayerData
{
    public ulong client;
    public int hero = -1;
    public bool ready;
}

[Serializable]
public class UnitData
{
    public int id;
    public ulong owner;
    public int kind;

    public string title;

    public int x;
    public int y;

    public int hp;
    public int maxHP;
    public int ac;
    public int initiative;

    public bool enemy;
    public bool moved;
    public bool acted;

    public int cooldown;
}

[Serializable]
public class MatchState
{
    public int revision;
    public int fxSerial, fxSource, fxTarget, fxRoll;
    public bool fxSkill;
    public int fxShots, fxHits;
    public string fxType = "";
    public void Cue(UnitData from, UnitData to, string type, int roll)
    {
        fxSerial++;
        fxSource = from.id;
        fxTarget = to.id;
        fxType = type;
        fxSkill = type == "heal";
        fxShots = 1;
        fxHits = type == "miss" ? 0 : 1;
        fxRoll = roll;
    }
    public int level;
    public int round = 1;
    public int turnIndex;
    public int bossPhase = 1;
    public int bossTurns;

    public bool trapUsed;

    public GameScreen screen = GameScreen.Lobby;

    public List<PlayerData> players = new();
    public List<UnitData> units = new();
    public List<int> order = new();
    public List<string> logs = new();

    public PlayerData Player(ulong id)
    {
        return players.Find(p => p.client == id);
    }

    public UnitData Find(int id)
    {
        return units.Find(u => u.id == id);
    }

    public UnitData Active()
    {
        if (order.Count == 0 ||
            turnIndex < 0 ||
            turnIndex >= order.Count)
            return null;

        return Find(order[turnIndex]);
    }

    public UnitData At(int x, int y)
    {
        return units.Find(u => u.hp > 0 && u.x == x && u.y == y);
    }

    public void Log(string message)
    {
        logs.Add(message);

        while (logs.Count > 12)
            logs.RemoveAt(0);

        Debug.Log("[AR_DEBUG] " + message);
    }
}
