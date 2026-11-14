using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Fusion;
using Fusion.Photon.Realtime;
using Fusion.Sockets;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>One runner per process, reliable preparation and Host-authoritative gameplay loading.</summary>
public sealed class OnlineSessionController : MonoBehaviour, INetworkRunnerCallbacks
{
    public static OnlineSessionController Instance { get; private set; }
    public NetworkRunner Runner { get; private set; }
    public OnlinePreparationSnapshot Snapshot { get; private set; }
    public OnlinePreparationState Authority { get; private set; }
    public string Notice { get; private set; } = "Crea una sala o introduce su código.";
    public string RoomCode { get; private set; } = "";
    public bool Busy { get; private set; }
    public bool IsHost => Runner != null && Runner.IsRunning && Runner.IsServer;
    public double NetworkTime => Runner != null && Runner.IsRunning ? Runner.SimulationTime : 0;
    public bool Closing => closing;
    public int InputsSubmitted {get;private set;}
    public int LoadedPeerCount=>loadedSeats.Count;
    public bool GameplayRequested { get; private set; }
    public bool LoadingPreparation {get;private set;}
    public GameMaps.Choice MapChoice {get;private set;}
    public int Map {get;private set;}
    public string PreviousLayout {get;private set;}="";
    public string PreviousCode {get;private set;}="";
    public void RememberLayout(string layout,string code){PreviousLayout=layout;PreviousCode=code;}
    public void WorldFailed(string reason){if(IsHost)shutdownWanted="No se pudo preparar "+GameMaps.Name(Map)+": "+reason;}
    public void ContinueOnlineSeries()
    {
        if(!IsHost||LoadingPreparation)return;
        bool next=Authority.Series.Current==SeriesState.Phase.FinalResult?Authority.PrepareNewSeries(DrawRole):Authority.PrepareFollowingRound(DrawRole);
        if(!next)return;
        GameplayRequested=false;LoadingPreparation=true;loadedSeats.Clear();GetComponent<OnlinePlayerInput>().ResetGameplay();Publish();
        foreach(var trap in FindObjectsByType<OnlineTrap>())if(trap.Object!=null&&trap.Object.IsValid)Runner.Despawn(trap.Object);
        foreach(var actor in FindObjectsByType<OnlineActor>())if(actor.Object!=null&&actor.Object.IsValid)Runner.Despawn(actor.Object);
        if(OnlineRound.Instance!=null&&OnlineRound.Instance.Object.IsValid)Runner.Despawn(OnlineRound.Instance.Object);
        Runner.LoadScene(SceneRef.FromIndex(SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/RoleAssignmentScene.unity")),LoadSceneMode.Single);
    }
    public bool PreparationOnlyForTests { get; set; }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    public static Func<int> TestRoleDraw;
#endif
    private readonly HashSet<int> loadedSeats=new();
    public PlayerRef PlayerForSeat(int seat) => seats.First(p=>p.Value==seat).Key;
    public void BeginGameplay()
    {
        if(PreparationOnlyForTests || !IsHost || GameplayRequested || Snapshot?.stage!=OnlinePreparationState.Stage.Prepared)return;
        GameplayRequested=true;loadedSeats.Clear();
        Runner.LoadScene(SceneRef.FromIndex(SceneUtility.GetBuildIndexByScenePath(GameMaps.Path(Map))),LoadSceneMode.Single);
    }
    private readonly Dictionary<PlayerRef, int> seats = new();
    private readonly Dictionary<PlayerRef, double> lastMessage = new();
    private readonly Dictionary<PlayerRef, int> messageCount = new();
    private readonly Dictionary<PlayerRef, double> joinedAt = new();
    private CancellationTokenSource cancellation;
    private Task startTask;
    private bool closing, returnRequested;
    private string playerName, shutdownWanted;
    private int revision, sequence;
    private double nextHello,nextWorldReady;
    private const string Token = "IRTB-MAPS-4";

    public static OnlineSessionController Open()
    {
        if (Instance == null) new GameObject("Online session coordinator").AddComponent<OnlineSessionController>();
        Instance.GetComponent<OnlineLobbyView>().Open(); return Instance;
    }
    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this; DontDestroyOnLoad(gameObject);
        gameObject.AddComponent<OnlineLobbyView>();
        gameObject.AddComponent<OnlinePreparationFlow>();
        gameObject.AddComponent<OnlinePlayerInput>();
        gameObject.AddComponent<OnlineDiagnostics>();
    }
    public Task Connect(bool host, string code, string name, string region, GameMaps.Choice mapChoice=GameMaps.Choice.Mansion)
    {
        if (Busy || closing || Runner != null || LocalStartFlow.Instance != null) return Task.CompletedTask;
        code = (code ?? "").Trim().ToUpperInvariant();
        region = (region ?? "").Trim().ToLowerInvariant();
        if (!host && !System.Text.RegularExpressions.Regex.IsMatch(code, "^[A-Z2-9]{6}$"))
        { Notice = "Escribe el código de seis caracteres."; return Task.CompletedTask; }
        if (!new[] { "sa", "us", "usw", "eu", "asia", "jp", "au" }.Contains(region))
        { Notice = "Elige la misma región en ambos equipos: sa, us, usw, eu, asia, jp o au."; return Task.CompletedTask; }
        if(host) { MapChoice=mapChoice;Map=GameMaps.Resolve(mapChoice,()=>UnityEngine.Random.Range(0,2)); }
        startTask = ConnectCore(host, code, name, region); return startTask;
    }
    private async Task ConnectCore(bool host, string code, string name, string region)
    {
        Busy = true; shutdownWanted = null; Snapshot = null; Authority = host ? new OnlinePreparationState() : null;
        seats.Clear(); lastMessage.Clear(); messageCount.Clear(); joinedAt.Clear(); revision = 0; sequence = 0;
        playerName = OnlinePreparationState.CleanName(name, host ? 1 : 2);
        RoomCode = host ? Guid.NewGuid().ToString("N").Substring(0, 6).ToUpperInvariant().Replace('0', 'Z').Replace('1', 'Y') : code;
        cancellation = new CancellationTokenSource();
        var go = new GameObject("Fusion online runner"); DontDestroyOnLoad(go);
        var runner = go.AddComponent<NetworkRunner>(); Runner = runner;
        runner.ProvideInput = true; runner.AddCallbacks(this);
        var sceneManager=go.AddComponent<NetworkSceneManagerDefault>();
        var provider=go.AddComponent<NetworkObjectProviderDefault>();

        Notice = host ? "Creando sala…" : "Conectando a la sala…";
        bool success = false;
        try
        {
            var settings = PhotonAppSettings.Global.AppSettings.GetCopy();
            settings.FixedRegion = region; settings.AppVersion = Token;
            var result = await runner.StartGame(new StartGameArgs {
                GameMode = host ? GameMode.Host : GameMode.Client, SessionName = RoomCode,
                PlayerCount = 2, IsVisible = false, IsOpen = true, EnableClientSessionCreation = false,
                CustomPhotonAppSettings = settings, ConnectionToken = Encoding.UTF8.GetBytes(Token),
                SceneManager=sceneManager,ObjectProvider=provider,Config=OnlineDiagnostics.Configuration(),
                StartGameCancellationToken = cancellation.Token
            });
            success = result.Ok && !cancellation.IsCancellationRequested;
            if (!success) Notice = "No se pudo conectar: " + result.ShutdownReason + ". Revisa código, región o sala llena.";
            else
            {
                Resources.Load<OnlineActorCatalog>("OnlineActorCatalog").Register(runner);
                Notice = "Conectado · " + region + " · sala " + RoomCode;
                if (host)
                {
                    seats[runner.LocalPlayer] = 1;
                    Authority.Join(1, playerName, DrawRole); Publish();
                }
                else Send("hello");
            }
        }
        catch (Exception e) { Notice = cancellation.IsCancellationRequested ? "Conexión cancelada." : "Error de conexión: " + e.GetType().Name; }
        finally
        {
            if (!success)
            {
                try { if (runner != null) await runner.Shutdown(); } catch (Exception) { /* Failure already reported. */ }
                if (go != null) Destroy(go);
                Runner = null; Authority = null; Snapshot = null; seats.Clear();
            }
            Busy = false;
        }
    }
    private static int DrawRole()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if(TestRoleDraw!=null)return TestRoleDraw();
#endif
        return UnityEngine.Random.Range(1,3);
    }
    public async Task Leave(bool returnToMenu = false)
    {
        returnRequested |= returnToMenu;
        if (closing) return;
        closing = true; cancellation?.Cancel();
        GetComponent<OnlinePlayerInput>().ResetGameplay();
        if (startTask != null) { try { await startTask; } catch (Exception) { } }
        var runner = Runner; Runner = null;
        if (runner != null)
        {
            try { await runner.Shutdown(); } catch (Exception) { }
            if (runner != null) Destroy(runner.gameObject);
        }
        cancellation?.Dispose(); cancellation = null;
        GameplayRequested=false;LoadingPreparation=false;PreviousLayout=PreviousCode="";loadedSeats.Clear();GetComponent<OnlinePlayerInput>().Actor=null;
        Authority = null; Snapshot = null; seats.Clear(); joinedAt.Clear(); lastMessage.Clear(); shutdownWanted = null;
        Notice = "Sesión cerrada. Puedes crear o unirte a otra sala.";
        closing = false;
        if (returnRequested)
        {
            returnRequested = false;
            GetComponent<OnlineLobbyView>().Hide();
            if (SceneManager.GetActiveScene().name != "MainMenuScene")
            { var operation=SceneManager.LoadSceneAsync("MainMenuScene"); while(!operation.isDone)await Task.Yield(); }
        }
    }
    private void Update()
    {
        if (closing || Busy) return;
        if (shutdownWanted != null)
        {
            string reason = shutdownWanted; shutdownWanted = null;
            CloseAfterFailure(reason); return;
        }
        if (Runner == null || !Runner.IsRunning) return;
        if (IsHost)
        {
            foreach (var entry in joinedAt)
                if (Time.realtimeSinceStartupAsDouble - entry.Value > 15 && seats.TryGetValue(entry.Key, out int seat) && !Authority.Connected(seat))
                { shutdownWanted = "El segundo jugador no completó la identificación."; return; }
            if (Authority.Advance(NetworkTime)) Publish();
        }
        else if (Snapshot == null && Time.realtimeSinceStartupAsDouble >= nextHello)
        { nextHello = Time.realtimeSinceStartupAsDouble + 1; Send("hello"); }
        // Scene replication can overtake a preparation snapshot on another channel.
        // Retry with the latest epoch until the Host's spawned actors acknowledge arrival.
        if(!IsHost && GameplayRequested && Snapshot?.stage==OnlinePreparationState.Stage.Prepared
            && OnlineWorld.Instance!=null && !OnlineWorld.Instance.Bound && Time.realtimeSinceStartupAsDouble>=nextWorldReady)
        {nextWorldReady=Time.realtimeSinceStartupAsDouble+1;Send("world-ready");}
    }
    private async void CloseAfterFailure(string reason)
    {
        await Leave(GameplayRequested); Notice = reason + " Sesión cerrada sin registrar victorias.";
        GetComponent<OnlineLobbyView>().Open();
    }
    public void AcknowledgeCeremony() => Send("ceremony");
    public void ConfirmReady(int profile = -1) => Send("ready", profile);
    private void Send(string kind, int profile = -1)
    {
        if (Runner == null || !Runner.IsRunning || closing) return;
        var message = new OnlinePreparationMessage { kind = kind, name = playerName, profile = profile, epoch = Snapshot?.epoch ?? 0 };
        if (IsHost) Receive(Runner.LocalPlayer, message);
        else Runner.SendReliableDataToServer(ReliableKey.FromInts(1, ++sequence, 0, 0), Encoding.UTF8.GetBytes(JsonUtility.ToJson(message)));
    }
    private void Receive(PlayerRef sender, OnlinePreparationMessage message)
    {
        if (!IsHost || Authority == null || message == null || message.protocol != OnlinePreparationMessage.Protocol || !seats.TryGetValue(sender, out int seat)) return;
        if(message.kind=="world-ready") { if(message.epoch==Authority.Epoch)MarkWorldReady(seat);return; }
        bool changed = message.kind switch {
            "hello" => Authority.Join(seat, message.name, DrawRole),
            "ceremony" => Authority.Acknowledge(seat, message.epoch),
            "ready" => Authority.Confirm(seat, message.epoch, message.profile, NetworkTime),
            _ => false
        };
        if (changed || message.kind == "hello") Publish();
    }
    private OnlinePreparationSnapshot MakeSnapshot(int seat) => new() {
        map=Map,mapChoice=(int)MapChoice,
        revision = revision, epoch = Authority.Epoch, seat = seat, round = Authority.Series.Round,
        survivor = Authority.Series.SurvivorPlayer, previousSurvivor=Authority.Series.Round==2&&Authority.Series.Results.Count>0?Authority.Series.Results[0].SurvivorPlayer:0, stage = Authority.Current, startsAt = Authority.StartsAt,
        nameA = Authority.Name(1), nameB = Authority.Name(2), connectedA = Authority.Connected(1), connectedB = Authority.Connected(2),
        acknowledgedA = Authority.Acknowledged(1), acknowledgedB = Authority.Acknowledged(2),
        readyA = Authority.Ready(1), readyB = Authority.Ready(2), profileA = Authority.Profile(1), profileB = Authority.Profile(2)
    };
    private void Publish()
    {
        revision++;
        foreach (var pair in seats)
        {
            var snapshot = MakeSnapshot(pair.Value);
            if (pair.Key == Runner.LocalPlayer) Snapshot = snapshot;
            else Runner.SendReliableDataToPlayer(pair.Key, ReliableKey.FromInts(2, ++sequence, 0, 0), Encoding.UTF8.GetBytes(JsonUtility.ToJson(snapshot)));
        }
        // Capacity enforces two players. Keep the room joinable so a third gets an explicit full-room response.
    }
    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
    {
        if (runner != Runner || !runner.IsServer || Authority == null) return;
        seats[player] = player == runner.LocalPlayer ? 1 : 2;
        joinedAt[player] = Time.realtimeSinceStartupAsDouble;
    }
    public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
    { if (runner == Runner && !closing) shutdownWanted = "Un jugador abandonó la sesión."; }
    public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token)
    {
        if (!closing && seats.Count < 2 && Encoding.UTF8.GetString(token ?? Array.Empty<byte>()) == Token && Authority?.Current == OnlinePreparationState.Stage.Lobby) request.Accept();
        else request.Refuse();
    }
    public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ArraySegment<byte> data)
    {
        if (runner != Runner || closing || data.Count == 0 || data.Count > 4096) return;
        try
        {
            string json = Encoding.UTF8.GetString(data.Array, data.Offset, data.Count);
            if (runner.IsServer)
            {
                double now = Time.realtimeSinceStartupAsDouble;
                if (!lastMessage.TryGetValue(player, out double last) || now-last>=1)
                { lastMessage[player]=now;messageCount[player]=0; }
                if(++messageCount[player]>20)return;
                Receive(player, JsonUtility.FromJson<OnlinePreparationMessage>(json));
            }
            else
            {
                var state = JsonUtility.FromJson<OnlinePreparationSnapshot>(json);
                if (state != null && state.protocol == OnlinePreparationMessage.Protocol && GameMaps.Valid(state.map) && state.mapChoice>=0 && state.mapChoice<=2 && state.seat == 2 && (Snapshot == null || state.revision > Snapshot.revision))
                {
                    if(GameplayRequested&&state.stage==OnlinePreparationState.Stage.Ceremony){LoadingPreparation=true;GameplayRequested=false;GetComponent<OnlinePlayerInput>().ResetGameplay();}
                    Map=state.map;MapChoice=(GameMaps.Choice)state.mapChoice;Snapshot=state;
                }
            }
        }
        catch (ArgumentException exception) { Notice = "Mensaje de preparación inválido rechazado.";Debug.LogException(exception); }
    }
    public void OnShutdown(NetworkRunner runner, ShutdownReason reason)
    { if (runner == Runner && !closing && !Busy) shutdownWanted = "Conexión finalizada: " + reason + "."; }
    public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason)
    { if (runner == Runner && !closing && !Busy) shutdownWanted = "Conexión perdida: " + reason + "."; }
    public void OnConnectFailed(NetworkRunner runner, NetAddress address, NetConnectFailedReason reason) { Notice = "No se pudo conectar: " + reason; }
    public void OnConnectedToServer(NetworkRunner runner) { }
    public void OnInput(NetworkRunner runner, NetworkInput input) { if(GameplayRequested){InputsSubmitted++;input.Set(GetComponent<OnlinePlayerInput>().Read());} }
    public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
    public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }
    public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
    public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessions) { }
    public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
    public void OnHostMigration(NetworkRunner runner, HostMigrationToken token) { shutdownWanted = "El Host se desconectó. Migración no implementada en este bloque."; }
    public void OnSceneLoadDone(NetworkRunner runner)
    {
        if(runner==Runner&&SceneManager.GetActiveScene().name=="RoleAssignmentScene"){GameplayRequested=false;LoadingPreparation=false;GetComponent<OnlinePlayerInput>().ResetGameplay();return;}
        var scene=SceneManager.GetSceneByName(GameMaps.SceneName(Map));
        Debug.Log("ONLINE SCENE DONE requested="+GameplayRequested+" scene="+scene.name+" loaded="+scene.isLoaded+" mode="+runner.Config.PeerMode);
        if(runner!=Runner || !scene.isLoaded || !GameplayRequested)return;
        if(OnlineWorld.Instance==null) { var root=new GameObject("Online authored world adapter");SceneManager.MoveGameObjectToScene(root,scene);root.AddComponent<OnlineWorld>().Prepare(scene); }
        if(IsHost)MarkWorldReady(1);else Send("world-ready");
    }
    private void MarkWorldReady(int seat)
    { Debug.Log("ONLINE WORLD READY seat="+seat+" requested="+GameplayRequested+" stage="+Snapshot?.stage); if(!GameplayRequested || Snapshot?.stage!=OnlinePreparationState.Stage.Prepared)return;loadedSeats.Add(seat);if(loadedSeats.Count==2)OnlineWorld.Instance.SpawnActors(); }
    public void OnSceneLoadStart(NetworkRunner runner)
    {
        if(runner!=Runner||Snapshot==null)return;
        LoadingPreparation=Snapshot.stage==OnlinePreparationState.Stage.Ceremony;
        GameplayRequested=!LoadingPreparation;
    }
    private void OnDestroy() { if (Instance == this) { cancellation?.Cancel(); Instance = null; } }
}
