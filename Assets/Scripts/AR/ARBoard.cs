// Assets/Scripts/AR/ARBoard.cs
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

[DefaultExecutionOrder(-20)]
public class ARBoard : MonoBehaviour
{
    public ARTrackedImageManager images;
    public ARRaycastManager raycasts;
    public Transform root;
    public Camera arCamera;

    public GameObject[] models;

    public Material tileA;
    public Material tileB;
    public Material selectedMaterial;
    public Material activeMaterial;

    public GameServer game;
    public GameUI ui;

    public const float CellSize = 0.045f;
    public const int Size = 7;

    public bool IsReady { get; private set; }
    public bool IsTracking { get; private set; }

    public int SelectedX { get; private set; } = -1;
    public int SelectedY { get; private set; } = -1;
    public int SelectedUnit { get; private set; } = -1;

    readonly Renderer[,] tiles = new Renderer[Size, Size];

    readonly Dictionary<int, UnitVisual> visuals = new();
    readonly Dictionary<int, int> previousHP = new();

    readonly List<ARRaycastHit> hits = new();
    readonly List<RaycastResult> uiHits = new();

    int renderedRevision = -1;
    int previousLevel = -1;

    SpellStage spells;
    float busyUntil, impactAt;
    readonly Dictionary<int,int> delayedHP=new Dictionary<int,int>();
    public bool Busy => Time.time < busyUntil;
    public bool Casting => Time.time < impactAt;
    public int DisplayHP(UnitData u) =>
        Casting && delayedHP.TryGetValue(u.id,out int old) ? old : u.hp;

    public Vector3 LabelPoint(UnitData u)
    {
        Vector3 p=visuals.TryGetValue(u.id,out var model) && model ? model.transform.localPosition : Cell(u.x,u.y);
        return root.TransformPoint(p+Vector3.up*(u.kind==8?.083f:.058f));
    }

    void Awake()
    {
#if !UNITY_EDITOR
        Debug.developerConsoleEnabled = false;
        Debug.developerConsoleVisible = false;
#endif
        root.localScale = Vector3.one;
        root.gameObject.SetActive(false);

        CreateGrid();
    }

    Transform hall;
    int serial;
    float linger;
    AudioSource sounds;
    readonly AudioClip[] audioBank=new AudioClip[4];
    public bool Finishing => Time.time < linger;
    public float RollTime {get;private set;}=-10;
    void CreateGrid()
    {
        sounds=gameObject.AddComponent<AudioSource>();
        sounds.spatialBlend=0;
        var effects=new GameObject("Battle effects");
        effects.transform.SetParent(root,false);
        spells=effects.AddComponent<SpellStage>();
        spells.Init(arCamera,sounds);
        for(int i=0;i<4;i++){
            int length=i==3?26460:11025;
            var data=new float[length];
            var rng=new System.Random(101);
            for(int j=0;j<length;j++){
                float t=j/22050f;
                float key=i==0?130:i==1?520:i==2?790:191;
                float wave=2*Mathf.PI*t*key;
                float tone=Mathf.Sin(wave)+.46f*Mathf.Sin(wave*2.013f)+.23f*Mathf.Sin(wave*3.47f);
                if(i==0)tone=tone*.55f+(float)(rng.NextDouble()*2-1);
                data[j]=.18f*tone*Mathf.Exp(-t*(i==0?21:i==3?4:9))*Mathf.Min(1,t*280);
            }
            audioBank[i]=AudioClip.Create("Bell"+i,length,1,22050,false);
            audioBank[i].SetData(data,0);
        }
        for(int x=0;x<Size;x++)for(int y=0;y<Size;y++){
            var tile=Token(root,PrimitiveType.Cube,activeMaterial);
            tile.localPosition=Cell(x,y)-Vector3.up*.00076f;
            tile.localScale=new Vector3(.91f,.007f,.91f)*CellSize;
            tiles[x,y]=tile.GetComponent<Renderer>();
            tiles[x,y].enabled=false;
        }
    }

    void OnDestroy()
    {
        foreach(var clip in audioBank)if(clip)Destroy(clip);
    }

    Transform Token(Transform parent,PrimitiveType type, Material material)
    {
        var obj=GameObject.CreatePrimitive(type);
        Destroy(obj.GetComponent<Collider>());
        obj.GetComponent<Renderer>().sharedMaterial=material;
        obj.transform.SetParent(parent,false);
        return obj.transform;
    }


    public static Vector3 Cell(int x, int y)
    {
        return new Vector3(
            (x - 3) * CellSize,
            0.002f,
            (y - 3) * CellSize
        );
    }

    void Update()
    {
        TrackMarker();

        bool playing = game != null &&
                       game.State != null &&
                       game.State.screen == GameScreen.Battle;

        if(game==null || game.State==null)return;
        var state=game.State;
        if(state.screen==GameScreen.Lobby)
        {
            previousLevel=-1;
            linger=busyUntil=impactAt=0;
        }
        bool ending=!playing && state.screen!=GameScreen.Lobby && root.gameObject.activeSelf &&
            state.revision!=renderedRevision && state.fxSerial!=serial && state.units.Count>0;
        root.gameObject.SetActive(IsReady && (playing || ending || Finishing));
        if(!root.gameObject.activeSelf)return;

        if((playing || ending) && renderedRevision!=state.revision)RefreshModels();
        if(ending)linger=Mathf.Max(busyUntil,Time.time+.62f);
        if(playing&&!Busy)ReadTap();
    }

    void TrackMarker()
    {
        IsTracking = false;

        foreach (var image in images.trackables)
        {
            if (image.referenceImage.name != "BoardMarker" ||
                image.trackingState != TrackingState.Tracking)
                continue;

            IsTracking = true;

            if (!IsReady)
            {
                root.SetPositionAndRotation(
                    image.transform.position,
                    image.transform.rotation
                );

                IsReady = true;

                Debug.Log("[AR_DEBUG] Маркер найден.");
            }
            else
            {
                float t = 1f - Mathf.Exp(-15f * Time.deltaTime);

                root.position = Vector3.Lerp(
                    root.position,
                    image.transform.position,
                    t
                );

                root.rotation = Quaternion.Slerp(
                    root.rotation,
                    image.transform.rotation,
                    t
                );
            }

            break;
        }

        if (ARSession.state != ARSessionState.SessionTracking)
            IsReady = false;
    }

    public void Recalibrate()
    {
        IsReady = false;
        IsTracking = false;

        ClearSelection();

        Debug.Log("[AR_DEBUG] Повторная калибровка.");
    }

    public void ClearSelection()
    {
        SelectedX = -1;
        SelectedY = -1;
        SelectedUnit = -1;

        RefreshTiles();
    }

    void ReadTap()
    {
        Vector2 point;

        if (Touchscreen.current != null &&
            Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            point = Touchscreen.current.primaryTouch.position.ReadValue();
        }
        else if (Mouse.current != null &&
                 Mouse.current.leftButton.wasPressedThisFrame)
        {
            point = Mouse.current.position.ReadValue();
        }
        else
        {
            return;
        }

        if (EventSystem.current != null)
        {
            var pointer = new PointerEventData(EventSystem.current)
            {
                position = point
            };

            uiHits.Clear();

            EventSystem.current.RaycastAll(pointer, uiHits);

            if (uiHits.Count > 0)
                return;
        }

        // Pick the visible miniature first. Its head can project onto the next tile.
        var aim=arCamera.ScreenPointToRay(point);
        var localRay=new Ray(root.InverseTransformPoint(aim.origin),root.InverseTransformDirection(aim.direction));
        float nearest=float.MaxValue;
        UnitData picked=null;
        foreach(var u in game.State.units)
        {
            if(u.hp<=0)continue;
            float scale=u.kind==8?1.32f:1f;
            var box=new Bounds(Cell(u.x,u.y)+Vector3.up*CellSize*.53f*scale,
                new Vector3(.56f,1.06f,.49f)*CellSize*scale);
            if(box.IntersectRay(localRay,out float distanceToModel) && distanceToModel<nearest){
                nearest=distanceToModel;
                picked=u;
            }
        }
        if(picked!=null){
            SelectedUnit=picked.id;
            SelectedX=picked.x;
            SelectedY=picked.y;
            RefreshTiles();
            return;
        }

        Vector3 world;

        hits.Clear();

        if (raycasts.Raycast(
                point, hits, TrackableType.PlaneWithinPolygon) &&
            Mathf.Abs(root.InverseTransformPoint(
                hits[0].pose.position).y) < 0.035f)
        {
            world = hits[0].pose.position;
        }
        else
        {
            var plane = new Plane(root.up, root.position);
            var ray = arCamera.ScreenPointToRay(point);

            if (!plane.Raycast(ray, out float distance))
                return;

            world = ray.GetPoint(distance);
        }

        Vector3 local = root.InverseTransformPoint(world);

        int x = Mathf.RoundToInt(local.x / CellSize) + 3;
        int y = Mathf.RoundToInt(local.z / CellSize) + 3;

        if (x < 0 || x >= Size || y < 0 || y >= Size)
            return;

        SelectedX = x;
        SelectedY = y;

        var unit = game.State.At(x, y);

        SelectedUnit = unit != null ? unit.id : -1;

        RefreshTiles();

        Debug.Log($"[AR_DEBUG] Клетка {x},{y}, цель {SelectedUnit}");
    }

    void RefreshModels()
    {
        var state = game.State;

        if (state.screen==GameScreen.Battle && (previousLevel != state.level || !hall || state.fxSerial<serial))
        {
            foreach(var item in visuals.Values)if(item)Destroy(item.gameObject);
            visuals.Clear();
            previousHP.Clear();
            RollTime=-10;
            spells.ResetStage();
            previousLevel=state.level;
            if(hall)Destroy(hall.gameObject);
            hall=BellArt.Make("Hall"+(state.level-1),root,CellSize);
            serial=state.fxSerial;
            ClearSelection();
            sounds.PlayOneShot(audioBank[3],.62f);
        }

        renderedRevision=state.revision;
        bool action=serial!=state.fxSerial;
        serial=state.fxSerial;
        delayedHP.Clear();
        var alive=new HashSet<int>();
        float lead=0;
        foreach(var u in state.units)
        {
            if(u.hp>0)alive.Add(u.id);
            if(!visuals.TryGetValue(u.id,out var visual))
            {
                if(u.hp<=0)continue;
                var instance=new GameObject(u.title);
                instance.transform.SetParent(root,false);
                instance.transform.localPosition=Cell(u.x,u.y);
                visual=instance.AddComponent<UnitVisual>();
                visual.Init(u);
                visuals.Add(u.id,visual);
            }
            lead=Mathf.Max(lead,visual.WalkTo(Cell(u.x,u.y)));
        }

        float wait=lead;
        busyUntil=Time.time+lead;
        var actor=state.Find(state.fxSource);
        var victim=state.Find(state.fxTarget);
        if(action && actor!=null && victim!=null && visuals.TryGetValue(actor.id,out var source))
        {
            SpellBeat beat=SpellBeat.Read(state);
            Vector3 from=Cell(actor.x,actor.y),to=Cell(victim.x,victim.y);
            source.Perform(to,beat,lead);
            spells.Cast(beat,from,to,source.Heading,lead);
            RollTime=Time.time+lead;
            wait=lead+beat.Contact;
            busyUntil=Time.time+lead+beat.end;
        }
        else action=false;
        impactAt=Time.time+wait;

        foreach(var u in state.units)
        {
            if(!visuals.TryGetValue(u.id,out var visual))continue;
            if(u.kind==8 && state.bossPhase==2)visual.PhaseTwo(wait);
            if(previousHP.TryGetValue(u.id,out int before)&&before!=u.hp)
            {
                delayedHP[u.id]=before;
                visual.Hit(u.hp-before,wait);
                if(action && u.id!=state.fxTarget)spells.Secondary(Cell(u.x,u.y),u.hp>before);
            }
            previousHP[u.id]=u.hp;
        }
        var removed=new List<int>();
        foreach(var pair in visuals)
        {
            if(alive.Contains(pair.Key))continue;
            pair.Value.Die(wait);
            removed.Add(pair.Key);
            busyUntil=Mathf.Max(busyUntil,Time.time+wait+.61f);
        }
        foreach(int id in removed)
        {
            visuals.Remove(id);
            previousHP.Remove(id);
        }

        if (SelectedUnit >= 0)
        {
            var selected = state.Find(SelectedUnit);

            if (selected == null || selected.hp <= 0)
            {
                ClearSelection();
            }
            else
            {
                SelectedX = selected.x;
                SelectedY = selected.y;
            }
        }

        RefreshTiles();
    }

    void RefreshTiles()
    {
        var active = game != null && game.State != null
            ? game.State.Active()
            : null;

        for (int x = 0; x < Size; x++)
        {
            for (int y = 0; y < Size; y++)
            {
                if (tiles[x, y] == null)
                    continue;

                bool turn=active!=null && active.x==x && active.y==y;
                tiles[x,y].enabled=turn || (SelectedX==x && SelectedY==y);
                Material material = activeMaterial;

                if (active != null && active.x == x && active.y == y)
                    material = activeMaterial;

                if (SelectedX == x && SelectedY == y)
                    material = selectedMaterial;

                tiles[x, y].sharedMaterial = material;
            }
        }
    }
}
