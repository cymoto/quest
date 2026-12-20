using System.Linq;
using Quest.Campaign;

namespace Quest.Net;

/// <summary>
/// The weapon shop over the network: each player asks the host to buy for their own hero; the host checks the
/// purchase and tells everyone, and moves the run on once every player has finished shopping.
/// </summary>
public sealed partial class RunSync
{
    private void ListenForShopping()
    {
        _hub.OnRequest<string>(NetMessages.ShopBuy, OnBuyRequest);
        _hub.On<Purchase>(NetMessages.ShopBought, (_, purchase) => OnBought(purchase));
        _hub.OnRequest<object>(NetMessages.ShopDone, (from, _) => OnDoneRequest(from));
        _hub.On<int>(NetMessages.ShopFinished, (_, id) => OnFinishedShopping(id));
    }

    private void OpenShop()
    {
        Shop = new ShopVisit(Run.Data.Party.Select(m => m.PlayerId));
        StopOpened?.Invoke(RunStop.Shop);
    }

    /// <summary>This player wants an item for their own hero. The host checks it and tells everyone.</summary>
    public void Buy(string itemId) => _hub.ToHost(NetMessages.ShopBuy, itemId);

    /// <summary>This player has finished shopping. Once everyone has, the host moves the run on.</summary>
    public void LeaveShop() => _hub.ToHost(NetMessages.ShopDone);

    /// <summary>Host: a purchase is shared only if the player is still shopping and the shop's rules allow it.</summary>
    private void OnBuyRequest(int from, string itemId)
    {
        var member = Run?.Data.Member(from);
        if (Shop == null || Shop.IsDone(from) || member == null) return;
        if (Run.Shop.Offer(member, itemId).CanBuy) _hub.ToEveryone(NetMessages.ShopBought, new Purchase(from, itemId));
    }

    /// <summary>Every machine makes the same purchase in the same order, so gold and weapons match everywhere.</summary>
    private void OnBought(Purchase purchase)
    {
        if (Shop == null) return;
        Run.Buy(purchase.PlayerId, purchase.ItemId);
        ShopChanged?.Invoke();
    }

    private void OnDoneRequest(int from)
    {
        if (Shop != null && !Shop.IsDone(from) && Run.Data.Member(from) != null)
            _hub.ToEveryone(NetMessages.ShopFinished, from);
    }

    private void OnFinishedShopping(int playerId)
    {
        Shop?.MarkDone(playerId);
        ShopChanged?.Invoke();
        LeaveShopIfEveryoneIsDone();
    }

    /// <summary>Host: once every player is done, everyone moves on (once).</summary>
    private void LeaveShopIfEveryoneIsDone()
    {
        if (!IsHost || Shop?.IsClosed != true || _stopFinished) return;
        _stopFinished = true;
        _hub.ToEveryone(NetMessages.Advance);
    }
}
