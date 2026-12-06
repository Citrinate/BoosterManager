using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using SteamKit2;

#pragma warning disable 649
namespace BoosterManager {
	internal static class Steam {
		internal class EResultResponse {
			[JsonInclude]
			[JsonPropertyName("success")]
			[JsonRequired]
			public EResult Result { get; private init; }
		}

		internal sealed class BoosterInfo {
			[JsonInclude]
			[JsonPropertyName("appid")]
			[JsonRequired]
			internal uint AppID { get; private init; }

			[JsonInclude]
			[JsonPropertyName("name")]
			[JsonRequired]
			internal string Name { get; private init; } = "";

			[JsonInclude]
			[JsonPropertyName("series")]
			[JsonRequired]
			internal uint Series { get; private init; }

			[JsonInclude]
			[JsonPropertyName("price")]
			[JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
			[JsonRequired]
			internal uint Price { get; private init; }

			[JsonInclude]
			[JsonPropertyName("unavailable")]
			internal bool Unavailable { get; private init; }

			[JsonInclude]
			[JsonPropertyName("available_at_time")]
			[JsonConverter(typeof(BoosterInfoDateConverter))]
			internal DateTime? AvailableAtTime { get; private init; }
		}

		internal sealed class BoostersResponse {
			[JsonInclude]
			[JsonPropertyName("goo_amount")]
			[JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
			[JsonRequired]
			internal uint GooAmount { get; private init; }

			[JsonInclude]
			[JsonPropertyName("tradable_goo_amount")]
			[JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
			[JsonRequired]
			internal uint TradableGooAmount { get; private init; }

			[JsonInclude]
			[JsonPropertyName("untradable_goo_amount")]
			[JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
			[JsonRequired]
			internal uint UntradableGooAmount { get; private init; }

			[JsonInclude]
			[JsonPropertyName("purchase_result")]
			internal EResultResponse Result { get; private init; } = new();

			[JsonInclude]
			[JsonPropertyName("purchase_eresult")]
			internal EResult PurchaseEResult { get; private init; }
		}

		internal sealed class MarketQuery<T> {
			[JsonInclude]
			[JsonPropertyName("data")]
			[JsonRequired]
			internal T Data { get; private init; } = default!;
		}

		internal sealed class MarketHistoryResponse {
			[JsonInclude]
			[JsonPropertyName("rgEvents")]
			[JsonRequired]
			internal List<JsonElement> Events { get; private init; } = new();
		}
		
		internal sealed class MarketListingsResponse {
			[JsonInclude]
			[JsonPropertyName("eResult")]
			[JsonRequired]
			internal EResult Result { get; private init; }

			[JsonInclude]
			[JsonPropertyName("bMore")]
			[JsonRequired]
			internal bool More { get; private init; }

			[JsonInclude]
			[JsonPropertyName("cTotalListings")]
			[JsonRequired]
			internal uint TotalListings { get; private init; }

			[JsonInclude]
			[JsonPropertyName("rgListings")]
			[JsonRequired]
			internal List<JsonElement> Listings { get; private init; } = new();
		}
		
		internal sealed class MarketListingsItemResponse {
			[JsonInclude]
			[JsonPropertyName("listing")]
			[JsonRequired]
			internal MarketListingsItemListingResponse Listing { get; private init; } = null!;

			[JsonInclude]
			[JsonPropertyName("description")]
			[JsonRequired]
			internal MarketListingsItemDescriptionResponse Description { get; private init; } = null!;
		}

		internal sealed class MarketListingsItemListingResponse {
			[JsonInclude]
			[JsonPropertyName("listingid")]
			[JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)]
			[JsonRequired]
			internal ulong ListingID { get; private init; }

			[JsonInclude]
			[JsonPropertyName("price")]
			[JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)]
			[JsonRequired]
			internal uint Price { get; private init; }

			[JsonInclude]
			[JsonPropertyName("asset")]
			[JsonRequired]
			internal MarketListingsItemListingAssetResponse Asset { get; private init; } = null!;
		}

		internal sealed class MarketListingsItemListingAssetResponse {
			[JsonInclude]
			[JsonPropertyName("appid")]
			[JsonRequired]
			internal uint AppID { get; private init; }

			[JsonInclude]
			[JsonPropertyName("contextid")]
			[JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)]
			[JsonRequired]
			internal ulong ContextID { get; private init; }

			[JsonInclude]
			[JsonPropertyName("classid")]
			[JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)]
			[JsonRequired]
			internal ulong ClassID { get; private init; }
		}

		internal sealed class MarketListingsItemDescriptionResponse {
			[JsonInclude]
			[JsonPropertyName("name")]
			[JsonRequired]
			internal string Name { get; private init; } = null!;

			[JsonInclude]
			[JsonPropertyName("market_name")]
			[JsonRequired]
			internal string MarketName { get; private init; } = null!;

			[JsonInclude]
			[JsonPropertyName("market_hash_name")]
			[JsonRequired]
			internal string MarketHashName { get; private init; } = null!;

			[JsonInclude]
			[JsonPropertyName("type")]
			[JsonRequired]
			internal string Type { get; private init; } = null!;
		}

		internal sealed class BuyOrdersResponse {
			[JsonInclude]
			[JsonPropertyName("eResult")]
			[JsonRequired]
			internal EResult Result { get; private init; }

			[JsonInclude]
			[JsonPropertyName("bMore")]
			[JsonRequired]
			internal bool More { get; private init; }

			[JsonInclude]
			[JsonPropertyName("cTotalBuyOrders")]
			[JsonRequired]
			internal uint TotalListings { get; private init; }

			[JsonInclude]
			[JsonPropertyName("rgBuyOrders")]
			[JsonRequired]
			internal List<JsonElement> BuyOrders { get; private init; } = new();
		}

		internal sealed class BuyOrdersItemResponse {
			[JsonInclude]
			[JsonPropertyName("order")]
			[JsonRequired]
			internal BuyOrdersItemOrderResponse Order { get; private init; } = null!;
		}

		internal sealed class BuyOrdersItemOrderResponse {
			[JsonInclude]
			[JsonPropertyName("buy_orderid")]
			[JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)]
			[JsonRequired]
			internal ulong BuyOrderID { get; private init; }

			[JsonInclude]
			[JsonPropertyName("price")]
			[JsonRequired]
			internal long Price { get; private init; }

			[JsonInclude]
			[JsonPropertyName("quantity_remaining")]
			[JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)]
			[JsonRequired]
			internal uint QuantityRemaining { get; private init; }
		}

		internal sealed class InventoryHistoryCursor {
			[JsonInclude]
			[JsonPropertyName("time")]
			[JsonRequired]
			internal uint Time { get; private init; }

			[JsonInclude]
			[JsonPropertyName("time_frac")]
			[JsonRequired]
			internal uint TimeFrac { get; private init; }

			[JsonInclude]
			[JsonPropertyName("s")]
			[JsonRequired]
			internal string S { get; private init; } = "";

			internal InventoryHistoryCursor(uint time, uint timeFrac, string s) {
				Time = time;
				TimeFrac = timeFrac;
				S = s;
			}
		}

		internal sealed class InventoryHistoryResponse {
			[JsonInclude]
			[JsonPropertyName("success")]
			[JsonRequired]
			internal bool Success { get; private init; }

			[JsonInclude]
			[JsonPropertyName("error")]
			internal string? Error { get; private init; } = "";

			[JsonInclude]
			[JsonPropertyName("html")]
			internal string Html { get; private init; } = "";

			[JsonInclude]
			[JsonPropertyName("num")]
			internal uint Num { get; private init; } = 0;

			[JsonInclude]
			[JsonPropertyName("descriptions")]
			internal JsonElement? Descriptions { get; private init; }

			[JsonInclude]
			[JsonPropertyName("apps")]
			internal List<JsonNode> Apps { get; private init; } = new();

			[JsonInclude]
			[JsonPropertyName("cursor")]
			internal InventoryHistoryCursor? Cursor { get; private init; }
		}

		internal sealed class ExchangeGooResponse {
			[JsonInclude]
			[JsonPropertyName("success")]
			[JsonRequired]
			internal int Success { get; private init; }

			[JsonConstructor]
			private ExchangeGooResponse() { }
		}

		internal sealed class OrderBookResponse {
			[JsonInclude]
			[JsonPropertyName("success")]
			[JsonRequired]
			internal bool Success { get; private init; }

			[JsonInclude]
			[JsonPropertyName("data")]
			[JsonRequired]
			internal OrderBookDataResponse Data { get; private init; } = null!;
		}

		internal sealed class OrderBookDataResponse {
			[JsonInclude]
			[JsonPropertyName("amtMaxBuyOrder")]
			[JsonRequired]
			internal uint? MaxBuyOrder = null;

			[JsonInclude]
			[JsonPropertyName("amtMinSellOrder")]
			[JsonRequired]
			internal uint? MinSellOrder = null;
		}

		internal enum TradabilityPreference {
			Tradable = 1,
			Default = 2,
			Untradable = 3
		}

		// https://stackoverflow.com/a/51319347
		// internal sealed class BoosterInfoDateConverter : JsonConverter {
		internal sealed class BoosterInfoDateConverter : JsonConverter<DateTime> {
			private List<string> DateTimeFormats = new List<string>() {
				"MMM d @ h:mmtt",
				"MMM d, yyyy @ h:mmtt",
				"d MMM @ h:mmtt",
				"d MMM, yyyy @ h:mmtt"
			};
			
			public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) {
				string? dateString = reader.GetString();
				if (dateString == null) {
					throw new JsonException("Unable to parse null as a date.");
				}

				DateTime date;
				foreach (string format in DateTimeFormats) {
					if (DateTime.TryParseExact(dateString, format, new CultureInfo("en-US"), DateTimeStyles.None, out date)) {
						return date;
					}
				}

				throw new JsonException("Unable to parse \"" + dateString + "\" as a date.");
			}

			public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options) {
				writer.WriteStringValue(value.ToString("s", System.Globalization.CultureInfo.InvariantCulture));
			}
		}
	}
}
#pragma warning restore 649
