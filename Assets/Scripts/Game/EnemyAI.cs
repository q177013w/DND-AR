// Assets/Scripts/Game/EnemyAI.cs
using UnityEngine;

public static class EnemyAI
{
    public static void TakeTurn(MatchState state, UnitData enemy)
    {
        if (enemy.hp <= 0)
            return;

        var target = NearestHero(state, enemy);

        if (target == null)
            return;

        if (enemy.kind == 8)
        {
            state.bossTurns++;

            int interval = state.bossPhase == 2 ? 2 : 3;

            if (state.bossTurns % interval == 0)
            {
                state.Cue(enemy, target, "bell", 0);
                BellStrike(state);
                return;
            }
        }

        int range = enemy.kind switch
        {
            7 => 4,
            8 => 3,
            _ => 1
        };

        if (Combat.Distance(enemy, target) > range)
        {
            MoveTowards(state, enemy, target, range);

            target = NearestHero(state, enemy);
        }

        if (target == null || Combat.Distance(enemy, target) > range)
        {
            state.Log(enemy.title + " приближается.");
            return;
        }

        switch (enemy.kind)
        {
            case 6:
                Combat.Attack(state, enemy, target, 3, 1, 6, 1);
                break;

            case 7:
                Combat.Attack(state, enemy, target, 4, 1, 6, 2);
                break;

            case 8:
                Combat.Attack(
                    state,
                    enemy,
                    target,
                    state.bossPhase == 2 ? 6 : 5,
                    1,
                    8,
                    state.bossPhase == 2 ? 4 : 2
                );

                break;
        }
    }

    static UnitData NearestHero(MatchState state, UnitData enemy)
    {
        UnitData best = null;

        int distance = int.MaxValue;

        foreach (var unit in state.units)
        {
            if (unit.enemy || unit.hp <= 0)
                continue;

            int current = Combat.Distance(enemy, unit);

            if (current < distance ||
                (current == distance &&
                 best != null &&
                 unit.hp < best.hp))
            {
                best = unit;
                distance = current;
            }
        }

        return best;
    }

    static void MoveTowards(
        MatchState state,
        UnitData enemy,
        UnitData target,
        int range)
    {
        int bestX = enemy.x;
        int bestY = enemy.y;

        int bestDistance = Combat.Distance(enemy, target);

        int bestTravel = int.MaxValue;

        for (int x = 0; x < ARBoard.Size; x++)
        {
            for (int y = 0; y < ARBoard.Size; y++)
            {
                if (state.At(x, y) != null)
                    continue;

                int travel = Combat.Distance(
                    enemy.x, enemy.y, x, y
                );

                if (travel > 2)
                    continue;

                int distance = Combat.Distance(
                    x, y, target.x, target.y
                );

                if (distance > bestDistance)
                    continue;

                if (!Combat.Reachable(state, enemy, x, y, 2))
                    continue;

                if (distance < bestDistance ||
                    (distance == bestDistance && travel < bestTravel))
                {
                    bestX = x;
                    bestY = y;
                    bestDistance = distance;
                    bestTravel = travel;
                }
            }
        }

        enemy.x = bestX;
        enemy.y = bestY;
    }

    static void BellStrike(MatchState state)
    {
        state.Log("Мортис: Погребальный звон!");

        foreach (var hero in state.units)
        {
            if (hero.enemy || hero.hp <= 0)
                continue;

            int save = Combat.Roll(20);
            int damage = Combat.Roll(6);

            if (state.bossPhase == 2)
                damage += 2;

            if (save >= 12)
                damage /= 2;

            state.Log(
                $"{hero.title}: спасбросок d20={save}, урон {damage}"
            );

            Combat.Damage(state, hero, damage);
        }
    }
}
