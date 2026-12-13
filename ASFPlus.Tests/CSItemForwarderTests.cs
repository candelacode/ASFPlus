using ArchiSteamFarm.Steam.Data;

namespace ASFPlus.Tests;

public sealed class CSItemForwarderTests {
	private const uint CSAppID = 730;
	private const ulong CSContextID = 2;

	private static Asset TradableAsset(ulong classID)
		=> new(CSAppID, CSContextID, classID, 1, new InventoryDescription(CSAppID, classID, tradable: true));

	private static Asset NonTradableAsset(ulong classID)
		=> new(CSAppID, CSContextID, classID, 1, new InventoryDescription(CSAppID, classID, tradable: false));

	[Fact]
	public void ForwardOffer_ContainsOnlyTradableItems() {
		var detected = new HashSet<Asset> { TradableAsset(1), NonTradableAsset(2), TradableAsset(3) };

		var (offer, skippedCount) = CSItemUtilities.SplitTradableItems(detected);

		Assert.Equal(2, offer.Count);
		Assert.Equal(1, skippedCount);
		Assert.All(offer, item => Assert.True(item.Description?.Tradable));
	}

	[Fact]
	public void ForwardOffer_SkipsOfferWhenAllItemsAreNonTradable() {
		var detected = new HashSet<Asset> { NonTradableAsset(1), NonTradableAsset(2) };

		var (offer, skippedCount) = CSItemUtilities.SplitTradableItems(detected);

		Assert.Empty(offer);
		Assert.Equal(2, skippedCount);
	}
}
