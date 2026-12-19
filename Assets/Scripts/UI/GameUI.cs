// Assets/Scripts/UI/GameUI.cs
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class GameUI : MonoBehaviour
{
    public GameServer game;
    public ARBoard board;
    public LanNetwork lan;

    Font font;

    RectTransform safe;

    GameObject menu,home,network;
    Text lobbyTitle, soloPrompt, soloTraits;
    Text[] cards=new Text[6];
    RectTransform seal;
    GameObject matte;
    GameObject lobby;
    GameObject intro;
    GameObject battle;
    GameObject result;
    GameObject journal;

    InputField ip;

    Text menuStatus;
    Text lobbyStatus;
    Text players;
    Text heroDescription;
    Text readyLabel;

    Text introTitle;
    Text introStory;
    Text objective;
    Text introStatus;

    Text turn;
    Text stats;
    Text target;
    Text log;
    Text tracking;
    Text skillLabel;

    Text resultTitle;
    Text resultText;
    Text journalText;

    Button startButton;
    Button readyButton;
    Button beginButton;
    Button attackButton;
    Button moveButton;
    Button skillButton;
    Button endButton;
    Button restartButton;

    Button[] heroButtons = new Button[6];

    string lastFoundIP = "";

    int renderedFrame = -1;
    int previousRevision = -1;
    bool queuedLog;

    GameScreen previousScreen = (GameScreen)(-1);

    readonly Color background = new Color32(5, 7, 11, 255);
    readonly Color panel = new Color32(10, 14, 21, 248);
    readonly Color accent = new Color32(36, 57, 72, 255);
    readonly Color green = new Color32(30, 70, 85, 255);
    readonly Color muted = new Color32(21, 27, 38, 255);
    readonly Color silver = new Color32(205, 221, 231, 255);

    void Awake()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        matte=Box("Ink",transform,0,0,1,1,background,false);
        safe = Rect("SafeArea", transform, 0, 0, 1, 1);

        ApplySafeArea();
        for(int i=0;i<9;i++)icons[i]=Resources.Load<Texture2D>("Bell/Icon"+i);

        BuildMenu();
        BuildLobby();
        BuildIntro();
        BuildBattle();
        BuildResult();
        BuildJournal();

        Show(menu);

        journal.SetActive(false);
    }

    void ApplySafeArea()
    {
        var area = Screen.safeArea;

        if (Screen.width <= 0 || Screen.height <= 0)
            return;

        safe.anchorMin = new Vector2(
            area.xMin / Screen.width,
            area.yMin / Screen.height
        );

        safe.anchorMax = new Vector2(
            area.xMax / Screen.width,
            area.yMax / Screen.height
        );
    }

    RectTransform Rect(
        string name,
        Transform parent,
        float x1,
        float y1,
        float x2,
        float y2)
    {
        var obj = new GameObject(name, typeof(RectTransform));

        var rect = obj.GetComponent<RectTransform>();

        rect.SetParent(parent, false);

        rect.anchorMin = new Vector2(x1, y1);
        rect.anchorMax = new Vector2(x2, y2);

        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        return rect;
    }

    GameObject Box(
        string name,
        Transform parent,
        float x1,
        float y1,
        float x2,
        float y2,
        Color color,
        bool block = true)
    {
        var rect = Rect(name, parent, x1, y1, x2, y2);

        var image = rect.gameObject.AddComponent<Image>();

        image.color = color;
        image.raycastTarget = block;

        return rect.gameObject;
    }

    Text Label(
        Transform parent,
        string value,
        float x1,
        float y1,
        float x2,
        float y2,
        int size = 36,
        TextAnchor alignment = TextAnchor.MiddleCenter)
    {
        var rect = Rect("Text", parent, x1, y1, x2, y2);

        var text = rect.gameObject.AddComponent<Text>();

        text.font = font;
        text.text = value;
        text.fontSize = size;
        text.alignment = alignment;
        text.color = new Color32(230,235,240,255);
        text.raycastTarget = false;
        text.supportRichText = false;

        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;

        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 19;
        text.resizeTextMaxSize = size;

        return text;
    }

    Button Btn(
        Transform parent,
        string title,
        float x1,
        float y1,
        float x2,
        float y2,
        Action action,
        Color color)
    {
        var obj=Rect(title,parent,x1,y1,x2,y2).gameObject;
        var plate=obj.AddComponent<GothicSeal>();
        plate.style=GothicSeal.Style.Button;
        plate.stone=color;
        var button=obj.AddComponent<Button>();
        button.targetGraphic=plate;
        var colors = button.colors;

        colors.pressedColor = new Color(0.7f, 0.7f, 0.7f);
        colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.8f);

        button.colors = colors;

        button.onClick.AddListener(() => action());

        var text = Label(
            obj.transform, title,
            0.102f, 0.10f, 0.898f, 0.90f, 38
        );

        text.fontStyle = FontStyle.Bold;

        return button;
    }

    Text roll;
    RectTransform die;
    RawImage portrait;
    RectTransform life;
    Texture2D[] icons=new Texture2D[9];
    readonly Dictionary<int,RectTransform> hearts=new();
    readonly Dictionary<int,Text> hpLabels=new();

    RawImage Art(Transform parent,Texture texture,float x,float y,float right,float top)
    {
        var slot=Rect("Slot",parent,x,y,right,top);
        var rect=Rect("Artwork",slot,0,0,1,1);
        var img=rect.gameObject.AddComponent<RawImage>();
        img.texture=texture;
        img.raycastTarget=false;
        var fit=img.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;
        fit.aspectRatio=(float)texture.width/texture.height;
        return img;
    }

    GothicSeal Ornament(Transform p,GothicSeal.Style style,float x,float y,float right,float top)
    {
        var g=Rect(style.ToString(),p,x,y,right,top).gameObject.AddComponent<GothicSeal>();
        g.style=style;
        g.raycastTarget=false;
        return g;
    }

    GameObject Sheet(string name,Transform p)
    {
        var page=Box(name,p,0,0,1,1,background);
        Ornament(page.transform,GothicSeal.Style.Panel,0,0,1,1);
        return page;
    }
    void Trim(Transform p,float y)
    {
        Ornament(p,GothicSeal.Style.Bar,.075f,y-.014f,.925f,y+.014f);
    }
    void Choice(Transform p,string text,string hint,float bottom,int icon,Action click)
    {
        var b=Btn(p,text,.094f,bottom,.906f,bottom+.097f,click,icon==0?accent:muted);
        var label=b.GetComponentInChildren<Text>();
        label.rectTransform.anchorMin=new Vector2(.258f,.398f);
        label.rectTransform.anchorMax=new Vector2(.92f,.921f);
        label.alignment=TextAnchor.MiddleLeft;
        Ornament(b.transform,GothicSeal.Style.Icon,.097f,.24f,.218f,.76f).symbol=icon;
        Label(b.transform,hint,.26f,.135f,.92f,.454f,27,TextAnchor.MiddleLeft).color=silver;
    }
    void BuildMenu()
    {
        menu=Rect("Menu",safe,0,0,1,1).gameObject;
        home=Sheet("ДНД",menu.transform);
        network=Sheet("Сетевая игра",menu.transform);
        network.SetActive(false);
        var t=home.transform;
        seal=Ornament(t,GothicSeal.Style.Seal,.18f,.605f,.82f,.905f).rectTransform;
        Ornament(t,GothicSeal.Style.Logo,.216f,.463f,.784f,.59f);
        Trim(t,.428f);
        Choice(t,"ОДИНОЧНАЯ ИГРА","Один герой   /   Без сети",.276f,0,game.StartSolo);
        Choice(t,"СЕТЕВАЯ ИГРА","2–4 игрока   /   Wi-Fi",.151f,1,()=>{
            lan.PrepareNetwork();home.SetActive(false);network.SetActive(true);
        });
        Label(t,"Для игры понадобится AR-маркер",.068f,.047f,.932f,.109f,29).color=silver;
        t=network.transform;
        Label(t,"СЕТЕВАЯ ИГРА",.055f,.85f,.945f,.95f,57).color=silver;
        Trim(t,.833f);
        menuStatus=Label(t,"",.06f,.714f,.94f,.814f,33);
        Btn(t,"СОЗДАТЬ ИГРУ",.085f,.596f,.915f,.69f,lan.Host,accent);
        Btn(t,"НАЙТИ В WI-FI",.085f,.481f,.915f,.575f,()=>{
            lastFoundIP="";lan.Search();
        },muted);
        Trim(t,.451f);

        var inputObject = Box(
            "IP", t,
            0.09f, 0.33f, 0.91f, 0.42f,
            panel
        );

        ip = inputObject.AddComponent<InputField>();

        ip.targetGraphic = inputObject.GetComponent<Image>();

        var inputText = Label(
            inputObject.transform, "",
            0.05f, 0.08f, 0.95f, 0.92f, 44
        );

        inputText.supportRichText = false;
        inputText.resizeTextForBestFit = false;

        var placeholder = Label(
            inputObject.transform,
            "IP ведущего",
            0.05f, 0.08f, 0.95f, 0.92f, 41
        );

        placeholder.color = Color.gray;

        ip.textComponent = inputText;
        ip.placeholder = placeholder;
        ip.characterLimit = 15;
        ip.lineType = InputField.LineType.SingleLine;
        ip.keyboardType = TouchScreenKeyboardType.NumbersAndPunctuation;

        ip.onValidateInput += (text, index, c) =>
            char.IsDigit(c) || c == '.' ? c : '\0';

        Btn(t, "ПОДКЛЮЧИТЬСЯ",
            0.09f, 0.22f, 0.91f, 0.31f,
            () => lan.Join(ip.text), accent);

        Btn(t,"НАЗАД",.20f,.073f,.80f,.155f,()=>{
            if(!lan.CanStartSolo){lan.Leave();return;}
            lan.CancelSearch();network.SetActive(false);home.SetActive(true);
        },muted);
    }

    void BuildLobby()
    {
        lobby = Sheet("Lobby",safe);
        var t=lobby.transform;
        lobbyTitle=Label(t,"СОБРАТЬ ОТРЯД",.06f,.91f,.94f,.98f,53);
        lobbyTitle.color=silver;
        soloPrompt=Label(t,"Выбери класс и начни поход",.055f,.762f,.945f,.839f,37);
        soloTraits=Label(t,$"Бонус героя   +{Campaign.SoloHealth} HP   /   +{Campaign.SoloArmor} AC",.055f,.707f,.945f,.766f,30);
        soloTraits.color=new Color32(157,214,228,255);

        lobbyStatus = Label(
            t, "", 0.03f, 0.845f, 0.97f, 0.914f, 31
        );

        players = Label(
            t, "", 0.06f, 0.705f, 0.94f, 0.845f, 35,
            TextAnchor.MiddleLeft
        );

        for (int i = 0; i < 6; i++)
        {
            int hero = i;
            int column = i % 2;
            int row = i / 2;

            float left = 0.045f + column * 0.465f;
            float top = 0.69f - row * 0.105f;

            heroButtons[i] = Btn(
                t, game.heroes[i].title,
                left, top - 0.09f, left + 0.445f, top,
                () => game.SelectHero(hero),
                muted
            );
        }

        for(int i=0;i<6;i++){
            var card=heroButtons[i].transform;
            Art(card,icons[i],0,.04f,.36f,.96f);
            var label=card.GetComponentInChildren<Text>();
            label.rectTransform.anchorMin=new Vector2(.359f,.32f);
            label.alignment=TextAnchor.MiddleLeft;
            var h=game.heroes[i];
            cards[i]=Label(card,$"HP {h.hp}    AC {h.ac}",.36f,.07f,.99f,.41f,26,TextAnchor.MiddleLeft);
            cards[i].color=silver;
        }
        Trim(t,.904f);
        heroDescription = Label(
            t, "", 0.04f, 0.245f, 0.96f, 0.375f, 33
        );

        readyButton = Btn(
            t, "ГОТОВ",
            0.045f, 0.14f, 0.49f, 0.23f,
            ToggleReady, green
        );

        readyLabel = readyButton.GetComponentInChildren<Text>();

        startButton = Btn(
            t, "НАЧАТЬ",
            0.51f, 0.14f, 0.955f, 0.23f,
            () => game.StartGame(), accent
        );

        Btn(t, "ВЫЙТИ",
            0.045f, 0.035f, 0.955f, 0.12f,
            () => lan.Leave(), muted);
    }

    void ToggleReady()
    {
        var player = game.State.Player(game.UserId);

        if (!game.Solo && player != null)
            game.ReadyRpc(!player.ready);
    }

    void BuildIntro()
    {
        intro = Sheet("Intro",safe);

        var t = intro.transform;
        Btn(t,"В МЕНЮ",.308f,.016f,.692f,.074f,lan.Leave,muted);

        introTitle = Label(
            t, "", 0.05f, 0.77f, 0.95f, 0.94f, 65
        );

        introTitle.color = silver;

        Trim(t,.773f);
        Trim(t,.443f);
        introStory = Label(
            t, "", 0.08f, 0.44f, 0.92f, 0.75f, 45
        );

        objective = Label(
            t, "", 0.06f, 0.32f, 0.94f, 0.43f, 39
        );

        objective.color = silver;

        introStatus = Label(
            t, "", 0.05f, 0.20f, 0.95f, 0.31f, 32
        );

        beginButton = Btn(
            t, "НАЧАТЬ БОЙ",
            0.08f, 0.075f, 0.92f, 0.18f,
            () => game.BeginLevel(), accent
        );
    }

    void BuildBattle()
    {
        battle = Rect("Battle", safe, 0, 0, 1, 1).gameObject;

        var t = battle.transform;

        for(int i=1;i<=8;i++){
            int id=i<=4?i:95+i;
            var hp=Box("HP",t,0,0,0,0,new Color32(12,10,19,222),false);
            var rect=(RectTransform)hp.transform;
            rect.sizeDelta=new Vector2(102,39);
            hearts[id]=rect;
            hpLabels[id]=Label(rect,"",0,0,1,1,28);
            hp.SetActive(false);
        }
        Box("TopPanel", t, 0, 0.805f, 1, 1, panel);

        portrait=Art(t,icons[0],.006f,.867f,.194f,.995f);
        var track=Box("Life",t,.209f,.869f,.957f,.878f,muted,false);
        life=(RectTransform)Box("Health",track.transform,0,0,1,1,new Color32(197,57,79,255),false).transform;
        Trim(t,.806f);
        Trim(t,.30f);
        var dieRoot=Rect("D20",t,.78f,.677f,.975f,.787f);
        die=Rect("Roll",dieRoot,0,0,1,1);
        Ornament(die,GothicSeal.Style.Die,0,0,1,1);
        roll=Label(die,"",.12f,.16f,.88f,.84f,59);
        roll.fontStyle=FontStyle.Bold;
        die.gameObject.SetActive(false);
        turn = Label(
            t, "", 0.202f, 0.946f, 0.978f, 0.995f, 42
        );

        turn.color = silver;

        stats = Label(
            t, "", 0.202f, 0.881f, 0.978f, 0.946f, 31
        );

        tracking = Label(
            t, "", 0.025f, 0.808f, 0.75f, 0.865f, 29
        );

        Btn(t, "МАРКЕР",
            0.75f, 0.81f, 0.985f, 0.86f,
            () => board.Recalibrate(), muted);

        Box("BottomPanel", t, 0, 0, 1, 0.30f, panel);

        target = Label(
            t, "", 0.02f, 0.25f, 0.98f, 0.30f, 34
        );

        log = Label(
            t, "", 0.025f, 0.179f, 0.975f, 0.25f, 28
        );

        attackButton = Btn(
            t, "АТАКА",
            0.015f, 0.095f, 0.33f, 0.173f,
            () => Command(GameCommand.Attack), accent
        );

        skillButton = Btn(
            t, "СПОСОБНОСТЬ",
            0.343f, 0.095f, 0.657f, 0.173f,
            () => Command(GameCommand.Skill), green
        );

        skillLabel = skillButton.GetComponentInChildren<Text>();

        moveButton = Btn(
            t, "ИДТИ",
            0.67f, 0.095f, 0.985f, 0.173f,
            () => Command(GameCommand.Move), muted
        );

        Btn(t, "ЖУРНАЛ",
            0.015f, 0.01f, 0.33f, 0.085f,
            () => journal.SetActive(true), muted);

        endButton = Btn(
            t, "КОНЕЦ ХОДА",
            0.343f, 0.01f, 0.985f, 0.085f,
            () => Command(GameCommand.EndTurn), accent
        );
    }

    void BuildResult()
    {
        result = Sheet("Result",safe);

        var t = result.transform;

        Trim(t,.651f);
        resultTitle = Label(
            t, "", 0.05f, 0.64f, 0.95f, 0.85f, 85
        );

        resultTitle.color = silver;

        resultText = Label(
            t, "", 0.08f, 0.39f, 0.92f, 0.62f, 42
        );

        restartButton = Btn(
            t, "ВЕРНУТЬСЯ В ЛОББИ",
            0.08f, 0.23f, 0.92f, 0.34f,
            () => game.RestartCampaign(), green
        );

        Btn(t, "ВЫЙТИ",
            0.08f, 0.09f, 0.92f, 0.20f,
            () => lan.Leave(), muted);
    }

    void BuildJournal()
    {
        journal = Sheet("Journal",safe);

        var t = journal.transform;

        Label(t, "ЖУРНАЛ БОЯ",
            0.04f, 0.90f, 0.96f, 0.99f, 55).color = silver;

        journalText = Label(
            t, "", 0.055f, 0.22f, 0.945f, 0.89f, 34,
            TextAnchor.UpperLeft
        );

        Btn(t, "ЗАКРЫТЬ",
            0.06f, 0.115f, 0.94f, 0.20f,
            () => journal.SetActive(false), green);

        Btn(t, "ПОКИНУТЬ ИГРУ",
            0.06f, 0.015f, 0.94f, 0.10f,
            () => lan.Leave(), muted);
    }

    void Command(GameCommand command)
    {
        if (!game.Available || board.Busy)
            return;

        game.Command(
            (int)command,
            board.SelectedUnit,
            board.SelectedX,
            board.SelectedY,
            game.State.revision
        );
    }

    void Show(GameObject active)
    {
        matte.SetActive(active!=battle);
        menu.SetActive(active == menu);
        lobby.SetActive(active == lobby);
        intro.SetActive(active == intro);
        battle.SetActive(active == battle);
        result.SetActive(active == result);
    }

    void Update()
    {
        if (lan == null || game == null)
            return;

        if (!game.Available)
        {
            if (!menu.activeSelf)
            {
                Show(menu);
                journal.SetActive(false);
            }

            previousScreen = (GameScreen)(-1);
            previousRevision = -1;

            if(home.activeSelf){
                seal.localRotation=Quaternion.Euler(0,0,Time.unscaledTime*2.7f);
                return;
            }
            menuStatus.text = lan.Status + "\nВаш IP: " + lan.LocalIP;

            if (!string.IsNullOrEmpty(lan.FoundIP) &&
                lastFoundIP != lan.FoundIP)
            {
                lastFoundIP = lan.FoundIP;
                ip.text = lan.FoundIP;
            }

            return;
        }

        var state = game.State;

        if (state == null)
            return;

        if (battle.activeSelf && state.screen!=GameScreen.Battle && board.Finishing){
            foreach(var bar in hearts.Values)bar.gameObject.SetActive(false);
            return;
        }
        if (battle.activeSelf && state.screen!=GameScreen.Battle && (board.Finishing || (state.revision!=previousRevision && board.root.gameObject.activeSelf && renderedFrame!=state.revision))){
            renderedFrame=state.revision;
            return;
        }
        bool changed = previousRevision != state.revision;

        if (previousScreen != state.screen)
        {
            previousScreen = state.screen;

            journal.SetActive(false);

            switch (state.screen)
            {
                case GameScreen.Lobby:
                    Show(lobby);
                    break;

                case GameScreen.Intro:
                    Show(intro);
                    break;

                case GameScreen.Battle:
                    Show(battle);
                    break;

                case GameScreen.Victory:
                case GameScreen.Defeat:
                    Show(result);
                    break;
            }

            changed = true;
        }

        previousRevision = state.revision;

        switch (state.screen)
        {
            case GameScreen.Lobby:
                RefreshLobby(state);
                break;

            case GameScreen.Intro:
                RefreshIntro(state);
                break;

            case GameScreen.Battle:
                RefreshBattle(state, changed);
                break;

            case GameScreen.Victory:
            case GameScreen.Defeat:
                RefreshResult(state);
                break;
        }
    }

    void RefreshLobby(MatchState state)
    {
        var me = state.Player(game.UserId);

        bool single=game.Solo;
        lobbyTitle.text=single?"ВЫБОР ГЕРОЯ":"СОБРАТЬ ОТРЯД";
        soloPrompt.gameObject.SetActive(single);
        soloTraits.gameObject.SetActive(single);
        players.gameObject.SetActive(!single);
        readyButton.gameObject.SetActive(!single);
        if(single){
            var bounds=(RectTransform)startButton.transform;
            bounds.anchorMin=new Vector2(.045f,.14f);
            startButton.GetComponentInChildren<Text>().text="НАЧАТЬ ПОХОД";
            restartButton.GetComponentInChildren<Text>().text="ВЫБРАТЬ ГЕРОЯ";
        }
        lobbyStatus.text = !string.IsNullOrEmpty(game.Notice)
            ? game.Notice
            : single ? "ОДИНОЧНАЯ КАМПАНИЯ" : game.Leader
                ? $"IP: {lan.LocalIP}   •   {state.players.Count}/4"
                : $"Подключено   •   {state.players.Count}/4";

        var lines = new List<string>();

        bool everyoneReady = single ? state.players.Count==1 : state.players.Count>=2;
        int bonusHP=single?Campaign.SoloHealth:0;
        int bonusAC=single?Campaign.SoloArmor:0;

        for (int i = 0; i < state.players.Count; i++)
        {
            var player = state.players[i];

            string hero = player.hero >= 0
                ? game.heroes[player.hero].title
                : "Выбирает героя";

            string role = player.client == 0 ? "Ведущий" : "Игрок " + (i + 1);

            if (player.client == game.UserId)
                role += " (вы)";

            lines.Add(
                role + " — " + hero +
                (player.ready ? " · ГОТОВ" : "")
            );

            if (!player.ready || player.hero < 0)
                everyoneReady = false;
        }

        players.text = string.Join("\n", lines);

        for (int i = 0; i < heroButtons.Length; i++)
        {
            int hero = i;

            bool occupied = state.players.Exists(
                p => p.hero == hero && p.client != game.UserId
            );

            heroButtons[i].interactable = !occupied;

            var face=heroButtons[i].GetComponent<GothicSeal>();
            Color tone=me!=null && me.hero==i?green:muted;
            if(face.stone!=tone){
                face.stone=tone;face.SetVerticesDirty();
            }
            var h=game.heroes[i];
            cards[i].text=$"HP {h.hp+bonusHP}    AC {h.ac+bonusAC}";
        }

        readyButton.interactable = me != null && me.hero >= 0;

        readyLabel.text = me != null && me.ready
            ? "ОТМЕНИТЬ"
            : "ГОТОВ";

        startButton.gameObject.SetActive(game.Leader);
        startButton.interactable = everyoneReady;

        if (me != null && me.hero >= 0)
        {
            var hero = game.heroes[me.hero];

            heroDescription.text =
                $"{hero.title}   HP {hero.hp+bonusHP}   AC {hero.ac+bonusAC}   " +
                $"d{hero.damageDie}+3   Дальность {hero.range}\n" +
                $"{hero.skill}: " + (single && hero.id==1 ? "2d6+4 урона огненной волной" : hero.Description());
        }
        else
        {
            heroDescription.text = single ? "Коснись карточки, чтобы увидеть способность" : "Выберите свободного героя";
        }
    }

    void RefreshIntro(MatchState state)
    {
        introTitle.text = Campaign.Title(state.level);
        introStory.text = Campaign.Story(state.level);
        objective.text = Campaign.Objective(state.level);

        beginButton.gameObject.SetActive(game.Leader);

        introStatus.text = game.Leader
            ? "Положите маркер на ровный стол."
            : "Ожидаем ведущего...";
    }

    void RefreshBattle(MatchState state, bool changed)
    {
        var actor = state.Active();

        if (actor == null)
            return;

        var me = state.units.Find(
            u => !u.enemy && u.owner == game.UserId
        );

        float age=Time.time-board.RollTime;
        die.gameObject.SetActive(state.fxRoll>0 && age>=0 && age<2.1f);
        if(die.gameObject.activeSelf){
            float p=Mathf.Clamp01(age/.39f);
            die.localRotation=Quaternion.Euler(0,0,360*(1-p)*(1-p));
            die.localScale=Vector3.one*(1+.2f*Mathf.Sin(p*Mathf.PI));
            roll.text=p>=1?state.fxRoll.ToString():"d20";
            roll.color=p>=1 && state.fxRoll==20?silver:Color.white;
        }
        if(me!=null){
            portrait.texture=icons[me.kind];
            life.anchorMax=new Vector2((float)board.DisplayHP(me)/me.maxHP,1);
        }
        foreach(var pair in hearts){
            var u=state.Find(pair.Key);
            var bar=pair.Value;
            bool show=board.IsReady && u!=null && board.DisplayHP(u)>0 && !(board.Busy && state.fxType=="heal" && (u.id==state.fxSource || u.id==state.fxTarget));
            if(show){
                var pos=board.arCamera.WorldToScreenPoint(board.LabelPoint(u));
                RectTransformUtility.ScreenPointToLocalPointInRectangle(safe,pos,null,out var pt);
                float y=(pt.y-safe.rect.yMin)/safe.rect.height;
                show=pos.z>0 && y>.323f && y<.791f;
                bar.anchoredPosition=pt-safe.rect.min;
                hpLabels[pair.Key].text=board.DisplayHP(u)+"/"+u.maxHP;
                hpLabels[pair.Key].color=u.enemy?new Color32(255,148,133,255):new Color32(108,255,194,255);
            }
            if(bar.gameObject.activeSelf!=show)bar.gameObject.SetActive(show);
        }
        bool mine = !actor.enemy && actor.owner == game.UserId;

        string phase = state.level == 3
            ? " • Фаза " + state.bossPhase
            : "";

        turn.text =
            $"Ур. {state.level} • Раунд {state.round}{phase} • " +
            (mine ? "ВАШ ХОД" : actor.title);

        stats.text = me == null
            ? ""
            : $"{me.title}: HP {board.DisplayHP(me)}/{me.maxHP}   AC {me.ac}\n" +
              $"Движение: {(me.moved ? "нет" : "3")}   " +
              $"Действие: {(me.acted ? "нет" : "1")}";

        tracking.text = board.IsTracking
            ? "Маркер найден"
            : board.IsReady
                ? "Поле зафиксировано"
                : "Наведите камеру на маркер";

        tracking.color = board.IsTracking ? Color.green : silver;

        var selected = state.Find(board.SelectedUnit);

        if (!string.IsNullOrEmpty(game.Notice))
        {
            target.text = game.Notice;
        }
        else if (selected != null && selected.hp > 0)
        {
            target.text =
                $"{selected.title}   HP {board.DisplayHP(selected)}/{selected.maxHP}   " +
                $"AC {selected.ac}   Расст. {Combat.Distance(actor, selected)}";
        }
        else if (board.SelectedX >= 0)
        {
            target.text =
                $"Клетка {board.SelectedX + 1}:{board.SelectedY + 1}";
        }
        else
        {
            target.text = "Коснитесь цели или свободной клетки";
        }

        bool canPlay = mine && board.IsReady && !board.Busy;

        attackButton.interactable = canPlay &&
                                    !actor.acted &&
                                    selected != null &&
                                    selected.enemy;

        skillButton.interactable = canPlay &&
                                   !actor.acted &&
                                   actor.cooldown == 0 &&
                                   selected != null;

        moveButton.interactable = canPlay &&
                                  !actor.moved &&
                                  board.SelectedX >= 0 &&
                                  selected == null;

        endButton.interactable = mine && !board.Busy;

        skillLabel.text = mine && actor.cooldown > 0
            ? "ОТКАТ: " + actor.cooldown
            : mine
                ? game.heroes[actor.kind].skill.ToUpper()
                : "СПОСОБНОСТЬ";

        if (changed) queuedLog=true;
        if (queuedLog && !board.Casting)
        {
            queuedLog=false;
            int count = state.logs.Count;

            log.text = count switch
            {
                0 => "",
                1 => state.logs[0],
                _ => state.logs[count - 2] + "\n" +
                     state.logs[count - 1]
            };

            journalText.text = string.Join("\n\n", state.logs);
        }
    }

    void RefreshResult(MatchState state)
    {
        bool victory = state.screen == GameScreen.Victory;

        resultTitle.text = victory ? "ПОБЕДА" : "ПОРАЖЕНИЕ";

        resultTitle.color = victory ? silver : new Color(1f, 0.4f, 0.4f);

        resultText.text = victory
            ? "Чёрный колокол уничтожен.\n\nКампания завершена."
            : state.logs.Count > 0
                ? state.logs[state.logs.Count - 1]
                : "Отряд пал.";

        restartButton.gameObject.SetActive(game.Leader);
    }
}
