// Assets/Scripts/Game/Campaign.cs
using UnityEngine;

public static class Campaign
{
    public static string Title(int level)
    {
        return level switch
        {
            1 => "I. Кладбище должников",
            2 => "II. Подземная канцелярия",
            3 => "III. Трон Мортиса",
            _ => "ДНД"
        };
    }

    public static string Story(int level)
    {
        return level switch
        {
            1 => "В деревне Чернолесье мертвецы восстали " +
                 "и потребовали выплатить им жалованье.\n\n" +
                 "Староста обещал героям золото, если они " +
                 "вернут покойников на прежние должности.",

            2 => "Следы привели в подземную канцелярию, " +
                 "где даже пол пытался взыскать налог на жизнь.\n\n" +
                 "За дверью звонил колокол, хотя звонарь " +
                 "умер три века назад.",

            3 => "Некромант Мортис решил воскресить всё королевство, " +
                 "чтобы никто больше не опаздывал на работу.\n\n" +
                 "Осталось разбить колокол и навсегда " +
                 "отменить эту смену.",

            _ => ""
        };
    }

    public static string Objective(int level)
    {
        return level switch
        {
            1 => "Победите всех скелетов.",
            2 => "Уничтожьте культистов. В центре поля ловушка.",
            3 => "Победите Мортиса в обеих фазах.",
            _ => ""
        };
    }

    public const int SoloHealth = 8;
    public const int SoloArmor = 1;

    public static void CreateLevel(MatchState state, HeroData[] heroes)
    {
        state.units.Clear();
        state.order.Clear();
        state.logs.Clear();

        state.round = 1;
        state.turnIndex = 0;
        state.trapUsed = false;
        state.bossPhase = 1;
        state.bossTurns = 0;

        bool alone = state.players.Count == 1;
        int[] positions = { alone ? 3 : 2, 4, 1, 5 };

        for (int i = 0; i < state.players.Count; i++)
        {
            var player = state.players[i];
            var hero = heroes[player.hero];

            state.units.Add(new UnitData
            {
                id = i + 1,
                owner = player.client,
                kind = player.hero,
                title = hero.title,
                x = positions[i],
                y = 0,
                hp = hero.hp + (alone ? SoloHealth : 0),
                maxHP = hero.hp + (alone ? SoloHealth : 0),
                ac = hero.ac + (alone ? SoloArmor : 0),
                initiative = Combat.Roll(20) + hero.initiative,
                enemy = false
            });
        }

        int count = state.players.Count;

        if (state.level == 1)
        {
            for (int i = 0; i < count; i++)
            {
                AddEnemy(
                    state, 100 + i, 6,
                    "Скелет " + (i + 1),
                    positions[i], 5,
                    10, 11, 1
                );
            }
        }
        else if (state.level == 2)
        {
            for (int i = 0; i < count; i++)
            {
                bool cultist = i % 2 == 0;

                AddEnemy(
                    state, 100 + i,
                    cultist ? 7 : 6,
                    (cultist ? "Культист " : "Страж ") + (i + 1),
                    positions[i], 5,
                    cultist ? 15 : 13,
                    cultist ? 12 : 13,
                    2
                );
            }

            state.Log("Ловушка на центральной линии. Проверка d20.");
        }
        else
        {
            AddEnemy(
                state, 100, 8,
                "Мортис",
                3, 5,
                alone ? 26 : 18 + count * 17,
                13, 3
            );

            if (count >= 3)
            {
                AddEnemy(
                    state, 101, 6,
                    "Привратник",
                    1, 5,
                    11, 12, 1
                );
            }

            if (count == 4)
            {
                AddEnemy(
                    state, 102, 6,
                    "Смотритель",
                    5, 5,
                    11, 12, 1
                );
            }
        }

        state.units.Sort((a, b) =>
        {
            int comparison = b.initiative.CompareTo(a.initiative);

            return comparison != 0
                ? comparison
                : a.id.CompareTo(b.id);
        });

        foreach (var unit in state.units)
        {
            state.order.Add(unit.id);

            state.Log($"{unit.title}: инициатива {unit.initiative}");
        }

        state.screen = GameScreen.Battle;

        state.Log("Раунд 1. Ход: " + state.Active().title);
    }

    static void AddEnemy(
        MatchState state,
        int id,
        int kind,
        string name,
        int x,
        int y,
        int hp,
        int ac,
        int initiative)
    {
        state.units.Add(new UnitData
        {
            id = id,
            kind = kind,
            title = name,
            x = x,
            y = y,
            hp = hp,
            maxHP = hp,
            ac = ac,
            enemy = true,
            initiative = Combat.Roll(20) + initiative
        });
    }

    public static void TriggerTrap(MatchState state, UnitData actor, bool showCue = true)
    {
        if (state.trapUsed)
            return;

        state.trapUsed = true;

        int roll = Combat.Roll(20);

        int modifier = actor.kind switch
        {
            2 => 5,
            4 => 4,
            0 => 2,
            _ => 1
        };

        if (showCue) state.Cue(actor, actor, "trap", roll);
        bool success = roll + modifier >= 12;

        state.Log(
            $"Ловушка! {actor.title}: d20={roll}+{modifier} против 12."
        );

        if (success)
        {
            state.Log("Ловушка обезврежена.");
        }
        else
        {
            int damage = Combat.Roll(6);

            state.Log($"Ловушка: d6={damage}");

            Combat.Damage(state, actor, damage);
        }
    }

    public static void CheckOutcome(MatchState state)
    {
        if (state.screen != GameScreen.Battle)
            return;

        bool heroesAlive = state.units.Exists(
            u => !u.enemy && u.hp > 0
        );

        bool enemiesAlive = state.units.Exists(
            u => u.enemy && u.hp > 0
        );

        if (!heroesAlive)
        {
            state.screen = GameScreen.Defeat;

            state.Log("Отряд пал.");

            return;
        }

        if (enemiesAlive)
            return;

        if (state.level == 2 && !state.trapUsed)
        {
            var survivor = state.units.Find(
                u => !u.enemy && u.hp > 0
            );

            TriggerTrap(state, survivor, false);

            if (!state.units.Exists(u => !u.enemy && u.hp > 0))
            {
                state.screen = GameScreen.Defeat;
                return;
            }
        }

        if (state.level >= 3)
        {
            state.screen = GameScreen.Victory;

            state.Log("Чёрный колокол уничтожен.");
        }
        else
        {
            state.level++;
            state.screen = GameScreen.Intro;
        }
    }
}
