# MarketBuyOrders API Specifications

For use with the [`logbuyorders`](/README.md#log-commands) command.  Configured by the [`MarketBuyOrdersAPI`](/README.md#marketbuyordersapi) setting.

Alternatively, this same data can be obtained using the `/Api/BoosterManager/{botName}/BuyOrders` [IPC API](/README.md#account-info).

## Request Details

 - **Method**: `POST`
 - **Content-Type**: `application/json`

## Request Body
  
Property | Type | Description
--- | --- | ---
`steamid`|`ulong`|SteamID of the bot that `data` belongs to
`source`|`string`|`null`
`data`|`array`|All of the `data[rgItems]` objects from all of the pages of `https://steamcommunity.com/market/actions?q=QueryMyBuyOrders&qp=[0,50,true]`

> [!NOTE]
> Pagination here is not supported.  While `source` does support pagination, the plugin will automatically combine all pages into one such that `data` contains all buy orders for the bot.

---

## Response Details

 - **Content-Type**: `application/json`

## Response Body

Property | Type | Required | Description
--- | --- | --- | ---
`success`|`bool`|Yes|Whether your operations succeeded or failed.
`message`|`string`|No|A custom message that will be displayed in place of the default succeed/fail message
`show_message`|`bool`|No|Whether or not to show any message
