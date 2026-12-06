using System.Text.Json.Serialization;

namespace BoosterManager.IPC {
	public sealed class UpdateListingRequest {
		[JsonInclude]
		[JsonRequired]
		public ulong ListingID { get; private init; }

		[JsonInclude]
		[JsonRequired]
		public uint Price { get; private init; }

		[JsonInclude]
		[JsonRequired]
		public uint Currency { get; private init; }
	}
}