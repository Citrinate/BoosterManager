using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using ArchiSteamFarm.Core;
using ArchiSteamFarm.Helpers.Json;
using ArchiSteamFarm.Steam;
using BoosterManager.Localization;
using SteamKit2;

namespace BoosterManager {
	internal static class MarketHandler {
		private static ConcurrentDictionary<Bot, (Timer, StatusReporter?)> MarketRepeatTimers = new();
		private static ConcurrentDictionary<Bot, (Timer, StatusReporter?)> MarketUpdateRepeatTimers = new();
		private static Timer MarketAlertTimer = new(async e => await CheckMarketAlerts().ConfigureAwait(false), null, Timeout.Infinite, Timeout.Infinite);
		private static TimeSpan MarketAlertUpdateFrequence = TimeSpan.FromMinutes(15);

		internal static async Task<string> GetListings(Bot bot) {
			long? listingsValue = await GetMarketListingsValue(bot).ConfigureAwait(false);

			if (listingsValue == null) {
				return Strings.MarketListingsFetchFailed;
			}

			return Commands.FormatBotResponse(bot, String.Format(Strings.ListingsValue, String.Format("{0:#,#0.00}", listingsValue / 100.0), bot.WalletCurrency.ToString()));
		}

		internal static async Task<string> GetValue(Bot bot, uint subtractFrom = 0) {
			long? listingsValue = await GetMarketListingsValue(bot).ConfigureAwait(false);

			if (listingsValue == null) {
				return Strings.MarketListingsFetchFailed;
			}

			var value = (listingsValue + bot.WalletBalance) / 100.0;
			var valueWithDelayed = (listingsValue + bot.WalletBalance + bot.WalletBalanceDelayed) / 100.0;

			if (subtractFrom != 0) {
				if (bot.WalletBalanceDelayed > 0) {
					return Commands.FormatBotResponse(bot, String.Format(Strings.AccountValueRemainingWithDelayed, String.Format("{0:#,#0.00}", subtractFrom - value), String.Format("{0:#,#0.00}", subtractFrom - valueWithDelayed), bot.WalletCurrency.ToString()));
				} else {
					return Commands.FormatBotResponse(bot, String.Format(Strings.AccountValueRemaining, String.Format("{0:#,#0.00}", subtractFrom - value), bot.WalletCurrency.ToString()));
				}
			}

			if (bot.WalletBalanceDelayed > 0) {
				return Commands.FormatBotResponse(bot, String.Format(Strings.AccountValueWithDelayed, String.Format("{0:#,#0.00}", value), String.Format("{0:#,#0.00}", valueWithDelayed), bot.WalletCurrency.ToString()));
			} else {
				return Commands.FormatBotResponse(bot, String.Format(Strings.AccountValue, String.Format("{0:#,#0.00}", value), bot.WalletCurrency.ToString()));
			}
		}

		private static async Task<long?> GetMarketListingsValue(Bot bot) {
			Dictionary<ulong, Steam.MarketListingsItemResponse>? listings = await GetFullMarketListings(bot, "active").ConfigureAwait(false);

			if (listings == null) {
				return null;
			}

			return listings.Values.Sum(static listing => listing.Listing.Price);
		}

		internal static async Task<string> FindListings(Bot bot, List<ItemIdentifier> itemIdentifiers) {
			Dictionary<string, List<ulong>>? filteredListings = await GetListingIDsFromIdentifiers(bot, itemIdentifiers).ConfigureAwait(false);

			if (filteredListings == null) {
				return Commands.FormatBotResponse(bot, Strings.MarketListingsFetchFailed);
			}

			if (filteredListings.Count == 0) {
				return Commands.FormatBotResponse(bot, Strings.ListingsNotFound);
			}

			List<string> responses = new List<string>();
			foreach ((string itemName, List<ulong> listingIDs) in filteredListings) {
				responses.Add(String.Format(Strings.ListingsFound, listingIDs.Count, itemName, String.Join(", ", listingIDs)));
			}

			return Commands.FormatBotResponse(bot, String.Join(Environment.NewLine, responses));
		}

		internal static async Task<string> RemoveListings(Bot bot, List<ulong> listingIDs) {
			List<ulong> failedListingIDs = new List<ulong>();
			foreach (ulong listingID in listingIDs) {
				if (!await WebRequest.RemoveListing(bot, listingID).ConfigureAwait(false)) {
					failedListingIDs.Add(listingID);
				}
			}
			
			if (failedListingIDs.Count != 0) {
				return Commands.FormatBotResponse(bot, String.Format(Strings.ListingsRemovedFailed, listingIDs.Count - failedListingIDs.Count, listingIDs.Count, String.Join(", ", failedListingIDs)));
			}

			return Commands.FormatBotResponse(bot, String.Format(Strings.ListingsRemovedSuccess, listingIDs.Count));
		}
		
		internal static async Task<string> RemovePendingListings(Bot bot) {
			Dictionary<ulong, Steam.MarketListingsItemResponse>? pendingListings = await GetFullMarketListings(bot, "pendingconfirmation").ConfigureAwait(false);

			if (pendingListings == null) {
				return Strings.MarketListingsFetchFailed;
			}

			if (pendingListings.Count == 0) {
				return Strings.PendingListingsNotFound;
			}

			int failedToRemove = 0;

			foreach (ulong listingID in pendingListings.Keys) {
				if (!await WebRequest.RemoveListing(bot, listingID).ConfigureAwait(false)) {
					failedToRemove++;
				}
			}

			if (failedToRemove != 0) {
				return String.Format(Strings.PendingListingsRemovedFailed, pendingListings.Count - failedToRemove, failedToRemove);
			}

			return String.Format(Strings.PendingListingsRemovedSuccess, pendingListings.Count);
		}

		internal static async Task<string> FindAndRemoveListings(Bot bot, List<ItemIdentifier> itemIdentifiers) {
			Dictionary<string, List<ulong>>? filteredListings = await GetListingIDsFromIdentifiers(bot, itemIdentifiers).ConfigureAwait(false);

			if (filteredListings == null) {
				return Commands.FormatBotResponse(bot, Strings.MarketListingsFetchFailed);
			}

			if (filteredListings.Count == 0) {
				return Commands.FormatBotResponse(bot, Strings.ListingsNotFound);
			}

			List<ulong> listingIDs = filteredListings.Values.SelectMany(x => x).Distinct().ToList();

			return await RemoveListings(bot, listingIDs).ConfigureAwait(false);
		}

		private static async Task<Dictionary<ulong, Steam.MarketListingsItemResponse>?> GetFullMarketListings(Bot bot, string category) {
			List<JsonElement>? rawListings = await GetFullMarketListingsRaw(bot, category).ConfigureAwait(false);
			if (rawListings == null) {
				return null;
			}

			Dictionary<ulong, Steam.MarketListingsItemResponse> listings = new Dictionary<ulong, Steam.MarketListingsItemResponse>((int) rawListings.Count);
			foreach(JsonElement rawListing in rawListings) {
				Steam.MarketListingsItemResponse? listing;
				try {
					listing = rawListing.ToJsonText().ToJsonObject<Steam.MarketListingsItemResponse>();
				} catch (JsonException ex) {
					ASF.ArchiLogger.LogGenericException(ex);
					return null;
				}

				if (listing == null) {
					bot.ArchiLogger.LogNullError(listing);
					return null;
				}

				listings.TryAdd(listing.Listing.ListingID, listing);
			}

			return listings;
		}

		internal static async Task<List<JsonElement>?> GetFullMarketListingsRaw(Bot bot, string category) {
			List<JsonElement> listings = new();
			uint page = 1;
			bool pagesRemaining;
			do {
				(JsonDocument? response, _) = await WebRequest.GetMarketListings(bot, category, page).ConfigureAwait(false);
				if (response == null) {
					return null;
				}

				Steam.MarketQuery<Steam.MarketPage>? marketListingsResponse;
				try {
					marketListingsResponse = marketListingsResponse = response.ToJsonText().ToJsonObject<Steam.MarketQuery<Steam.MarketPage>>();
				} catch (JsonException ex) {
					ASF.ArchiLogger.LogGenericException(ex);
					return null;
				}

				if (marketListingsResponse == null || marketListingsResponse.Data.Result != EResult.OK) {
					return null;
				}

				pagesRemaining = marketListingsResponse.Data.Total > (page * WebRequest.MarketQueryPageSize);
				listings.AddRange(marketListingsResponse.Data.Items);
				page++;
			} while (pagesRemaining);

			return listings;
		}

		private static async Task<Dictionary<ulong, Steam.BuyOrdersItemResponse>?> GetFullBuyOrders(Bot bot) {
			List<JsonElement>? rawBuyOrders = await GetFullBuyOrdersRaw(bot).ConfigureAwait(false);
			if (rawBuyOrders == null) {
				return null;
			}

			Dictionary<ulong, Steam.BuyOrdersItemResponse> buyOrders = new Dictionary<ulong, Steam.BuyOrdersItemResponse>((int) rawBuyOrders.Count);
			foreach(JsonElement rawBuyOrder in rawBuyOrders) {
				Steam.BuyOrdersItemResponse? buyOrder;
				try {
					buyOrder = rawBuyOrder.ToJsonText().ToJsonObject<Steam.BuyOrdersItemResponse>();
				} catch (JsonException ex) {
					ASF.ArchiLogger.LogGenericException(ex);
					return null;
				}
				
				if (buyOrder == null) {
					bot.ArchiLogger.LogNullError(buyOrder);
					return null;
				}

				buyOrders.TryAdd(buyOrder.Order.BuyOrderID, buyOrder);
			}

			return buyOrders;
		}

		internal static async Task<List<JsonElement>?> GetFullBuyOrdersRaw(Bot bot) {
			List<JsonElement> buyOrders = new();
			uint page = 1;
			bool pagesRemaining;
			do {
				(JsonDocument? response, _) = await WebRequest.GetBuyOrders(bot, page).ConfigureAwait(false);
				if (response == null) {
					return null;
				}

				Steam.MarketQuery<Steam.MarketPage>? buyOrdersResponse;
				try {
					buyOrdersResponse = response.ToJsonText().ToJsonObject<Steam.MarketQuery<Steam.MarketPage>>();
				} catch (JsonException ex) {
					ASF.ArchiLogger.LogGenericException(ex);
					return null;
				}

				if (buyOrdersResponse == null || buyOrdersResponse.Data.Result != EResult.OK) {
					return null;
				}

				pagesRemaining = buyOrdersResponse.Data.Total > (page * WebRequest.MarketQueryPageSize);
				buyOrders.AddRange(buyOrdersResponse.Data.Items);
				page++;
			} while (pagesRemaining);

			return buyOrders;
		}

		private static async Task<Dictionary<string, List<ulong>>?> GetListingIDsFromIdentifiers(Bot bot, List<ItemIdentifier> itemIdentifiers) {
			Dictionary<ulong, Steam.MarketListingsItemResponse>? listings = await GetFullMarketListings(bot, "active").ConfigureAwait(false);

			if (listings == null) {
				return null;
			}

			Dictionary<string, List<ulong>> filteredListings = new Dictionary<string, List<ulong>>();
			foreach ((ulong listingID, Steam.MarketListingsItemResponse listing) in listings) {
				foreach (ItemIdentifier itemIdentifier in itemIdentifiers) {
					if (itemIdentifier.IsItemListingMatch(listing)) {
						if (!filteredListings.ContainsKey(itemIdentifier.ToString())) {
							filteredListings.Add(itemIdentifier.ToString(), new List<ulong>());
						}

						filteredListings[itemIdentifier.ToString()].Add(listingID);
					}
				}
			}

			return filteredListings;
		}

		internal static async Task<string> GetBuyLimit(Bot bot) {
			Dictionary<ulong, Steam.BuyOrdersItemResponse>? buyOrders = await GetFullBuyOrders(bot).ConfigureAwait(false);

			if (buyOrders == null) {
				return Strings.MarketListingsFetchFailed;
			}

			long buyOrderValue = buyOrders.Values.Sum(static buyOrder => buyOrder.Order.Price * buyOrder.Order.QuantityRemaining);
			long buyOrderLimit = bot.WalletBalance * 10;
			long remainingBuyOrderLimit = buyOrderValue > buyOrderLimit ? 0 : buyOrderLimit - buyOrderValue;
			double buyOrderUsagePercent = buyOrderLimit == 0 ? (buyOrderValue == 0 ? 1 : Double.PositiveInfinity) : (double) buyOrderValue / buyOrderLimit;

			return Commands.FormatBotResponse(bot, String.Format(Strings.MarketBuyLimit, new object?[] { String.Format("{0:#,#0.00}", buyOrderValue / 100.0), String.Format("{0:#,#0.00}", buyOrderLimit / 100.0), String.Format("{0:0%}", buyOrderUsagePercent), String.Format("{0:#,#0.00}", remainingBuyOrderLimit / 100.0), bot.WalletCurrency.ToString() }));
		}

		internal static bool StopMarketRepeatTimer(Bot bot) {
			if (!MarketRepeatTimers.ContainsKey(bot)) {
				return false;
			}

			if (MarketRepeatTimers.TryRemove(bot, out (Timer, StatusReporter?) item)) {
				(Timer? oldTimer, StatusReporter? statusReporter) = item;
				
				if (oldTimer != null) {
					oldTimer.Change(Timeout.Infinite, Timeout.Infinite);
					oldTimer.Dispose();
				}

				if (statusReporter != null) {
					statusReporter.ForceSend();
				}
			}

			return true;
		}

		internal static void StartMarketRepeatTimer(Bot bot, uint minutes, StatusReporter? statusReporter) {
			StopMarketRepeatTimer(bot);

			Timer newTimer = new Timer(async _ => {
				await MarketHandler.AcceptMarketConfirmations(bot, statusReporter, EMobileConfirmationType.MarketListing).ConfigureAwait(false);
			}, null, Timeout.Infinite, Timeout.Infinite);
			if (MarketRepeatTimers.TryAdd(bot, (newTimer, statusReporter))) {
				newTimer.Change(TimeSpan.FromMinutes(minutes), TimeSpan.FromMinutes(minutes));
			} else {
				newTimer.Dispose();
			}
		}

		internal static bool StopMarketUpdateRepeatTimer(Bot bot) {
			if (!MarketUpdateRepeatTimers.ContainsKey(bot)) {
				return false;
			}

			if (MarketUpdateRepeatTimers.TryRemove(bot, out (Timer, StatusReporter?) item)) {
				(Timer? oldTimer, StatusReporter? statusReporter) = item;
				
				if (oldTimer != null) {
					oldTimer.Change(Timeout.Infinite, Timeout.Infinite);
					oldTimer.Dispose();
				}

				if (statusReporter != null) {
					statusReporter.ForceSend();
				}
			}

			return true;
		}

		internal static void StartMarketUpdateRepeatTimer(Bot bot, uint minutes, StatusReporter? statusReporter) {
			StopMarketUpdateRepeatTimer(bot);

			Timer newTimer = new Timer(async _ => {
				// TODO: replace (EMobileConfirmationType) 14 with EMobileConfirmationType.MarketListingPrice when available
				await MarketHandler.AcceptMarketConfirmations(bot, statusReporter, (EMobileConfirmationType) 14).ConfigureAwait(false);
			}, null, Timeout.Infinite, Timeout.Infinite);
			if (MarketUpdateRepeatTimers.TryAdd(bot, (newTimer, statusReporter))) {
				newTimer.Change(TimeSpan.FromMinutes(minutes), TimeSpan.FromMinutes(minutes));
			} else {
				newTimer.Dispose();
			}
		}

		private static async Task AcceptMarketConfirmations(Bot bot, StatusReporter? statusReporter, EMobileConfirmationType acceptedType) {
			(bool success, _, string message) = await bot.Actions.HandleTwoFactorAuthenticationConfirmations(true, acceptedType).ConfigureAwait(false);

			string report = success ? message : String.Format(ArchiSteamFarm.Localization.Strings.WarningFailedWithError, message);
			if (statusReporter != null) {
				statusReporter.Report(bot, report);
			} else {
				bot.ArchiLogger.LogGenericInfo(report);
			}
		}

		internal static void StartMarketAlertTimer() {
			MarketAlertTimer.Change(MarketAlertUpdateFrequence, MarketAlertUpdateFrequence);
		}

		internal static async Task CheckMarketAlerts() {
			HashSet<(uint, string)> itemsToPriceCheck = BoosterHandler.BoosterHandlers.Values.SelectMany(handler => handler.BotCache.MarketAlerts.Select(alert => (alert.AppID, alert.HashName))).ToHashSet();
			foreach ((uint appID, string hashName) itemToPriceCheck in itemsToPriceCheck) {
				// Select a single bot for each currency we want to do a price check on
				List<Bot?> bots = BoosterHandler.BoosterHandlers.Values.Where(handler => handler.BotCache.MarketAlerts.FirstOrDefault(alert => alert.AppID == itemToPriceCheck.appID && alert.HashName == itemToPriceCheck.hashName) != null).Select(handler => handler.Bot).GroupBy(bot => bot.WalletCurrency).Select(group => group.FirstOrDefault(bot => bot.IsConnectedAndLoggedOn)).ToList();
				foreach (Bot? bot in bots) {
					if (bot == null) {
						// No bots are online to check this currency
						continue;
					}
					
					JsonDocument? marketOrderBookResponse = await WebRequest.GetOrderBook(bot, itemToPriceCheck.appID, itemToPriceCheck.hashName).ConfigureAwait(false);
					if (marketOrderBookResponse == null) {
						ASF.ArchiLogger.LogGenericError(Strings.PriceHistogramFetchFailed);
						continue;
					}

					Steam.MarketQuery<Steam.OrderBookResponse>? marketOrderBook;
					try {
						marketOrderBook = marketOrderBookResponse.ToJsonText().ToJsonObject<Steam.MarketQuery<Steam.OrderBookResponse>>();
					} catch (JsonException ex) {
						ASF.ArchiLogger.LogGenericException(ex);
						continue;
					}

					if (marketOrderBook == null || !marketOrderBook.Data.Success) {
						ASF.ArchiLogger.LogGenericError(String.Format(Strings.ErrorBadSuccessResponse, nameof(marketOrderBook.Data.Success), marketOrderBook?.Data.Success));
						continue;
					}

					uint? sellNowPrice = marketOrderBook.Data.Data.MaxBuyOrder;
					uint? buyNowPrice = marketOrderBook.Data.Data.MinSellOrder;

					List<(MarketAlert alert, Bot alertBot)> alerts = BoosterHandler.BoosterHandlers.Values.Where(handler => handler.Bot.WalletCurrency == bot.WalletCurrency).SelectMany(handler => handler.BotCache.MarketAlerts.Where(alert => alert.AppID == itemToPriceCheck.appID && alert.HashName == itemToPriceCheck.hashName).Select(alert => (alert, handler.Bot))).ToList();
					foreach ((MarketAlert alert, Bot alertBot) in alerts) {
						alert.CheckAlert(alertBot, buyNowPrice, sellNowPrice);
					}
				}
			}
		}

		internal static MarketAlert? CreateMarketAlert(Bot bot, uint appID, string hashName, MarketAlertType type, MarketAlertMode mode, uint amount, StatusReporter statusReporter) {
			ArgumentNullException.ThrowIfNull(BoosterManager.GlobalCache);

			BotCache botCache = BoosterHandler.BoosterHandlers[bot.BotName].BotCache;
			MarketAlert marketAlert = new MarketAlert(appID, hashName, type, mode, amount, statusReporter);
			if (!botCache.AddMarketAlert(marketAlert)) {
				bot.ArchiLogger.LogGenericError(Strings.MarketAlertAlreadyExists);

				return null;
			}

			return marketAlert;
		}

		internal static IEnumerable<MarketAlert> DeleteMarketAlerts(Bot bot, uint? appID = null, string? hashName = null, MarketAlertType? type = null, MarketAlertMode? mode = null, uint? amount = null) {
			BotCache botCache = BoosterHandler.BoosterHandlers[bot.BotName].BotCache;
			HashSet<MarketAlert> alertsToRemove = botCache.MarketAlerts.Where(alert => {
				if (appID != null && alert.AppID != appID) {
					return false;
				}

				if (hashName != null && alert.HashName != hashName) {
					return false;
				}

				if (type != null && alert.Type != type) {
					return false;
				}

				if (mode != null && alert.Mode != mode) {
					return false;
				}

				if (amount != null && alert.Amount != amount) {
					return false;
				}

				return true;
			}).ToHashSet();

			foreach (MarketAlert alert in alertsToRemove) {
				botCache.RemoveMarketAlert(alert);
			}

			return alertsToRemove;
		}

		internal static string PrintMarketAlerts(Bot bot, IEnumerable<MarketAlert>? alerts = null, bool showCancelCommand = false) {
			if (alerts == null) {
				alerts = BoosterHandler.BoosterHandlers[bot.BotName].BotCache.MarketAlerts;
			}

			if (alerts.Count() == 0) {
				return Strings.MarketAlertsEmpty;
			}

			return String.Join(Environment.NewLine, alerts.Order(new MarketAlertComparer()).Select(alert => {
				string typeString = alert.Type switch {
					MarketAlertType.Buy => Strings.MarketAlertTypeBuy,
					MarketAlertType.Sell => Strings.MarketAlertTypeSell,
					_ => throw new ArgumentOutOfRangeException()
				};

				string modeString = alert.Mode switch {
					MarketAlertMode.Above => Strings.MarketAlertModeAbove,
					MarketAlertMode.Below => Strings.MarketAlertModeBelow,
					MarketAlertMode.AboveOrAt => Strings.MarketAlertModeAboveOrAt,
					MarketAlertMode.BelowOrAt => Strings.MarketAlertModeBelowOrAt,
					_ => throw new ArgumentOutOfRangeException()
				};

				return String.Format(showCancelCommand ? Strings.MarketAlertWithCancelCommand : Strings.MarketAlert, new object?[] {
					alert.AppID,
					alert.HashName,
					typeString,
					modeString,
					String.Format(CultureInfo.CurrentCulture, "{0:#,#0.00}", alert.Amount / 100.0),
					bot.WalletCurrency,
					String.Format("!cma {0} {1} {2} {3} {4} {5}", new object?[] {
						bot.BotName,
						alert.AppID,
						Uri.EscapeDataString(alert.HashName),
						alert.Type.ToString(),
						alert.Mode.ToString(),
						String.Format(CultureInfo.CurrentCulture, "{0:#,#0.00}", alert.Amount / 100.0)
					})
				});
			}));
		}
	}
}
