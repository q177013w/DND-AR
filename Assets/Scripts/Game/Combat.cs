// Assets/Scripts/Game/Combat.cs
using System.Collections.Generic;
using UnityEngine;

public static class Combat
{
    public static int Roll(int faces)
    {
        return Random.Range(1, faces + 1);
    }

    public static int Distance(int ax, int ay, int bx, int by)
    {
        return Mathf.Max(
            Mathf.Abs(ax - bx),
            Mathf.Abs(ay - by)
        );
    }

    public static int Distance(UnitData a, UnitData b)
    {
        return Distance(a.x, a.y, b.x, b.y);
    }

    public static bool Inside(int x, int y)
    {
        return x >= 0 && x < ARBoard.Size &&
               y >= 0 && y < ARBoard.Size;
    }

    public static string Execute(
        MatchState state,
        HeroData[] heroes,
        UnitData actor,
        int command,
        int targetId,
        int x,
        int y)
    {
        var action = (GameCommand)command;

        if (action == GameCommand.EndTurn)
        {
            state.Log(actor.title + " завершает ход.");

            NextTurn(state);

            return "";
        }

        if (action == GameCommand.Move)
        {
            if (actor.moved)
                return "Перемещение уже использовано";

            if (!Inside(x, y))
                return "Выберите клетку";

            if (state.At(x, y) != null)
                return "Клетка занята";

            if (!Reachable(state, actor, x, y, 3))
                return "Можно пройти до 3 свободных клеток";

            actor.x = x;
            actor.y = y;
            actor.moved = true;

            state.Log($"{actor.title} → {x + 1}:{y + 1}");

            if (state.level == 2 && !state.trapUsed && y >= 3)
                Campaign.TriggerTrap(state, actor);

            if (actor.hp <= 0)
                NextTurn(state);

            return "";
        }

        if (action != GameCommand.Attack &&
            action != GameCommand.Skill)
            return "Неизвестное действие";

        if (actor.acted)
            return "Действие уже использовано";

        var target = state.Find(targetId);

        if (target == null || target.hp <= 0)
            return "Выберите живую цель";

        var hero = heroes[actor.kind];

        if (action == GameCommand.Attack)
        {
            if (!target.enemy)
                return "Выберите противника";

            if (Distance(actor, target) > hero.range)
                return "Цель слишком далеко";

            Attack(
                state,
                actor,
                target,
                5,
                1,
                hero.damageDie,
                3
            );

            actor.acted = true;

            return "";
        }

        if (actor.cooldown > 0)
            return $"Способность через {actor.cooldown} ход.";

        if (Distance(actor, target) > hero.range)
            return "Цель слишком далеко";

        if (actor.kind == 3)
        {
            if (target.enemy)
                return "Выберите союзника или себя";

            if (target.hp >= target.maxHP)
                return "У цели полное здоровье";

            state.Cue(actor, target, "heal", 0);
            Heal(state, target, 2, 8, 4);
        }
        else
        {
            if (!target.enemy)
                return "Выберите противника";

            state.Log(actor.title + ": " + hero.skill);

            switch (actor.kind)
            {
                case 0:
                    Attack(state, actor, target, 6, 2, 8, 4);
                    break;

                case 1:
                    foreach (var enemy in state.units)
                    {
                        if (enemy.enemy &&
                            enemy.hp > 0 &&
                            Distance(enemy, target) <= 2)
                        {
                            Attack(state, actor, enemy, 6, 2, 6, state.players.Count == 1 ? 4 : 0, enemy.id == target.id);
                        }
                    }
                    break;

                case 2:
                    Attack(state, actor, target, 7, 3, 6, 3);
                    break;

                case 4:
                    Attack(state, actor, target, 5, 1, 8, 3);

                    if (target.hp > 0)
                    {
                        state.fxShots = 2;
                        if (Attack(state, actor, target, 5, 1, 8, 3, false))
                            state.fxHits |= 2;
                    }

                    break;

                case 5:
                    if (Attack(state, actor, target, 6, 2, 8, 2))
                        Heal(state, actor, 1, 6, 0);

                    break;
            }
        }

        state.fxSkill = true;
        actor.cooldown = 3;
        actor.acted = true;

        return "";
    }

    public static bool Reachable(
        MatchState state,
        UnitData actor,
        int targetX,
        int targetY,
        int limit)
    {
        var queue = new Queue<Vector3Int>();
        var visited = new bool[ARBoard.Size, ARBoard.Size];

        queue.Enqueue(new Vector3Int(actor.x, actor.y, 0));

        visited[actor.x, actor.y] = true;

        while (queue.Count > 0)
        {
            var cell = queue.Dequeue();

            if (cell.x == targetX && cell.y == targetY)
                return true;

            if (cell.z >= limit)
                continue;

            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    int x = cell.x + dx;
                    int y = cell.y + dy;

                    if (!Inside(x, y) ||
                        visited[x, y] ||
                        state.At(x, y) != null)
                        continue;

                    visited[x, y] = true;

                    queue.Enqueue(new Vector3Int(x, y, cell.z + 1));
                }
            }
        }

        return false;
    }

    public static bool Attack(
        MatchState state,
        UnitData attacker,
        UnitData target,
        int bonus,
        int count,
        int die,
        int damageBonus,
        bool announce = true)
    {
        int d20 = Roll(20);

        bool critical = d20 == 20;

        bool hit = critical ||
                   (d20 != 1 && d20 + bonus >= target.ac);

        if (announce) state.Cue(attacker, target, hit ? "strike" : "miss", d20);
        state.Log(
            $"{attacker.title} → {target.title}: " +
            $"d20={d20}+{bonus} против AC {target.ac} " +
            (critical ? "КРИТ!" : hit ? "Попадание" : "Промах")
        );

        if (!hit)
            return false;

        int dice = critical ? count * 2 : count;

        int damage = damageBonus;
        string rolls = "";

        for (int i = 0; i < dice; i++)
        {
            int roll = Roll(die);

            damage += roll;

            if (i > 0)
                rolls += "+";

            rolls += roll;
        }

        state.Log(
            $"{dice}d{die}: {rolls}+{damageBonus} = {damage}"
        );

        Damage(state, target, damage);

        return true;
    }

    public static void Damage(
        MatchState state,
        UnitData target,
        int damage)
    {
        if (target.hp <= 0)
            return;

        int next = Mathf.Max(0, target.hp - damage);

        if (target.kind == 8 &&
            state.bossPhase == 1 &&
            next <= target.maxHP / 2)
        {
            state.bossPhase = 2;

            next = Mathf.Max(1, next);

            target.ac = 16;

            state.Log("ФАЗА II — Некромант пробуждает колокол!");
        }

        target.hp = next;

        state.Log($"{target.title}: −{damage} HP, осталось {target.hp}");

        if (target.hp == 0)
            state.Log(target.title + " повержен.");
    }

    static void Heal(
        MatchState state,
        UnitData target,
        int count,
        int die,
        int bonus)
    {
        int amount = bonus;

        for (int i = 0; i < count; i++)
            amount += Roll(die);

        int before = target.hp;

        target.hp = Mathf.Min(target.maxHP, target.hp + amount);

        state.Log(
            $"Лечение {count}d{die}+{bonus}: " +
            $"{target.title} +{target.hp - before} HP"
        );
    }

    public static void NextTurn(MatchState state)
    {
        if (state.order.Count == 0)
            return;

        for (int i = 0; i < state.order.Count; i++)
        {
            state.turnIndex++;

            if (state.turnIndex >= state.order.Count)
            {
                state.turnIndex = 0;
                state.round++;

                state.Log("Раунд " + state.round);
            }

            var actor = state.Active();

            if (actor == null || actor.hp <= 0)
                continue;

            actor.moved = false;
            actor.acted = false;

            actor.cooldown = Mathf.Max(0, actor.cooldown - 1);

            state.Log("Ход: " + actor.title);

            return;
        }
    }
}
