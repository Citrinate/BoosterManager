using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text.Json;
using System.Threading.Tasks;
using ArchiSteamFarm.IPC.Controllers.Api;
using ArchiSteamFarm.IPC.Responses;
using ArchiSteamFarm.Steam;
using BoosterManager.IPC;
using BoosterManager.Localization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json.Nodes;

namespace BoosterManager {
	[Route("Api/BoosterManager")]
	public sealed class BoosterManagerController : ArchiController {
		[HttpGet("{botName:required}/BoosterData")]
		[EndpointSummary("Retrieves booster data for given bot.")]
		[ProducesResponseType(typeof(GenericResponse<SteamData<IEnumerable<Steam.BoosterInfo>>>), (int) HttpStatusCode.OK)]
		[ProducesResponseType(typeof(GenericResponse), (int) HttpStatusCode.BadRequest)]
		public async Task<ActionResult<GenericResponse>> BoosterData(string botName) {
			if (string.IsNullOrEmpty(botName)) {
				throw new ArgumentNullException(nameof(botName));
			}
			
			Bot? bot = Bot.GetBot(botName);
			if (bot == null) {
				return BadRequest(new GenericResponse(false, string.Format(ArchiSteamFarm.Localization.Strings.BotNotFound, botName)));
			}

			if (!bot.IsConnectedAndLoggedOn) {
				return BadRequest(new GenericResponse(false, ArchiSteamFarm.Localization.Strings.BotNotConnected));
			}

			(BoosterPageResponse? boosterPage, Uri source) = await WebRequest.GetBoosterPage(bot).ConfigureAwait(false);
			if (boosterPage == null) {
				return BadRequest(new GenericResponse(false, Strings.BoosterDataFetchFailed));
			}

			return Ok(new GenericResponse<SteamData<IEnumerable<Steam.BoosterInfo>>>(true, new SteamData<IEnumerable<Steam.BoosterInfo>>(bot, boosterPage.BoosterInfos, source, null, null)));
		}

		[HttpGet("{botName:required}/MarketListings")]
		[EndpointSummary("Retrieves market listings data for given bot.")]
		[ProducesResponseType(typeof(GenericResponse<SteamData<List<JsonElement>>>), (int) HttpStatusCode.OK)]
		[ProducesResponseType(typeof(GenericResponse<SteamData<JsonDocument>>), (int) HttpStatusCode.OK)]
		[ProducesResponseType(typeof(GenericResponse), (int) HttpStatusCode.BadRequest)]
		public async Task<ActionResult<GenericResponse>> MarketListings(string botName, string category = "active", uint? page = null) {
			if (string.IsNullOrEmpty(botName)) {
				throw new ArgumentNullException(nameof(botName));
			}

			Bot? bot = Bot.GetBot(botName);
			if (bot == null) {
				return BadRequest(new GenericResponse(false, string.Format(ArchiSteamFarm.Localization.Strings.BotNotFound, botName)));
			}

			if (!bot.IsConnectedAndLoggedOn) {
				return BadRequest(new GenericResponse(false, ArchiSteamFarm.Localization.Strings.BotNotConnected));
			}

			if (page == null) {
				// Fetch all pages
				List<JsonElement>? marketListings = await MarketHandler.GetFullMarketListingsRaw(bot, category).ConfigureAwait(false);
				if (marketListings == null) {
					return BadRequest(new GenericResponse(false, Strings.MarketListingsFetchFailed));
				}

				return Ok(new GenericResponse<SteamData<List<JsonElement>>>(true, new SteamData<List<JsonElement>>(bot, marketListings, null, null, null)));
			} else {
				// Fetch an individual page
				(JsonDocument? marketListings, Uri source) = await WebRequest.GetMarketListings(bot, category, page.Value).ConfigureAwait(false);
				if (marketListings == null) {
					return BadRequest(new GenericResponse(false, Strings.MarketListingsFetchFailed));
				}

				return Ok(new GenericResponse<SteamData<JsonDocument>>(true, new SteamData<JsonDocument>(bot, marketListings, source, page, null)));
			}
		}

		[HttpGet("{botName:required}/BuyOrders")]
		[EndpointSummary("Retrieves buy order data for given bot.")]
		[ProducesResponseType(typeof(GenericResponse<SteamData<List<JsonElement>>>), (int) HttpStatusCode.OK)]
		[ProducesResponseType(typeof(GenericResponse<SteamData<JsonDocument>>), (int) HttpStatusCode.OK)]
		[ProducesResponseType(typeof(GenericResponse), (int) HttpStatusCode.BadRequest)]
		public async Task<ActionResult<GenericResponse>> BuyOrders(string botName, uint? page = null) {
			if (string.IsNullOrEmpty(botName)) {
				throw new ArgumentNullException(nameof(botName));
			}

			Bot? bot = Bot.GetBot(botName);
			if (bot == null) {
				return BadRequest(new GenericResponse(false, string.Format(ArchiSteamFarm.Localization.Strings.BotNotFound, botName)));
			}

			if (!bot.IsConnectedAndLoggedOn) {
				return BadRequest(new GenericResponse(false, ArchiSteamFarm.Localization.Strings.BotNotConnected));
			}

			if (page == null) {
				// Fetch all pages
				List<JsonElement>? buyOrders = await MarketHandler.GetFullBuyOrdersRaw(bot).ConfigureAwait(false);
				if (buyOrders == null) {
					return BadRequest(new GenericResponse(false, Strings.BuyOrdersFetchFailed));
				}

				return Ok(new GenericResponse<SteamData<List<JsonElement>>>(true, new SteamData<List<JsonElement>>(bot, buyOrders, null, null, null)));
			} else {
				// Fetch an individual page
				(JsonDocument? buyOrders, Uri source) = await WebRequest.GetBuyOrders(bot, page.Value).ConfigureAwait(false);
				if (buyOrders == null) {
					return BadRequest(new GenericResponse(false, Strings.BuyOrdersFetchFailed));
				}

				return Ok(new GenericResponse<SteamData<JsonDocument>>(true, new SteamData<JsonDocument>(bot, buyOrders, source, page, null)));
			}
		}

		[HttpGet("{botName:required}/MarketHistory")]
		[EndpointSummary("Retrieves market history data for given bot.")]
		[ProducesResponseType(typeof(GenericResponse<SteamData<JsonDocument>>), (int) HttpStatusCode.OK)]
		[ProducesResponseType(typeof(GenericResponse), (int) HttpStatusCode.BadRequest)]
		public async Task<ActionResult<GenericResponse>> MarketHistory(string botName, uint page = 1) {
			if (string.IsNullOrEmpty(botName)) {
				throw new ArgumentNullException(nameof(botName));
			}

			Bot? bot = Bot.GetBot(botName);
			if (bot == null) {
				return BadRequest(new GenericResponse(false, string.Format(ArchiSteamFarm.Localization.Strings.BotNotFound, botName)));
			}
			
			if (!bot.IsConnectedAndLoggedOn) {
				return BadRequest(new GenericResponse(false, ArchiSteamFarm.Localization.Strings.BotNotConnected));
			}

			(JsonDocument? marketHistory, Uri source) = await WebRequest.GetMarketHistory(bot, page).ConfigureAwait(false);
			if (marketHistory == null) {
				return BadRequest(new GenericResponse(false, Strings.MarketListingsFetchFailed));
			}

			return Ok(new GenericResponse<SteamData<JsonDocument>>(true, new SteamData<JsonDocument>(bot, marketHistory, source, page, null)));
		}

		[HttpGet("{botName:required}/InventoryHistory")]
		[EndpointSummary("Retrieves inventory history data for given bot.")]
		[ProducesResponseType(typeof(GenericResponse<SteamData<Steam.InventoryHistoryResponse>>), (int) HttpStatusCode.OK)]
		[ProducesResponseType(typeof(GenericResponse), (int) HttpStatusCode.BadRequest)]
		public async Task<ActionResult<GenericResponse>> InventoryHistory(string botName, uint? startTime = null, uint? timeFrac = null, string? s = null) {
			if (string.IsNullOrEmpty(botName)) {
				throw new ArgumentNullException(nameof(botName));
			}

			Bot? bot = Bot.GetBot(botName);
			if (bot == null) {
				return BadRequest(new GenericResponse(false, string.Format(ArchiSteamFarm.Localization.Strings.BotNotFound, botName)));
			}
			
			if (!bot.IsConnectedAndLoggedOn) {
				return BadRequest(new GenericResponse(false, ArchiSteamFarm.Localization.Strings.BotNotConnected));
			}

			Steam.InventoryHistoryCursor? cursor = null;
			if (startTime != null && timeFrac != null && s != null) {
				cursor = new Steam.InventoryHistoryCursor(startTime.Value, timeFrac.Value, s);
			} else if (timeFrac != null || s != null) {
				return BadRequest(new GenericResponse(false, Strings.InventoryHistoryInvalidCursor));
			}

			Steam.InventoryHistoryResponse? inventoryHistory = null; 
			Uri? source = null;
			try {
				(inventoryHistory, source) = await WebRequest.GetInventoryHistory(bot, DataHandler.InventoryHistoryAppFilter, cursor, startTime).ConfigureAwait(false);
			} catch (InventoryHistoryException) {
				return BadRequest(new GenericResponse(false, Strings.RateLimitExceeded));
			}
			if (inventoryHistory == null || !inventoryHistory.Success) {
				return BadRequest(new GenericResponse(false, Strings.InventoryHistoryFetchFailed));
			}

			return Ok(new GenericResponse<SteamData<Steam.InventoryHistoryResponse>>(true, new SteamData<Steam.InventoryHistoryResponse>(bot, inventoryHistory, source!, startTime, cursor)));
		}

		[HttpGet("{botName:required}/GetBadgeInfo/{appID:required}")]
		[EndpointSummary("Retrieves badge info for given bot.")]
		[ProducesResponseType(typeof(GenericResponse<JsonDocument>), (int) HttpStatusCode.OK)]
		[ProducesResponseType(typeof(GenericResponse), (int) HttpStatusCode.BadRequest)]
		public async Task<ActionResult<GenericResponse>> GetBadgeInfo(string botName, uint appID, uint border = 0) {
			if (string.IsNullOrEmpty(botName)) {
				throw new ArgumentNullException(nameof(botName));
			}

			Bot? bot = Bot.GetBot(botName);
			if (bot == null) {
				return BadRequest(new GenericResponse(false, string.Format(ArchiSteamFarm.Localization.Strings.BotNotFound, botName)));
			}
			
			if (!bot.IsConnectedAndLoggedOn) {
				return BadRequest(new GenericResponse(false, ArchiSteamFarm.Localization.Strings.BotNotConnected));
			}

			JsonDocument? badgeInfo = await WebRequest.GetBadgeInfo(bot, appID, border).ConfigureAwait(false);
			if (badgeInfo == null) {
				return BadRequest(new GenericResponse(false, Strings.BadgeInfoFetchFailed));
			}

			return Ok(new GenericResponse<JsonDocument>(true, badgeInfo));
		}

		[HttpGet("{botNames:required}/GetPriceHistory/{appID:required}/{hashName:required}")]
		[EndpointSummary("Retrieves price history for market items.")]
		[ProducesResponseType(typeof(GenericResponse<JsonDocument>), (int) HttpStatusCode.OK)]
		[ProducesResponseType(typeof(GenericResponse), (int) HttpStatusCode.BadRequest)]
		public async Task<ActionResult<GenericResponse>> GetPriceHistory(string botNames, uint appID, string hashName) {
			if (string.IsNullOrEmpty(botNames)) {
				throw new ArgumentNullException(nameof(botNames));
			}

			HashSet<Bot>? bots = Bot.GetBots(botNames);
			if ((bots == null) || (bots.Count == 0)) {
				return BadRequest(new GenericResponse(false, string.Format(ArchiSteamFarm.Localization.Strings.BotNotFound, botNames)));
			}

			Bot? bot = bots.FirstOrDefault(static bot => bot.IsConnectedAndLoggedOn);
			if (bot == null) {
				return BadRequest(new GenericResponse(false, ArchiSteamFarm.Localization.Strings.BotNotConnected));
			}
			
			if (!bot.IsConnectedAndLoggedOn) {
				return BadRequest(new GenericResponse(false, ArchiSteamFarm.Localization.Strings.BotNotConnected));
			}

			JsonDocument? priceHistory = await WebRequest.GetPriceHistory(bot, appID, hashName).ConfigureAwait(false);
			if (priceHistory == null) {
				return BadRequest(new GenericResponse(false, Strings.PriceHistoryFetchFailed));
			}

			return Ok(new GenericResponse<JsonDocument>(true, priceHistory));
		}

		[HttpPost("{botName:required}/RemoveListing/{listingID:required}")]
		[EndpointSummary("Removes the given listing for the given bot.")]
		[ProducesResponseType(typeof(GenericResponse), (int) HttpStatusCode.OK)]
		[ProducesResponseType(typeof(GenericResponse), (int) HttpStatusCode.BadRequest)]
		public async Task<ActionResult<GenericResponse>> RemoveListing(string botName, ulong listingID) {
			if (string.IsNullOrEmpty(botName)) {
				throw new ArgumentNullException(nameof(botName));
			}

			Bot? bot = Bot.GetBot(botName);
			if (bot == null) {
				return BadRequest(new GenericResponse(false, string.Format(ArchiSteamFarm.Localization.Strings.BotNotFound, botName)));
			}

			if (!bot.IsConnectedAndLoggedOn) {
				return BadRequest(new GenericResponse(false, ArchiSteamFarm.Localization.Strings.BotNotConnected));
			}

			bool success = await WebRequest.RemoveListing(bot, listingID).ConfigureAwait(false);
			if (!success) {
				return BadRequest(new GenericResponse(false, Strings.RemoveListingFailed));
			}

			return Ok(new GenericResponse(true, string.Format(Strings.ListingsRemovedSuccess, 1)));
		}

		[HttpPost("{botName:required}/CreateListing/")]
		[EndpointSummary("Create a listing for the given bot.")]
		[ProducesResponseType(typeof(GenericResponse<JsonDocument>), (int) HttpStatusCode.OK)]
		[ProducesResponseType(typeof(GenericResponse), (int) HttpStatusCode.BadRequest)]
		public async Task<ActionResult<GenericResponse>> CreateListing(string botName, [FromBody] CreateListingRequest request) {
			if (string.IsNullOrEmpty(botName)) {
				throw new ArgumentNullException(nameof(botName));
			}

			Bot? bot = Bot.GetBot(botName);
			if (bot == null) {
				return BadRequest(new GenericResponse(false, string.Format(ArchiSteamFarm.Localization.Strings.BotNotFound, botName)));
			}

			if (!bot.IsConnectedAndLoggedOn) {
				return BadRequest(new GenericResponse(false, ArchiSteamFarm.Localization.Strings.BotNotConnected));
			}

			JsonDocument? response = await WebRequest.CreateListing(bot, request.AppID, request.ContextID, request.AssetID, request.Price, request.Amount).ConfigureAwait(false);
			if (response == null) {
				return BadRequest(new GenericResponse(false, Strings.CreateListingFailed));
			}

			return Ok(new GenericResponse<JsonDocument>(true, response));
		}

		[HttpPost("{botName:required}/UpdateListing/")]
		[EndpointSummary("Updates a listing for the given bot.")]
		[ProducesResponseType(typeof(GenericResponse<JsonDocument>), (int) HttpStatusCode.OK)]
		[ProducesResponseType(typeof(GenericResponse), (int) HttpStatusCode.BadRequest)]
		public async Task<ActionResult<GenericResponse>> UpdateListing(string botName, [FromBody] UpdateListingRequest request) {
			if (string.IsNullOrEmpty(botName)) {
				throw new ArgumentNullException(nameof(botName));
			}

			Bot? bot = Bot.GetBot(botName);
			if (bot == null) {
				return BadRequest(new GenericResponse(false, string.Format(ArchiSteamFarm.Localization.Strings.BotNotFound, botName)));
			}

			if (!bot.IsConnectedAndLoggedOn) {
				return BadRequest(new GenericResponse(false, ArchiSteamFarm.Localization.Strings.BotNotConnected));
			}

			JsonDocument? response = await WebRequest.UpdateListing(bot, request.ListingID, request.Price, request.Currency).ConfigureAwait(false);
			if (response == null) {
				return BadRequest(new GenericResponse(false, Strings.UpdateListingFailed));
			}

			return Ok(new GenericResponse<JsonDocument>(true, response));
		}

		[HttpGet("{botNames:required}/GetOrderBook/{appID:required}/{hashName:required}")]
		[EndpointSummary("Retrieves price history for market items.")]
		[ProducesResponseType(typeof(GenericResponse<JsonDocument>), (int) HttpStatusCode.OK)]
		[ProducesResponseType(typeof(GenericResponse), (int) HttpStatusCode.BadRequest)]
		public async Task<ActionResult<GenericResponse>> GetOrderBook(string botNames, uint appID, string hashName) {
			if (string.IsNullOrEmpty(botNames)) {
				throw new ArgumentNullException(nameof(botNames));
			}

			HashSet<Bot>? bots = Bot.GetBots(botNames);
			if ((bots == null) || (bots.Count == 0)) {
				return BadRequest(new GenericResponse(false, string.Format(ArchiSteamFarm.Localization.Strings.BotNotFound, botNames)));
			}

			Bot? bot = bots.FirstOrDefault(static bot => bot.IsConnectedAndLoggedOn);
			if (bot == null) {
				return BadRequest(new GenericResponse(false, ArchiSteamFarm.Localization.Strings.BotNotConnected));
			}
			
			if (!bot.IsConnectedAndLoggedOn) {
				return BadRequest(new GenericResponse(false, ArchiSteamFarm.Localization.Strings.BotNotConnected));
			}

			JsonDocument? orderBook = await WebRequest.GetOrderBook(bot, appID, hashName).ConfigureAwait(false);
			if (orderBook == null) {
				return BadRequest(new GenericResponse(false, Strings.PriceHistoryFetchFailed));
			}

			return Ok(new GenericResponse<JsonDocument>(true, orderBook));
		}

		[HttpGet("{botNames:required}/GetMarketListingInfo/{appID:required}/{hashName:required}")]
		[EndpointSummary("Retrieves info about a market item.")]
		[ProducesResponseType(typeof(GenericResponse<JsonObject>), (int) HttpStatusCode.OK)]
		[ProducesResponseType(typeof(GenericResponse), (int) HttpStatusCode.BadRequest)]
		public async Task<ActionResult<GenericResponse>> GetMarketListingInfo(string botNames, uint appID, string hashName) {
			if (string.IsNullOrEmpty(botNames)) {
				throw new ArgumentNullException(nameof(botNames));
			}

			HashSet<Bot>? bots = Bot.GetBots(botNames);
			if ((bots == null) || (bots.Count == 0)) {
				return BadRequest(new GenericResponse(false, string.Format(ArchiSteamFarm.Localization.Strings.BotNotFound, botNames)));
			}

			Bot? bot = bots.FirstOrDefault(static bot => bot.IsConnectedAndLoggedOn);
			if (bot == null) {
				return BadRequest(new GenericResponse(false, ArchiSteamFarm.Localization.Strings.BotNotConnected));
			}
			
			if (!bot.IsConnectedAndLoggedOn) {
				return BadRequest(new GenericResponse(false, ArchiSteamFarm.Localization.Strings.BotNotConnected));
			}

			JsonObject? marketListing = await WebRequest.GetMarketListing(bot, appID, hashName).ConfigureAwait(false);
			if (marketListing == null) {
				return BadRequest(new GenericResponse(false, Strings.MarketListingFetchFailed));
			}

			return Ok(new GenericResponse<JsonObject>(true, marketListing));
		}
	}
}
