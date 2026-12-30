using System.Collections.ObjectModel;
using System.Security.Cryptography;
using Archipelago.MultiClient.Net;
using Archipelago.MultiClient.Net.DataPackage;
using Archipelago.MultiClient.Net.Enums;
using Archipelago.MultiClient.Net.Helpers;
using Archipelago.MultiClient.Net.Models;
using CreepyUtil.Archipelago.Commands;

namespace CreepyUtil.Archipelago.ApClient;

public partial class ApClient : IDisposable
{
    public bool IsConnected { get; private set; } = false;
    public int PlayerTeam { get; private set; }
    public int PlayerSlot { get; private set; }
    public string PlayerName { get; private set; }
    public string PlayerGame { get; private set; }
    public PlayerInfo ThisInfo { get; private set; }
    public string[] PlayerNames { get; private set; }
    public string[] PlayerGames { get; private set; }
    public ItemHandler ItemHandler { get; private set; }
    public ArchipelagoClientState[] PlayerStates { get; private set; }
    public IReadOnlyDictionary<string, object> SlotData { get; private set; } = null!;
    public TwoWayLookup<long, string> Locations { get; private set; }
    public TwoWayLookup<long, string> Items { get; private set; }
    public TagManager Tags { get; private set; }
    public ReadOnlyDictionary<string, ReadOnlyCollection<string>> ItemGroups { get; private set; }
    public ReadOnlyDictionary<string, ReadOnlyCollection<string>> LocationGroups { get; private set; }

    public ReadOnlyCollection<long> MissingRawLocations
        => IsConnected ? Session!.Locations.AllMissingLocations : new ReadOnlyCollection<long>([]);

    public TimeSpan ServerTimeout
    {
        get => _ServerTimeout;
        set
        {
            _ServerTimeout = value;
            // todo: EWWW static
            ArchipelagoSession.ArchipelagoConnectionTimeoutInSeconds = (int)value.TotalSeconds;
        }
    }

    public bool ExcludeBouncedPacketsFromSelf = true;

    public bool HasGoaled
        => HasGoaledCached || Session?.DataStorage?.GetClientStatus() is ArchipelagoClientState.ClientGoal;

    private LoginInfo Info;
    private int[] PlayerSlotArr;
    private TimeSpan _ServerTimeout;

    public event Action<string>? OnDebugInfoMessage;
    public event Action<ApClient>? OnConnectionEvent;
    public event Action<int>? OnPlayerStateChanged;
    public event Action? OnConnectionLost;
    public event Action<string>? ItemsSentNotification;
    public event Action<ReadOnlyCollection<long>>? CheckedLocationsUpdated;
    public event ArchipelagoSocketHelperDelagates.ErrorReceivedHandler? OnConnectionErrorReceived;
    public event Action<Exception>? OnErrorReceived;
    public event Action<Hint[], Hint[]>? HintsTrackedEvent;
    public event Action<ItemHandler>? ItemHandlerInitialized;

    public ApClient(TimeSpan? timeout = null) => ServerTimeout = timeout ?? new TimeSpan(0, 0, 10);

    public string[]? TryConnect(LoginInfo info, string gameName, ItemsHandlingFlags flags,
        Version? version = null, ArchipelagoTag[]? tags = null, bool requestSlotData = true)
    {
        Info = info;
        try
        {
            _ItemIdToName = [];
            _LocationIdToName = [];
            Session = ArchipelagoSessionFactory.CreateSession(Info.Address, Info.Port);
            (Socket = Session.Socket).ErrorReceived += (e, s) => OnConnectionErrorReceived?.Invoke(e, s);

            Tags = new TagManager(this, Session!, tags!);

            var result = Session.TryConnectAndLogin(
                gameName, Info.Slot, flags, version,
                Tags.GetTagsAsStrings(), null, Info.Password,
                requestSlotData
            );

            if (!result.Successful) return ((LoginFailure)result).Errors;
            PlayerTeam = Session.Players.ActivePlayer.Team;
            PlayerSlot = Session.Players.ActivePlayer.Slot;
            PlayerSlotArr = [PlayerSlot];
            PlayerName = Session.Players.ActivePlayer.Name;
            PlayerGame = Session.Players.ActivePlayer.Game;
            PlayerNames = [.. Session.Players.AllPlayers.Select(player => player.Name!)];
            PlayerGames = [.. Session.Players.AllPlayers.Select(player => player.Game)];
            ThisInfo = Session.Players.ActivePlayer;

            Session.DataStorage.TrackHints(hints =>
                {
                    var newHints = hints.Where(h => Hints.All(hint => h.GetHashCode() != hint.GetHashCode()));
                    Hints = hints;
                    HintsTrackedEvent?.Invoke(hints, [.. newHints]);
                }
            );

            ItemGroups = new ReadOnlyDictionary<string, ReadOnlyCollection<string>>(
                Session.DataStorage.GetItemNameGroups().ToDictionary(kv => kv.Key, kv => new ReadOnlyCollection<string>(kv.Value))
            );

            LocationGroups = new ReadOnlyDictionary<string, ReadOnlyCollection<string>>(
                Session.DataStorage.GetLocationNameGroups().ToDictionary(kv => kv.Key, kv => new ReadOnlyCollection<string>(kv.Value))
            );

            try { Hints = Session.Hints.GetHints(); }
            catch { Hints = []; }

            CommandHandler = new ApCommandHandler(this);
            Session.Socket.PacketReceived += OnPacketReceived;

            SetupDeathLink();

            Session.Locations.CheckedLocationsUpdated += locations => CheckedLocationsUpdated?.Invoke(locations);

            if (requestSlotData)
            {
                var slotDataTask = Session!.DataStorage.GetSlotDataAsync();
                slotDataTask.ContinueWith(slotData => SlotData = slotData.Result);
                slotDataTask.Wait();
            }

            GetLookups(PlayerGames[PlayerSlot], out var locations, out var items);
            Locations = locations;
            Items = items;

            IsConnected = true;
            OnConnectionEvent?.Invoke(this);

            ItemHandler = new ItemHandler(Session!.Items);
            ItemHandlerInitialized?.Invoke(ItemHandler);
            return null;
        }
        catch (Exception e) { return [e.Message, e.StackTrace!]; }
    }

    public void GetLookups(string game, out TwoWayLookup<long, string> locations, out TwoWayLookup<long, string> items)
    {
        var itemReceivedResolver = (ReceivedItemsHelper)Session!.Items;
        var itemResolver = (ItemInfoResolver)itemReceivedResolver.itemInfoResolver;
        var lookup = (GameDataLookup)((DataPackageCache)itemResolver.cache).inMemoryCache[game];
        locations = lookup.Locations;
        items = lookup.Items;
    }

    public T CastSlotData<T>() where T : class => Session!.DataStorage.GetSlotData<T>();

    public void UpdateItemHandler()
    {
        if (!IsConnected) return;
        ItemHandler.Update();
    }

    public void UpdateConnection()
    {
        if (!IsConnected || Session is null || Session.Socket.Connected || Session.Socket is null) return;
        IsConnected = false;
        OnConnectionLost!.Invoke();
    }

    public void TryDisconnect()
    {
        IsConnected = false;
        Session!.Socket.DisconnectAsync();
        Session = null;
    }

    public void Dispose() => TryDisconnect();

    public void ThrowError(Exception e) => OnErrorReceived?.Invoke(e);
}