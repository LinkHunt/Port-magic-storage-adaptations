# API Report

Dibuat oleh Modding API Extractor 1.0.0 pada 2026-12-11T20:54:19+00:00

- Input: `/storage/emulated/0/Download/SteamWorkshop/Mods/Magic Storage/Source - 2025.7/Components/TEStorageHeart.cs` (cs)
- Analisis statis saja: kode mod **tidak dijalankan**, input **tidak diubah**.
- Confidence: HIGH = struktur sintaks/metadata langsung, MEDIUM = pola kuat, LOW = regex/teks (dugaan).
- Semua entri adalah *penggunaan/deklarasi di mod*, bukan bukti bahwa API ada di BunnyLoader (lihat bagian Compatibility).

## Manifest

manifest.json: NOT AVAILABLE

## Struktur

1 file, 0 folder, 36081 byte. Per kategori: {'csharp': 1}

## Class (0)

_(kosong)_

## Hooks

Ringkasan: {'override': 10, 'possible_hook_by_name': 3}

### Network (2)

**Terverifikasi sintaks (HIGH)**

| Jenis | Nama | Conf | Lokasi | Bukti |
|---|---|---|---|---|
| override | NetSend | HIGH | TEStorageHeart.cs:1144 | public override void NetSend(BinaryWriter writer) |
| override | NetReceive | HIGH | TEStorageHeart.cs:1155 | public override void NetReceive(BinaryReader reader) |

### Unknown (11)

**Terverifikasi sintaks (HIGH)**

| Jenis | Nama | Conf | Lokasi | Bukti |
|---|---|---|---|---|
| override | OnKill | HIGH | TEStorageHeart.cs:122 | public override void OnKill() |
| override | ValidTile | HIGH | TEStorageHeart.cs:128 | public override bool ValidTile(Tile tile) |
| override | GetHeart | HIGH | TEStorageHeart.cs:137 | public override TEStorageHeart GetHeart() |
| override | OnConnectComponent | HIGH | TEStorageHeart.cs:193 | protected override void OnConnectComponent(TEStorageComponent component) |
| override | OnDisconnectComponent | HIGH | TEStorageHeart.cs:208 | protected override void OnDisconnectComponent(TEStorageComponent component) |
| override | Update | HIGH | TEStorageHeart.cs:223 | public override void Update() |
| override | SaveData | HIGH | TEStorageHeart.cs:1084 | public override void SaveData(TagCompound tag) |
| override | LoadData | HIGH | TEStorageHeart.cs:1124 | public override void LoadData(TagCompound tag) |

**Dugaan (MEDIUM/LOW)**

| Jenis | Nama | Conf | Lokasi | Bukti |
|---|---|---|---|---|
| possible_hook_by_name | ReceiveDepositHistoryChunk | LOW | TEStorageHeart.cs:1194 | void ReceiveDepositHistoryChunk(BinaryReader reader) |
| possible_hook_by_name | UpdateDepositHistory | LOW | TEStorageHeart.cs:1248 | void UpdateDepositHistory(int[] additions, int[] removals) |
| possible_hook_by_name | ReceiveHistory | LOW | TEStorageHeart.cs:1288 | void ReceiveHistory(BinaryReader reader) |

## Registrasi

### Content class

Turunan tipe konten BUKAN otomatis teregistrasi; lihat registration_status.

_(kosong)_

## Lifecycle

### Unknown

| Method | Class | Jenis | Conf | Lokasi |
|---|---|---|---|---|
| Update | MagicStorage.Components.TEStorageHeart | override | HIGH | TEStorageHeart.cs:223 |
| SaveData | MagicStorage.Components.TEStorageHeart | override | HIGH | TEStorageHeart.cs:1084 |
| LoadData | MagicStorage.Components.TEStorageHeart | override | HIGH | TEStorageHeart.cs:1124 |
| NetSend | MagicStorage.Components.TEStorageHeart | override | HIGH | TEStorageHeart.cs:1144 |
| NetReceive | MagicStorage.Components.TEStorageHeart | override | HIGH | TEStorageHeart.cs:1155 |

## API Usage

654 kemunculan, 283 API unik. Per jenis: {'constructor_call': 41, 'type_reference': 149, 'invocation': 193, 'member_access': 199, 'local_method_call': 63, 'extension_method_call_candidate': 7, 'inheritance': 2}

| API | Jenis | Jumlah | Conf | Signature | Pertama |
|---|---|---|---|---|---|
| Item | type_reference | 39 | LOW | UNKNOWN | TEStorageHeart.cs:51 |
| GetStorageUnits | local_method_call | 15 | MEDIUM | UNKNOWN | TEStorageHeart.cs:188 |
| TEStorageUnit | type_reference | 14 | MEDIUM | UNKNOWN | TEStorageHeart.cs:536 |
| op.type | member_access | 14 | LOW | UNKNOWN | TEStorageHeart.cs:266 |
| Main.netMode | member_access | 13 | MEDIUM | UNKNOWN | TEStorageHeart.cs:227 |
| ModPacket | type_reference | 12 | LOW | UNKNOWN | TEStorageHeart.cs:272 |
| op.client | member_access | 11 | LOW | UNKNOWN | TEStorageHeart.cs:274 |
| List | type_reference | 10 | LOW | UNKNOWN | TEStorageHeart.cs:66 |
| TEAbstractStorageUnit | type_reference | 10 | LOW | UNKNOWN | TEStorageHeart.cs:188 |
| reader.ReadInt32 | invocation | 8 | LOW | UNKNOWN | TEStorageHeart.cs:422 |
| Item | constructor_call | 7 | MEDIUM | UNKNOWN | TEStorageHeart.cs:422 |
| ItemIO.Send | invocation | 7 | MEDIUM | UNKNOWN | TEStorageHeart.cs:273 |
| NetHelper.SendRefreshNetworkItems | invocation | 7 | MEDIUM | UNKNOWN | TEStorageHeart.cs:229 |
| op.item.type | member_access | 7 | LOW | UNKNOWN | TEStorageHeart.cs:268 |
| List | constructor_call | 6 | MEDIUM | UNKNOWN | TEStorageHeart.cs:297 |
| NetOperation | constructor_call | 6 | MEDIUM | UNKNOWN | TEStorageHeart.cs:399 |
| Operation | type_reference | 6 | LOW | UNKNOWN | TEStorageHeart.cs:51 |
| PrepareServerResult | local_method_call | 6 | MEDIUM | UNKNOWN | TEStorageHeart.cs:272 |
| ResetCompactStage | local_method_call | 6 | MEDIUM | UNKNOWN | TEStorageHeart.cs:706 |
| StoragePlayer.IsClientViewingHeart | invocation | 6 | MEDIUM | UNKNOWN | TEStorageHeart.cs:702 |
| op.item | member_access | 6 | LOW | UNKNOWN | TEStorageHeart.cs:269 |
| typesToRefresh.Add | invocation | 6 | LOW | UNKNOWN | TEStorageHeart.cs:268 |
| DepositItem | local_method_call | 5 | MEDIUM | UNKNOWN | TEStorageHeart.cs:282 |
| HashSet | constructor_call | 5 | MEDIUM | UNKNOWN | TEStorageHeart.cs:83 |
| HashSet | type_reference | 5 | LOW | UNKNOWN | TEStorageHeart.cs:83 |
| NetHelper.ProcessUpdateQueue | invocation | 5 | MEDIUM | UNKNOWN | TEStorageHeart.cs:313 |
| PrepareClientRequest | local_method_call | 5 | MEDIUM | UNKNOWN | TEStorageHeart.cs:714 |
| SecuritySystem.CreateAccessContext | invocation | 5 | MEDIUM | UNKNOWN | TEStorageHeart.cs:263 |
| TagCompound | type_reference | 5 | LOW | UNKNOWN | TEStorageHeart.cs:1084 |
| packet.Send | invocation | 5 | LOW | UNKNOWN | TEStorageHeart.cs:274 |
| BinaryReader | type_reference | 4 | LOW | UNKNOWN | TEStorageHeart.cs:387 |
| ItemIO.Receive | invocation | 4 | MEDIUM | UNKNOWN | TEStorageHeart.cs:398 |
| MagicUI.SetNextCollectionsToRefresh | invocation | 4 | MEDIUM | UNKNOWN | TEStorageHeart.cs:704 |
| NetHelper.StartUpdateQueue | invocation | 4 | MEDIUM | UNKNOWN | TEStorageHeart.cs:296 |
| Player | type_reference | 4 | LOW | UNKNOWN | TEStorageHeart.cs:727 |
| ReducedItem | constructor_call | 4 | MEDIUM | UNKNOWN | TEStorageHeart.cs:280 |
| SecuritySystem.AccessibleFromContext | invocation | 4 | MEDIUM | UNKNOWN | TEStorageHeart.cs:470 |
| _uniqueItemsPutHistory.Add | invocation | 4 | LOW | UNKNOWN | TEStorageHeart.cs:690 |
| coinsQty.Add | invocation | 4 | LOW | UNKNOWN | TEStorageHeart.cs:475 |
| storage.stack | member_access | 4 | LOW | UNKNOWN | TEStorageHeart.cs:1013 |
| writer.Write | invocation | 4 | LOW | UNKNOWN | TEStorageHeart.cs:1150 |
| HasItem | local_method_call | 3 | MEDIUM | UNKNOWN | TEStorageHeart.cs:332 |
| MagicStorageMod.Instance | member_access | 3 | MEDIUM | UNKNOWN | TEStorageHeart.cs:449 |
| MagicUI.SetRefresh | invocation | 3 | MEDIUM | UNKNOWN | TEStorageHeart.cs:1042 |
| Obsolete_environmentAccesses | local_method_call | 3 | MEDIUM | UNKNOWN | TEStorageHeart.cs:204 |
| Obsolete_remoteAccesses | local_method_call | 3 | MEDIUM | UNKNOWN | TEStorageHeart.cs:200 |
| Operation.DeleteUnloadedGlobalItemData | member_access | 3 | MEDIUM | UNKNOWN | TEStorageHeart.cs:351 |
| Operation.Deposit | member_access | 3 | MEDIUM | UNKNOWN | TEStorageHeart.cs:278 |
| Operation.DepositAll | member_access | 3 | MEDIUM | UNKNOWN | TEStorageHeart.cs:294 |
| Operation.Withdraw | member_access | 3 | MEDIUM | UNKNOWN | TEStorageHeart.cs:266 |
| Operation.WithdrawAllAndDestroy | member_access | 3 | MEDIUM | UNKNOWN | TEStorageHeart.cs:329 |
| Operation.WithdrawToInventory | member_access | 3 | MEDIUM | UNKNOWN | TEStorageHeart.cs:266 |
| ReducedItem | type_reference | 3 | LOW | UNKNOWN | TEStorageHeart.cs:280 |
| TEEnvironmentAccess | type_reference | 3 | MEDIUM | UNKNOWN | TEStorageHeart.cs:202 |
| TERemoteAccess | type_reference | 3 | MEDIUM | UNKNOWN | TEStorageHeart.cs:198 |
| Withdraw | local_method_call | 3 | MEDIUM | UNKNOWN | TEStorageHeart.cs:269 |
| _uniqueItemsPutHistory.Clear | invocation | 3 | LOW | UNKNOWN | TEStorageHeart.cs:1167 |
| history.Length | member_access | 3 | LOW | UNKNOWN | TEStorageHeart.cs:1175 |
| i.type | type_reference | 3 | LOW | UNKNOWN | TEStorageHeart.cs:539 |
| item.stack | member_access | 3 | LOW | UNKNOWN | TEStorageHeart.cs:483 |
| op.item.stack | member_access | 3 | LOW | UNKNOWN | TEStorageHeart.cs:289 |
| storageUnit.HasItem | invocation | 3 | LOW | UNKNOWN | TEStorageHeart.cs:803 |
| storageUnit.IsEmpty | member_access | 3 | LOW | UNKNOWN | TEStorageHeart.cs:536 |
| toDeposit.IsAir | member_access | 3 | LOW | UNKNOWN | TEStorageHeart.cs:661 |
| toDeposit.newAndShiny | member_access | 3 | LOW | UNKNOWN | TEStorageHeart.cs:677 |
| tryMove.IsAir | member_access | 3 | LOW | UNKNOWN | TEStorageHeart.cs:551 |
| withdrawn.stack | member_access | 3 | LOW | UNKNOWN | TEStorageHeart.cs:817 |
| AuditSystem.ReportItemDeposit | invocation | 2 | MEDIUM | UNKNOWN | TEStorageHeart.cs:291 |
| AuditSystem.ReportItemWithdraw | invocation | 2 | MEDIUM | UNKNOWN | TEStorageHeart.cs:275 |
| BinaryWriter | type_reference | 2 | LOW | UNKNOWN | TEStorageHeart.cs:1144 |
| BitArray | constructor_call | 2 | MEDIUM | UNKNOWN | TEStorageHeart.cs:1147 |
| BitArray | type_reference | 2 | LOW | UNKNOWN | TEStorageHeart.cs:1147 |
| Color.Red | member_access | 2 | MEDIUM | UNKNOWN | TEStorageHeart.cs:925 |
| ConnectedComponentManager | type_reference | 2 | LOW | UNKNOWN | TEStorageHeart.cs:172 |
| FilteringOptionLoader.Definitions.Recent.Type | member_access | 2 | MEDIUM | UNKNOWN | TEStorageHeart.cs:1240 |
| FilteringOptionLoader.Selected | member_access | 2 | MEDIUM | UNKNOWN | TEStorageHeart.cs:1240 |
| Language.GetTextValue | invocation | 2 | MEDIUM | UNKNOWN | TEStorageHeart.cs:925 |
| Main.NewText | invocation | 2 | MEDIUM | UNKNOWN | TEStorageHeart.cs:925 |
| NetHelper.ClientInformStorageHeartUsage | invocation | 2 | MEDIUM | UNKNOWN | TEStorageHeart.cs:161 |
| Operation.WithdrawThenTryModuleInventory | member_access | 2 | MEDIUM | UNKNOWN | TEStorageHeart.cs:361 |
| Operation.WithdrawToInventoryThenTryModuleInventory | member_access | 2 | MEDIUM | UNKNOWN | TEStorageHeart.cs:361 |
| Point16 | constructor_call | 2 | MEDIUM | UNKNOWN | TEStorageHeart.cs:1132 |
| Point16 | type_reference | 2 | LOW | UNKNOWN | TEStorageHeart.cs:1102 |
| ReadOnlySpan | type_reference | 2 | LOW | UNKNOWN | TEStorageHeart.cs:980 |
| TEStorageComponent | type_reference | 2 | LOW | UNKNOWN | TEStorageHeart.cs:193 |
| TEStorageUnit.SwapItems | invocation | 2 | MEDIUM | UNKNOWN | TEStorageHeart.cs:538 |
| TagCompound | constructor_call | 2 | MEDIUM | UNKNOWN | TEStorageHeart.cs:1104 |
| TryDeposit | local_method_call | 2 | MEDIUM | UNKNOWN | TEStorageHeart.cs:731 |
| TryWithdraw | local_method_call | 2 | MEDIUM | UNKNOWN | TEStorageHeart.cs:500 |
| _items.Count | member_access | 2 | LOW | UNKNOWN | TEStorageHeart.cs:747 |
| _workingHistory.Clear | invocation | 2 | LOW | UNKNOWN | TEStorageHeart.cs:1203 |
| _workingHistory.Count | member_access | 2 | LOW | UNKNOWN | TEStorageHeart.cs:1218 |
| bitArray.CopyTo | invocation | 2 | LOW | UNKNOWN | TEStorageHeart.cs:1149 |
| clone.stack | member_access | 2 | LOW | UNKNOWN | TEStorageHeart.cs:990 |
| inactiveUnit.WithdrawStack | invocation | 2 | LOW | UNKNOWN | TEStorageHeart.cs:545 |
| int | constructor_call | 2 | MEDIUM | UNKNOWN | TEStorageHeart.cs:693 |
| item.IsAir | member_access | 2 | LOW | UNKNOWN | TEStorageHeart.cs:270 |
| item.type | member_access | 2 | LOW | UNKNOWN | TEStorageHeart.cs:481 |
| item2.stack | member_access | 2 | LOW | UNKNOWN | TEStorageHeart.cs:308 |
| items.Count | member_access | 2 | LOW | UNKNOWN | TEStorageHeart.cs:741 |
| leftOvers.Count | member_access | 2 | LOW | UNKNOWN | TEStorageHeart.cs:314 |
| netItem.Stack | member_access | 2 | LOW | UNKNOWN | TEStorageHeart.cs:289 |
| netItem2.Stack | member_access | 2 | LOW | UNKNOWN | TEStorageHeart.cs:308 |
| reader.ReadByte | invocation | 2 | LOW | UNKNOWN | TEStorageHeart.cs:410 |
| result.IsAir | member_access | 2 | LOW | UNKNOWN | TEStorageHeart.cs:810 |
| result.stack | member_access | 2 | LOW | UNKNOWN | TEStorageHeart.cs:830 |
| storageUnit.Inactive | member_access | 2 | LOW | UNKNOWN | TEStorageHeart.cs:589 |
| storageUnit.TryWithdraw | invocation | 2 | LOW | UNKNOWN | TEStorageHeart.cs:807 |
| storageUnit.items.Select | extension_method_call_candidate | 2 | LOW | UNKNOWN | TEStorageHeart.cs:539 |
| storageUnit2.DepositItem | invocation | 2 | LOW | UNKNOWN | TEStorageHeart.cs:554 |
| tag.GetList | invocation | 2 | LOW | UNKNOWN | TEStorageHeart.cs:1130 |
| tagEnvironment.GetShort | invocation | 2 | LOW | UNKNOWN | TEStorageHeart.cs:1136 |
| tagRemote.GetShort | invocation | 2 | LOW | UNKNOWN | TEStorageHeart.cs:1132 |
| tagRemote.Set | invocation | 2 | LOW | UNKNOWN | TEStorageHeart.cs:1105 |
| tempCoin.SetDefaults | invocation | 2 | LOW | UNKNOWN | TEStorageHeart.cs:498 |
| tempCoin.stack | member_access | 2 | LOW | UNKNOWN | TEStorageHeart.cs:499 |
| toDeposit.stack | member_access | 2 | LOW | UNKNOWN | TEStorageHeart.cs:662 |
| tryMove.type | member_access | 2 | LOW | UNKNOWN | TEStorageHeart.cs:553 |
| unit.IsEmpty | member_access | 2 | LOW | UNKNOWN | TEStorageHeart.cs:528 |
| val.Send | invocation | 2 | LOW | UNKNOWN | TEStorageHeart.cs:336 |
| withdrawn.IsAir | member_access | 2 | LOW | UNKNOWN | TEStorageHeart.cs:808 |
| AuditSystem.ReportControlDeleteUnloadedData | invocation | 1 | MEDIUM | UNKNOWN | TEStorageHeart.cs:358 |
| AuditSystem.ReportControlDeleteUnloadedItems | invocation | 1 | MEDIUM | UNKNOWN | TEStorageHeart.cs:343 |
| AuditSystem.ReportItemDeletion | invocation | 1 | MEDIUM | UNKNOWN | TEStorageHeart.cs:347 |
| CompactCoins | local_method_call | 1 | MEDIUM | UNKNOWN | TEStorageHeart.cs:237 |
| CompactOne | local_method_call | 1 | MEDIUM | UNKNOWN | TEStorageHeart.cs:240 |
| ComponentManager.GetEnvironmentAccessEntities | invocation | 1 | MEDIUM | UNKNOWN | TEStorageHeart.cs:178 |
| ConcurrentQueue | constructor_call | 1 | MEDIUM | UNKNOWN | TEStorageHeart.cs:74 |
| ConcurrentQueue | type_reference | 1 | LOW | UNKNOWN | TEStorageHeart.cs:74 |
| ConditionalWeakTable | type_reference | 1 | LOW | UNKNOWN | TEStorageHeart.cs:980 |
| Defragment | local_method_call | 1 | MEDIUM | UNKNOWN | TEStorageHeart.cs:516 |
| DestroyUnloadedGlobalItemData | local_method_call | 1 | MEDIUM | UNKNOWN | TEStorageHeart.cs:353 |
| Dictionary | constructor_call | 1 | MEDIUM | UNKNOWN | TEStorageHeart.cs:474 |
| Dictionary | type_reference | 1 | LOW | UNKNOWN | TEStorageHeart.cs:474 |
| EmptyInactive | local_method_call | 1 | MEDIUM | UNKNOWN | TEStorageHeart.cs:512 |
| Enumerable.Concat | invocation | 1 | MEDIUM | UNKNOWN | TEStorageHeart.cs:173 |
| EnvironmentModule | type_reference | 1 | LOW | UNKNOWN | TEStorageHeart.cs:183 |
| GetEnvironmentSimulators | local_method_call | 1 | MEDIUM | UNKNOWN | TEStorageHeart.cs:183 |
| GetStoredItems | local_method_call | 1 | MEDIUM | UNKNOWN | TEStorageHeart.cs:479 |
| ItemTypeOrderedSet | constructor_call | 1 | MEDIUM | UNKNOWN | TEStorageHeart.cs:78 |
| ItemTypeOrderedSet | type_reference | 1 | LOW | UNKNOWN | TEStorageHeart.cs:78 |
| MagicStorageConfig.GlowNewItems | member_access | 1 | MEDIUM | UNKNOWN | TEStorageHeart.cs:678 |
| Main.player | member_access | 1 | MEDIUM | UNKNOWN | TEStorageHeart.cs:146 |
| Math.Ceiling | invocation | 1 | MEDIUM | UNKNOWN | TEStorageHeart.cs:1175 |
| Math.Min | invocation | 1 | MEDIUM | UNKNOWN | TEStorageHeart.cs:1184 |
| ModContent.ItemType | invocation | 1 | MEDIUM | UNKNOWN | TEStorageHeart.cs:341 |
| ModContent.TileType | invocation | 1 | MEDIUM | UNKNOWN | TEStorageHeart.cs:130 |
| NetHelper.SendDepositHistoryUpdate | invocation | 1 | MEDIUM | UNKNOWN | TEStorageHeart.cs:693 |
| NetOperation | type_reference | 1 | LOW | UNKNOWN | TEStorageHeart.cs:391 |
| ObjectSwitch | type_reference | 1 | LOW | UNKNOWN | TEStorageHeart.cs:1013 |

_Daftar lengkap ada di api_usage.json._

## Dependency

- Dari manifest: 0 kelompok
- Referensi build/csproj: 0
- Namespace eksternal (dugaan): `MagicStorage.Common`, `MagicStorage.Common.Systems`, `MagicStorage.Common.Systems.Auditing`, `MagicStorage.CrossMod`
- Library pihak ketiga dari DLL (dugaan): -

## DLL

NOT AVAILABLE (tidak ada .dll di input)


## Peringatan / error

- classes: TypeError: 'NoneType' object is not an iterator

## Batasan

- Tidak ada AST C# penuh: parser adalah pemindai ringan; string interpolasi `$"{...}"` dan kode di blok `#if` ganda dapat terlewat/terhitung dobel.
- Property vs field tidak dapat dibedakan dari sintaks; ditandai `member_access`.
- Signature API eksternal selalu UNKNOWN kecuali dari referensi (--compare).
