using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using ArchiSteamFarm.Core;
using ArchiSteamFarm.Helpers.Json;
using ArchiSteamFarm.Steam;
using ArchiSteamFarm.Steam.Data;
using ArchiSteamFarm.Steam.Integration;
using ArchiSteamFarm.Web;
using ArchiSteamFarm.Web.Responses;

namespace BoosterManager {
	internal static class WebRequest {
		internal const uint MarketQueryPageSize = 50;
		internal static uint MarketRequestSpacingMilliseconds = 1000;
		internal static uint MaxConcurrentMarketRequests = 1;

		private static readonly SemaphoreSlim SendSteamDataSemaphore = new SemaphoreSlim(4, 4);
		private static readonly SemaphoreSlim MarketRequestSpacingSemaphore = new SemaphoreSlim(1, 1);
		private static readonly object LockObject = new();
		private static SemaphoreSlim MarketRequestConcurrencySemaphore {
			get {
				if (field == null) {
					lock (LockObject) {
						int count = Math.Max(1, (int) MaxConcurrentMarketRequests);
						field ??= new SemaphoreSlim(count, count);
					}
				}
				return field;
			}
		}

		private static async Task<T> ExecuteMarketRequest<T>(Func<Task<T>> marketRequest) {
			bool useConcurrencyLimit = MaxConcurrentMarketRequests > 0;
			bool useSpacing = MarketRequestSpacingMilliseconds > 0;

			if (useConcurrencyLimit) {
				await MarketRequestConcurrencySemaphore.WaitAsync().ConfigureAwait(false);
			}

			try {
				if (useSpacing) {
					await MarketRequestSpacingSemaphore.WaitAsync().ConfigureAwait(false);
					Utilities.InBackground(async() => {
						int delayMilliseconds = (int) MarketRequestSpacingMilliseconds + Random.Shared.Next(0, Math.Max(1, (int) (MarketRequestSpacingMilliseconds * 0.2)));
						await Task.Delay(TimeSpan.FromMilliseconds(delayMilliseconds)).ConfigureAwait(false);
						MarketRequestSpacingSemaphore.Release();
					});
				}

				return await marketRequest().ConfigureAwait(false);
			} finally {
				if (useConcurrencyLimit) {
					MarketRequestConcurrencySemaphore.Release();
				}
			}
		}

		internal static async Task<(BoosterPageResponse?, Uri)> GetBoosterPage(Bot bot) {
			Uri request = new(ArchiWebHandler.SteamCommunityURL, "/tradingcards/boostercreator?l=english");
			HtmlDocumentResponse? boosterPage = await bot.ArchiWebHandler.UrlGetToHtmlDocumentWithSession(request).ConfigureAwait(false);

			try {
				BoosterPageResponse boosterPageResponse = new BoosterPageResponse(bot, boosterPage?.Content);

				return (boosterPageResponse, request);
			} catch (Exception e) {
				ASF.ArchiLogger.LogGenericException(e);
				
				return (null, request);
			}
		}

		internal static async Task<Steam.BoostersResponse?> CreateBooster(Bot bot, uint appID, uint series, Steam.TradabilityPreference nTradabilityPreference) {
			if (appID == 0) {
				bot.ArchiLogger.LogNullError(null, nameof(appID));

				return null;
			}

			Uri request = new(ArchiWebHandler.SteamCommunityURL, "/tradingcards/ajaxcreatebooster");

			// Extra entry for sessionID
			Dictionary<string, string> data = new(4) {
				{ "appid", appID.ToString() },
				{ "series", series.ToString() },
				{ "tradability_preference", ((int) nTradabilityPreference).ToString() }
			};

			ObjectResponse<Steam.BoostersResponse>? createBoosterResponse = await bot.ArchiWebHandler.UrlPostToJsonObjectWithSession<Steam.BoostersResponse>(request, data: data).ConfigureAwait(false);

			return createBoosterResponse?.Content;
		}

		internal static async Task<(JsonDocument?, Uri)> GetMarketListings(Bot bot, string category, uint page = 1) {
			ArgumentOutOfRangeException.ThrowIfZero(page);

			// Valid categories: active, onhold, pendingconfirmation

			// Every page starts where the previous one left off, and has 50 items
			// No other values are accepted
			uint start = (page - 1) * MarketQueryPageSize;

			return await ExecuteMarketRequest(async() => {
				string qp = Uri.EscapeDataString(JsonUtilities.ToJsonText(new object[] {
					start,
					MarketQueryPageSize,
					new {
						bGetAllData = true,
						category = category
					}
				}));
				Uri request = new(ArchiWebHandler.SteamCommunityURL, String.Format("/market/actions?q=QueryMyListings&qp={0}", qp));
				ObjectResponse<JsonDocument>? response = await bot.ArchiWebHandler.UrlGetToJsonObjectWithSession<JsonDocument>(request, rateLimitingDelay: (int) MarketRequestSpacingMilliseconds, requestOptions: EWebRequestOptions.SteamWafWorkarounds).ConfigureAwait(false);

				return (response?.Content, request);
			}).ConfigureAwait(false);
		}

		internal static async Task<(JsonDocument?, Uri)> GetMarketHistory(Bot bot, uint page = 1) {
			ArgumentOutOfRangeException.ThrowIfZero(page);

			// Every page starts where the previous one left off, and has 50 items
			// No other values are accepted
			uint start = (page - 1) * MarketQueryPageSize;

			return await ExecuteMarketRequest(async() => {
				string qp = Uri.EscapeDataString(JsonUtilities.ToJsonText(new object[] { start, MarketQueryPageSize }));
				Uri request = new(ArchiWebHandler.SteamCommunityURL, String.Format("/market/actions?q=QueryMyHistory&qp={0}", qp));
				ObjectResponse<JsonDocument>? response = await bot.ArchiWebHandler.UrlGetToJsonObjectWithSession<JsonDocument>(request, rateLimitingDelay: (int) MarketRequestSpacingMilliseconds, requestOptions: EWebRequestOptions.SteamWafWorkarounds).ConfigureAwait(false);

				return (response?.Content, request);
			});
		}

		internal static async Task<(JsonDocument?, Uri)> GetBuyOrders(Bot bot, uint page = 1) {
			ArgumentOutOfRangeException.ThrowIfZero(page);

			// Every page starts where the previous one left off, and has 50 items
			// No other values are accepted
			uint start = (page - 1) * MarketQueryPageSize;

			return await ExecuteMarketRequest(async() => {
				string qp = Uri.EscapeDataString(JsonUtilities.ToJsonText(new object[] { start, MarketQueryPageSize, true }));
				Uri request = new(ArchiWebHandler.SteamCommunityURL, String.Format("/market/actions?q=QueryMyBuyOrders&qp={0}", qp));
				ObjectResponse<JsonDocument>? response = await bot.ArchiWebHandler.UrlGetToJsonObjectWithSession<JsonDocument>(request, rateLimitingDelay: (int) MarketRequestSpacingMilliseconds, requestOptions: EWebRequestOptions.SteamWafWorkarounds).ConfigureAwait(false);

				return (response?.Content, request);
			});
		}

		internal static async Task<(Steam.InventoryHistoryResponse?, Uri)> GetInventoryHistory(Bot bot, List<uint>? appIDs = null, Steam.InventoryHistoryCursor? cursor = null, uint? startTime = null) {
			List<string> parameters = new List<string>();
			parameters.Add("ajax=1");
			if (cursor != null) {
				parameters.Add($"cursor[time]={cursor.Time}");
				parameters.Add($"cursor[time_frac]={cursor.TimeFrac}");
				parameters.Add($"cursor[s]={cursor.S}");
			} else if (startTime != null) {
				parameters.Add($"start_time={startTime}");
			}
			if (appIDs != null) {
				foreach (uint appID in appIDs) {
					parameters.Add($"app[]={appID}");
				}
			}
			Uri request = new(ArchiWebHandler.SteamCommunityURL, String.Format("/profiles/{0}/inventoryhistory/?{1}", bot.SteamID, String.Join("&", parameters)));
			ObjectResponse<Steam.InventoryHistoryResponse>? inventoryHistoryResponse = await bot.ArchiWebHandler.UrlGetToJsonObjectWithSession<Steam.InventoryHistoryResponse>(request, requestOptions: EWebRequestOptions.ReturnClientErrors | EWebRequestOptions.AllowInvalidBodyOnErrors).ConfigureAwait(false);
			
			if (inventoryHistoryResponse?.StatusCode == HttpStatusCode.TooManyRequests) {
				throw new InventoryHistoryException();
			}

			return (inventoryHistoryResponse?.Content, request);
		}

		internal static async Task<Steam.ExchangeGooResponse?> ExchangeGoo(Bot bot, ulong assetID, uint amount, bool pack = true) {
			Uri request = new(ArchiWebHandler.SteamCommunityURL, String.Format("/profiles/{0}/ajaxexchangegoo", bot.SteamID));

			uint gooDenominationIn;
			uint gooDenominationOut;
			uint gooAmountOutExpected;
			if (pack) {
				gooDenominationIn = 1000;
				gooDenominationOut = 1;
				gooAmountOutExpected = amount * 1000;
			} else {
				if (amount < 1000) {
					return null;
				}
				
				amount -= amount % 1000;
				gooDenominationIn = 1;
				gooDenominationOut = 1000;
				gooAmountOutExpected = amount / 1000;
			}

			// Extra entry for sessionID
			Dictionary<string, string> data = new(7) {
				{ "appid", Asset.SteamAppID.ToString() },
				{ "assetid", assetID.ToString() },
				{ "goo_denomination_in", gooDenominationIn.ToString() },
				{ "goo_amount_in", amount.ToString() },
				{ "goo_denomination_out", gooDenominationOut.ToString() },
				{ "goo_amount_out_expected", gooAmountOutExpected.ToString() }
			};

			ObjectResponse<Steam.ExchangeGooResponse>? exchangeGooResponse = await bot.ArchiWebHandler.UrlPostToJsonObjectWithSession<Steam.ExchangeGooResponse>(request, data: data).ConfigureAwait(false);

			return exchangeGooResponse?.Content;
		}

		internal static async Task<bool> RemoveListing(Bot bot, ulong listingID) {
			return await ExecuteMarketRequest(async() => {
				Uri request = new(ArchiWebHandler.SteamCommunityURL, $"/market/removelisting/{listingID}");
				Uri referer = new(ArchiWebHandler.SteamCommunityURL, "/market/");

				return await bot.ArchiWebHandler.UrlPostWithSession(request, referer: referer, maxTries: 1, requestOptions: EWebRequestOptions.SteamWafWorkarounds).ConfigureAwait(false);
			}).ConfigureAwait(false);
		}

		internal static async Task<SteamDataResponse> SendSteamData<T>(Uri request, Bot bot, T steamData, Uri? source = null, uint? page = null, Steam.InventoryHistoryCursor? cursor = null) {
			await SendSteamDataSemaphore.WaitAsync().ConfigureAwait(false);
			try {
				SteamData<T> data = new SteamData<T>(bot, steamData, source, page, cursor);
				ObjectResponse<SteamDataResponse>? response = await bot.ArchiWebHandler.WebBrowser.UrlPostToJsonObject<SteamDataResponse, SteamData<T>>(request, data: data, maxTries: 1).ConfigureAwait(false);

				if (response == null || response.Content == null) {
					return new SteamDataResponse();
				}

				return response.Content;
			} finally {
				SendSteamDataSemaphore.Release();
			}
		}

		internal static async Task<JsonDocument?> GetBadgeInfo(Bot bot, uint appID, uint border = 0) {
			Uri request = new(ArchiWebHandler.SteamCommunityURL, String.Format("/profiles/{0}/ajaxgetbadgeinfo/{1}?border={2}", bot.SteamID, appID, border));
			ObjectResponse<JsonDocument>? badgeInfoResponse = await bot.ArchiWebHandler.UrlGetToJsonObjectWithSession<JsonDocument>(request).ConfigureAwait(false);

			return badgeInfoResponse?.Content;
		}

		internal static async Task<JsonDocument?> GetPriceHistory(Bot bot, uint appID, string hashName) {
			return await ExecuteMarketRequest(async() => {
				Uri request = new(ArchiWebHandler.SteamCommunityURL, String.Format("/market/pricehistory/?appid={0}&market_hash_name={1}", appID, Uri.EscapeDataString(hashName)));
				ObjectResponse<JsonDocument>? priceHistoryResponse = await bot.ArchiWebHandler.UrlGetToJsonObjectWithSession<JsonDocument>(request, maxTries: 1, requestOptions: EWebRequestOptions.ReturnClientErrors | EWebRequestOptions.AllowInvalidBodyOnErrors | EWebRequestOptions.SteamWafWorkarounds).ConfigureAwait(false);
				return priceHistoryResponse?.Content;
			}).ConfigureAwait(false);
		}

		internal static async Task<JsonDocument?> CreateListing(Bot bot, uint appID, ulong contextID, ulong assetID, uint price, uint amount) {
			return await ExecuteMarketRequest(async() => {
				Uri request = new(ArchiWebHandler.SteamCommunityURL, $"/market/sellitem/");
				Uri referer = new(ArchiWebHandler.SteamCommunityURL, "/market/");

				// Extra entry for sessionID
				Dictionary<string, string> data = new(6) {
					{ "appid", appID.ToString() },
					{ "contextid", contextID.ToString() },
					{ "assetid", assetID.ToString() },
					{ "amount", amount.ToString() },
					{ "price", price.ToString() }
				};

				ObjectResponse<JsonDocument>? createListingResponse = await bot.ArchiWebHandler.UrlPostToJsonObjectWithSession<JsonDocument>(request, data: data, referer: referer, maxTries: 1, requestOptions: EWebRequestOptions.ReturnClientErrors | EWebRequestOptions.AllowInvalidBodyOnErrors | EWebRequestOptions.SteamWafWorkarounds).ConfigureAwait(false);
				
				return createListingResponse?.Content;
			}).ConfigureAwait(false);
		}

		internal static async Task<JsonDocument?> GetOrderBook(Bot bot, uint appID, string hashName) {
			return await ExecuteMarketRequest(async() => {
				string qp = Uri.EscapeDataString(JsonUtilities.ToJsonText(new object[] { appID, hashName }));
				Uri request = new(ArchiWebHandler.SteamCommunityURL, String.Format("/market/orderbook?q=Load&qp={0}", qp));
				ObjectResponse<JsonDocument>? orderbookResponse = await bot.ArchiWebHandler.UrlGetToJsonObjectWithSession<JsonDocument>(request, maxTries: 1, requestOptions: EWebRequestOptions.ReturnClientErrors | EWebRequestOptions.AllowInvalidBodyOnErrors).ConfigureAwait(false);
				return orderbookResponse?.Content;
			}).ConfigureAwait(false);
		}

		internal static async Task<JsonObject?> GetMarketListing(Bot bot, uint appID, string hashName) {
			return await ExecuteMarketRequest(async() => {
				Uri request = new(ArchiWebHandler.SteamCommunityURL, String.Format("/market/listings/{0}/{1}", appID, Uri.EscapeDataString(hashName)));

				HtmlDocumentResponse? marketListing = await bot.ArchiWebHandler.UrlGetToHtmlDocumentWithSession(request, maxTries: 1, requestOptions: EWebRequestOptions.ReturnClientErrors | EWebRequestOptions.AllowInvalidBodyOnErrors).ConfigureAwait(false);

				try {
					JsonObject marketListingPage = MarketListingPageResponse.Parse(marketListing?.Content);

					return marketListingPage;
				} catch (Exception e) {
					ASF.ArchiLogger.LogGenericException(e);
					ASF.ArchiLogger.LogGenericError(string.Format(ArchiSteamFarm.Localization.Strings.ErrorParsingObject, request.AbsoluteUri));
					
					return null;
				}
			}).ConfigureAwait(false);
		}

		internal static async Task<JsonDocument?> UpdateListing(Bot bot, ulong listingID, uint price, uint currency) {
			return await ExecuteMarketRequest(async() => {
				Uri request = new(ArchiWebHandler.SteamCommunityURL, "/market/actions");

				using StringContent data = new(JsonUtilities.ToJsonText(new {
					m = "UpdateSellListingPrice",
					mp = new object[] {
						listingID.ToString(CultureInfo.InvariantCulture),
						price,
						currency
					}
				}), Encoding.UTF8, "application/json");

				Dictionary<string, string> headers = new(1) {
					{ "x-valve-request-type", "mutationAction" }
				};

				ObjectResponse<JsonDocument>? response = await bot.ArchiWebHandler.WebBrowser.UrlPostToJsonObject<JsonDocument, HttpContent>(request, headers: headers, data: data, maxTries: 1, requestOptions: EWebRequestOptions.ReturnClientErrors | EWebRequestOptions.AllowInvalidBodyOnErrors | EWebRequestOptions.SteamWafWorkarounds).ConfigureAwait(false);

				return response?.Content;
			}).ConfigureAwait(false);
		}
	}
}
