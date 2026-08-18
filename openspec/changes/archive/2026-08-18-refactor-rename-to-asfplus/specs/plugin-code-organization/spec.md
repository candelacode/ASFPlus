## MODIFIED Requirements

### Requirement: Plugin entry point contains only ASF lifecycle callbacks
The plugin's main class (`ASFPlus`) SHALL contain only ASF interface implementations and per-bot state management. All CS item logic (filtering, config parsing, forwarding, startup scanning) SHALL be delegated to dedicated internal modules.

#### Scenario: Entry point delegates filtering to utilities
- **WHEN** `OnBotTradeOfferResults` receives trade results
- **THEN** the entry point calls `CSItemUtilities.FilterCsItems()` to filter CS items
- **AND** does not contain inline filtering logic

#### Scenario: Entry point delegates forwarding to forwarder
- **WHEN** CS items are detected by any mechanism
- **THEN** the entry point calls `CSItemForwarder.ForwardCsItemsToMaster()`
- **AND** does not contain inline master validation or `SendInventory` calls
