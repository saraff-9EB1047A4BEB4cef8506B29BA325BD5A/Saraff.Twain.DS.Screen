# План исправления ошибок сертификации TWAIN 2.4

## 1. Цель

Довести `Saraff Screen DS` до прохождения официальной сертификации
`twaincscert` 2.4 (x64 и x86, net48 и net8), не сломав существующее поведение
DS и интеграционные тесты.

Задействованы два репозитория:

- `D:\build\GitHub\Saraff.Twain.DS\Saraff.Twain.DS` — базовая библиотека
  `Saraff.Twain.DS` 1.2.2 (`master`, тег `v1.2.2`).
- `D:\build\GitHub\Saraff.Twain.DS.Screen` — Data Source и упаковка MSI.

Результат текущей проверки: сертификация не пройдена, отчёт
`C:\Users\saraff\Desktop\TWAIN Self Certification\Saraff_Screen_DS_v02.00_\WINDOWS_64\Saraff_Screen_DS_v02.00_.txt`.

## 2. Карта дефектов

| № | Симптом сертификации | Причина | Где исправлять | Проверка |
|---|---|---|---|---|
| 1 | `010`: `CAP_SUPPORTEDDATS` имеет `ItemType = TWTY_UINT16`, требуется `TWTY_UINT32` | В `SupportedDatsDataSourceCapability` объявлен `TwType.UInt16` | `Capabilities/SupportedDatsDataSourceCapability.cs:5`; при необходимости `TwainDefs.cs:552` (`CastToTw`) | Метаданные capability + проверка контейнера `TWON_ARRAY` и 32-битных элементов; сертификация `010` |
| 2 | После `Closeds`/`dsmunload` каждый следующий `OPENDS` возвращает `OPERATIONERROR` | `_EntryPointControlProcessRequest` повторно вызывает `_dsmEntries.Add(appId.Id, ...)`, а статический словарь живёт дольше загрузки DSM | `DataSourceServices.cs:376`; при необходимости очистка в `CloseDS` (`DataSourceServices.cs:323-329`) | Юнит-тест: два `DAT_ENTRYPOINT/MSG_SET` с одним `appId` подряд; полный прогон `010-100` |
| 3 | `030`: `MSG_ENABLEDSUIONLY` возвращает `BADPROTOCOL`; далее каскад неверных кодов для `IMAGELAYOUT`, `DISABLEDS`, `IMAGEMEMXFER/NATIVEXFER` | В `_UserInterfaceProcessRequest` обрабатываются только `EnableDS`/`DisableDS`; `EnableDSUIOnly` (0x0503) отсутствует. Нет проверки состояния для `IMAGELAYOUT SET/RESET` и проверки допустимости сообщения для image-DAT | `DataSource.cs:190-216`; `ImageDataSource.cs:86-130`, `ImageDataSource.cs:167` | Юнит-тесты state 5: `ENABLEDSUIONLY -> SUCCESS`, `IMAGELAYOUT GET -> SUCCESS`, `SET/RESET -> SEQERROR`, `DISABLEDS -> SUCCESS`; сертификация `030` |
| 4 | `090`: после `OPENDS` `CAP_XFERCOUNT = 1`, ожидается `-1` | В `XferCountDataSourceCapability` `Current = Default = 1`; спецификация TWAIN 2.4 и таблица сертификации требуют `-1` | `Capabilities/XferCountDataSourceCapability.cs:43`, `ResetCore` (`:105`) | Тесты `GetCurrent/GetDefault/Reset/ResetAll`; сертификация `090` |
| 5 | `020`: `0x8001 FEEDERXFERCOUNT` — QuerySupport `0x000F` (SET без RESET), fail «Verify SET, RESET with GETs» | Capability разрешает `Set`, но не `Reset` | `Saraff.Twain.DS.Screen/Capabilities/FeederXferCountDataSourceCapability.cs:5` | Тест `QuerySupport` и `RESET`; сертификация `020` |
| 6 | `050`: повторный `EnableDS` с feeder после завершённой серии падает (`Acquire() returned null`, `BUMMER`) | `FEEDERXFERCOUNT` уменьшается до 0 в `Acquire` и не восстанавливается на новую сессию | `Saraff.Twain.DS.Screen/ScreenDataSource.cs:132-146`, `:194-195`, `:247-249` | Юнит-тест «две сессии feeder подряд»; интеграционный тест; сертификация `050` |
| 7 | `070`: `CAP_XFERCOUNT = -1` при выключенном feeder — бесконечная серия (3551+ изображений за 3 минуты) | Для flatbed `Acquire()` никогда не возвращает `null`, поэтому `BitmapDataSource._Acquire(true)` не вызывает `EndOfXfers()` | `Saraff.Twain.DS.Screen/ScreenDataSource.cs` (`OnEnableDS`, `OnXferReady`, `Acquire`) | Тест «одно изображение на сессию для flatbed при -1»; сертификация `070` |

Дополнительно: `030` содержит проверки `IMAGEMEMXFER/MSG_SET` и
`IMAGENATIVEXFER/MSG_SET`, которые должны возвращать `BADPROTOCOL`, а не
`SEQERROR`. Это проверка допустимости сообщения, а не состояния.

## 3. Этапы работ

### Этап 0. Базовая линия и тестовый контур

- [ ] Зафиксировать текущее состояние: 431 юнит-тест `Saraff.Twain.DS` проходит.
- [ ] Создать ветки:
  - framework: `fix/twain-2.4-certification`;
  - Screen DS: `fix/certification`.
- [ ] Добавить в framework регрессионные тесты, которые падают на 1.2.2
      (см. этап 1). Сначала тесты, затем исправления.
- [ ] В Screen DS добавить регрессионные тесты на feeder и `XFERCOUNT = -1`
      (см. этап 2).

Команды сборки framework (важно: проект old-style с `PackageReference`,
поэтому `dotnet build/test` напрямую не подхватывает `Saraff.IoC`):

```powershell
$msbuild = 'C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe'
& $msbuild Saraff.Twain.DS.csproj /t:Restore /p:Configuration=Release /p:Platform=AnyCPU /v:minimal
& $msbuild Saraff.Twain.DS.csproj /t:Build   /p:Configuration=Release /p:Platform=AnyCPU /v:minimal
& $msbuild tests\Saraff.Twain.DS.Tests\Saraff.Twain.DS.Tests.csproj /t:Restore /p:Configuration=Release /v:minimal
& $msbuild tests\Saraff.Twain.DS.Tests\Saraff.Twain.DS.Tests.csproj /t:Build   /p:Configuration=Release /v:minimal
dotnet test tests\Saraff.Twain.DS.Tests\Saraff.Twain.DS.Tests.csproj -c Release --no-build --nologo
```

### Этап 1. Исправления в `Saraff.Twain.DS`

#### 1.1. `CAP_SUPPORTEDDATS` — `TW_UINT32`

- [ ] В `Capabilities/SupportedDatsDataSourceCapability.cs:5` заменить
      `TwType.UInt16` на `TwType.UInt32`.
- [ ] Проверить сериализацию массива:
      `ArrayDataSourceCapability<TwDAT>` возвращает `TwDAT[]`, а
      `TwCapability` пишет элементы через `TwTypeHelper.CastToTw(UInt32, value)`.
      Добавить в `CastToTw` явное преобразование enum/числа к целевому
      числовому типу, чтобы в массив писались полноценные 4 байта, а не
      только младшие 2 байта.
- [ ] Обновить `CapabilityTests.cs:33` (`TwType.UInt32`).
- [ ] Добавить тест: `MSG_GET` для `CAP_SUPPORTEDDATS` возвращает
      `ConType = TWON_ARRAY`, `ItemType = TWTY_UINT32`, `NumItems > 0`,
      значения соответствуют `SupportedCapabilities`.
- [ ] Проверить на x86 и x64 (размер элемента и выравнивание).

#### 1.2. Повторный `OPENDS` / `DAT_ENTRYPOINT`

- [ ] В `DataSourceServices._EntryPointControlProcessRequest` заменить
      `_dsmEntries.Add(...)` на замену существующего элемента:
      `_dsmEntries[appId.Id] = _DsmEntry.Create(entry.DSM_Entry);`.
      `_DsmEntry` хранит только делегат, освобождать нечего.
- [ ] Не удалять запись по `appId.Id` в `CloseDS` «на всякий случай»:
      `CloseDS` приходит с identity приложения, а `DAT_ENTRYPOINT/MSG_SET` —
      с identity DSM, поэтому ключи разные. Замена по ключу DSM решает
      повторную загрузку.
- [ ] При необходимости защитить словарь блокировкой (сертификация
      однопоточная, но словарь статический).
- [ ] Добавить тест: вызвать обработчик `DAT_ENTRYPOINT/MSG_SET` дважды с
      одним `appId`; второй вызов не должен бросать
      `ArgumentException`/`OPERATIONERROR`.
- [ ] Проверить сценарий `OPENDS -> CLOSEDS -> CLOSEDSM -> OPENDSM -> OPENDS`
      в интеграционном тесте Screen DS.

#### 1.3. `MSG_ENABLEDSUIONLY` и state-коды

- [ ] В `DataSource._UserInterfaceProcessRequest` добавить
      `case TwMSG.EnableDSUIOnly`:
      - те же проверки состояния, что у `EnableDS`;
      - установить `Enabled`;
      - вызвать `OnEnableDS` (UI показывается, передача не стартует);
      - запомнить признак `UIOnly`, чтобы DS не начинал acquisition.
- [ ] Ввести `protected bool IsUIOnly` (или отдельный виртуальный
      `OnEnableDSUIOnly`) и сбрасывать его в `DisableDS`.
- [ ] В `ScreenDataSource.OnEnableDS` при `IsUIOnly` показывать форму, но не
      подписывать `AcquireCallback`/не вызывать `OnXferReady`.
- [ ] В `ImageDataSource._ImageLayoutProcessRequest`:
      - `MSG_GET` разрешить в состояниях 4/5/6/7;
      - `MSG_SET` и `MSG_RESET` разрешить только в состоянии 4, иначе
        `TWRC_FAILURE` + `TWCC_SEQERROR`.
- [ ] В `ImageDataSource.OnProcessRequest` для `DAT_IMAGEMEMXFER`,
      `DAT_IMAGENATIVEXFER`, `DAT_IMAGEFILEXFER`, `DAT_IMAGEMEMFILEXFER`
      проверять допустимость сообщения до проверки состояния:
      недопустимое сообщение (например, `MSG_SET`) — `TWCC_BADPROTOCOL`.
- [ ] Тесты:
      - state 4: `IMAGELAYOUT SET/RESET` — `SUCCESS`;
      - state 5: `IMAGELAYOUT GET` — `SUCCESS`, `SET/RESET` — `SEQERROR`;
      - state 5: `DISABLEDS` — `SUCCESS`;
      - `IMAGEMEMXFER/MSG_SET` и `IMAGENATIVEXFER/MSG_SET` — `BADPROTOCOL`.

#### 1.4. `CAP_XFERCOUNT` — default/reset `-1`

- [ ] В `Capabilities/XferCountDataSourceCapability.cs:43` установить
      `Current = Default = -1`.
- [ ] `ResetCore` должен возвращать `-1`.
- [ ] Обновить тесты:
      - `XferCountTests.Capability_DefaultIsOne` -> `DefaultIsMinusOne`;
      - `TripletSequencingTests.XferCountGetReturnsRangeAndGetCurrentDefaultReturnOne`
        -> ожидать `-1`;
      - `TripletSequencingTests.ResetAllRestoresPowerOnValue` -> ожидать `-1`.
- [ ] Проверить, что `MSG_SET 0` по-прежнему возвращает `BADVALUE` и не меняет
      текущее значение.
- [ ] Убедиться, что изменение не ломает другие DS (это поведение по
      спецификации TWAIN 2.4: `ValueAfterOpen = ValueAfterReset = -1`).

#### 1.5. Версия и пакет

- [ ] Поднять версию до `1.3.0` (поведенческие изменения) или `1.2.3`
      (если нужен patch-релиз). Обновить:
      - `Properties/AssemblyInfo.cs`;
      - `Saraff.Twain.DS.nuspec`/`Saraff.Twain.DS.publish.nuspec` — версия
        подставляется из сборки, но проверить;
      - `eng/verify-versions.ps1` — автоматически.
- [ ] Собрать `Saraff.Twain.DS.dll` для net48/net8 x86/x64.
- [ ] Собрать 4 zip-архива загрузчиков (net48/net8, x86/x64) и `.nupkg`.
- [ ] Прогнать `eng/verify-versions.ps1`; тег `v1.3.0` должен совпадать с
      версией.

### Этап 2. Исправления в `Saraff.Twain.DS.Screen`

#### 2.1. `FEEDERXFERCOUNT`: capacity и remaining

Текущая реализация использует одну capability и как «ёмкость» feeder, и как
«остаток», поэтому после серии она остаётся 0. Разделить:

- [ ] В `ScreenDataSource` добавить приватное поле `_feederCapacity`
      (значение, заданное клиентом через `0x8001`) и использовать
      `_feederRemaining` только как остаток текущей сессии.
- [ ] На каждом `OnEnableDS` сбрасывать `_feederRemaining` из
      `_feederCapacity` (для feeder enabled) и не менять capability в
      `Acquire`.
- [ ] `GetFeederCount()` должен возвращать capacity/remaining в зависимости
      от выбранной семантики; в `OnXferReady` использовать
      `_feederRemaining`.
- [ ] В `Capabilities/FeederXferCountDataSourceCapability.cs`:
      - добавить `TwQC.Reset` (тогда QuerySupport = `0x001F`, тест `020`
        проходит);
      - `ResetCore` возвращает default `1`.
- [ ] Обновить тест `ImageAcquisitionTests.Acquire_FeederSeriesStopsAfterConfiguredCount`:
      после серии `_feederRemaining == 0`, а capability сохраняет
      заданную ёмкость (2).
- [ ] Добавить тест: две сессии feeder подряд, вторая `EnableDS` успешна.
- [ ] Проверить `Dsm_FeederTransfersConfiguredDocumentCount` (2 документа,
      pending 2 -> 1 -> 0).

#### 2.2. Flatbed `CAP_XFERCOUNT = -1`: одно изображение на сессию

- [ ] В `ScreenDataSource` добавить `bool _flatbedImageDelivered`,
      сбрасывать в `OnEnableDS`.
- [ ] В `Acquire()`:
      - если feeder выключен и `_flatbedImageDelivered == true` — вернуть
        `null`;
      - после успешного захвата выставить `_flatbedImageDelivered = true`.
- [ ] Убедиться, что `BitmapDataSource._Acquire(true)` при `null` и
      `PendingXfersIndeterminate` вызывает `EndOfXfers()` (это уже есть в
      2.1.2, `BitmapDataSource.cs:213-220`).
- [ ] `OnXferReady` для feeder disabled может оставить `PendingXfers`
      как есть (framework выставит `1` или `indeterminate`); после второго
      `Acquire() == null` серия завершается.
- [ ] Добавить тест: `XFERCOUNT = -1`, feeder disabled -> ровно одно
      изображение, `PendingXfers = 0`, состояние возвращается в 4.
- [ ] Проверить сертификацию `070` (0, 1, -1; flatbed и feeder).

#### 2.3. UI-only режим

- [ ] Если framework предоставляет `IsUIOnly`/`OnEnableDSUIOnly`, в
      `ScreenDataSource.OnEnableDS` не запускать acquisition и не
      подписывать `AcquireCallback`.
- [ ] Проверить, что `DisableDS` закрывает `AcquireForm` и не оставляет
      висящих обработчиков.

#### 2.4. Обновление зависимостей и упаковки

- [ ] В `Saraff.Twain.DS.Screen.csproj` обновить
      `PackageReference Include="Saraff.Twain.DS"` на новую версию.
- [ ] В `eng/fetch-saraff-loaders.ps1`:
      - `$Version = '1.3.0'`;
      - новые имена zip и SHA-256 для четырёх вариантов.
- [ ] В `eng/package.ps1` убрать жёсткий путь `vendor\saraff\1.2.2`;
      использовать версию из манифеста/параметра, чтобы не забыть при
      следующем обновлении.
- [ ] Пересобрать payload'ы и MSI:
      `eng\build-all.ps1`; проверить `manifest.json` и SHA-256.
- [ ] Обновить `installer\ScreenDS.wxs`/GAC-компоненты, если меняется
      `AssemblyVersion` базовой библиотеки.
- [ ] Обновить `README.md` и `docs\twain-2.4-compliance.md`:
      версия зависимости, результаты сертификации, снятые ограничения.

### Этап 3. Полная проверка сертификацией

- [ ] Установить x64 MSI (нужны права администратора):
      `msiexec /i artifacts\msi\Saraff.Twain.DS.Screen.x64.msi /qn RUNTIME=net48`
      (и отдельно `RUNTIME=net8`).
- [ ] Запустить `D:\build\_App\_tw\twaincscert.exe`:
      ```
      certify
      Saraff Screen DS
      yes
      ```
      Не использовать `certify "Saraff Screen DS" ...` — в 2.4.11 это
      приводит к `IndexOutOfRangeException`.
- [ ] Ожидаемый результат: отчёт содержит
      «The scanner passed TWAIN Certification»; `SUMMARY` для `010-090`
      — `pass`.
- [ ] Отдельно прогнать `060 - UI Image Transfer Tests` вручную
      (нужно нажимать кнопку в UI DS).
- [ ] `100 - TWAIN Direct Badge` — только если нужен badge; на сертификацию
      не влияет.
- [ ] Проверить x86:
      - 32-битный `twaincscert.exe`;
      - установленный x86 MSI;
      - `C:\Windows\twain_32\9D171477-...`.
- [ ] Проверить оба runtime: net48 и net8 (x64 и x86).
- [ ] Проверить логи `%LOCALAPPDATA%\Saraff\ScreenDS\logs`: не должно быть
      `ERROR` на штатных операциях (ошибки `DataSourceCapability.Set` для
      read-only capability допустимы, но лучше убрать шум).

### Этап 4. Регрессия и CI

- [ ] Framework: все юнит-тесты (431+) + новые тесты.
- [ ] Screen DS:
      `dotnet test Saraff.Twain.DS.Screen.sln -c Release`.
- [ ] Integration tests:
      `powershell -ExecutionPolicy Bypass -File eng\integration-test.ps1 -Install -Runtime net8 -Arch x64`.
- [ ] Повторить для net48 и x86 (x86 — на 32-битном хосте/в чистой VM).
- [ ] Обновить CI: добавить прогон `twaincscert` или хотя бы
      smoke-проверку «DS открывается повторно после CLOSEDS».
- [ ] Приложить отчёт сертификации к релизу/документации.

## 4. Порядок коммитов

1. `tests: add failing certification regressions` (framework).
2. `fix: CAP_SUPPORTEDDATS uses TWTY_UINT32`.
3. `fix: allow DS reopen after DSM reload`.
4. `fix: support MSG_ENABLEDSUIONLY and state-aware image DATs`.
5. `fix: CAP_XFERCOUNT default -1`.
6. `tests: add feeder/XFERCOUNT regressions` (Screen DS).
7. `fix: feeder session reset and flatbed single-image -1`.
8. `build: update Saraff.Twain.DS dependency and loader hashes`.
9. `docs: update certification results`.

## 5. Риски и решения

- **Смена default `CAP_XFERCOUNT` на -1** — поведенческое изменение для всех
  DS на базе библиотеки. Это требование TWAIN 2.4; выпускать как `1.3.0`,
  обновить тесты и документацию.
- **`EnableDSUIOnly`** — нужно аккуратно разделить «показать UI» и «начать
  передачу». Если сделать минимально (как `EnableDS`), сертификация `030`
  пройдёт, но клиент сможет запустить сканирование из UI-only режима.
  Предпочтительно добавить `IsUIOnly` и блокировать acquisition.
- **UInt32-массив** — проверить побайтовую раскладку на x86/x64; не полагаться
  на zero-init памяти.
- **Повторный `_dsmEntries`** — замена по ключу DSM безопасна, но нужно
  убедиться, что старый делегат не используется после выгрузки DSM.
- **Feeder** — после разделения capacity/remaining изменится значение
  `FEEDERXFERCOUNT` после серии (останется ёмкость, а не 0). Обновить
  unit/integration тесты и описание capability.
- **Сертификация x86/net8** — требует прав администратора, 32-битного
  `twaincscert` и чистой VM; локально без elevation проверить нельзя.
- **Инструмент 2.4.11** — баг с аргументом в кавычках; для воспроизведения
  использовать интерактивный `certify` или `run Certification` из папки
  сюиты.

## 6. Статус реализации

Реализовано в рабочих копиях (без коммитов):

- Framework `Saraff.Twain.DS` 1.3.3:
  - `CAP_SUPPORTEDDATS` -> `TWTY_UINT32` + приведение enum к числовому типу;
  - повторный `DAT_ENTRYPOINT/MSG_SET` заменяет запись вместо `Add`;
  - `MSG_ENABLEDSUIONLY`, `IsUIOnly`, `BADPROTOCOL` для недопустимых сообщений
    image-DAT;
  - `CAP_XFERCOUNT` default/reset `-1`;
  - `MSG_CLOSEDS` находит handler по identity, если `appId.Id` отличается;
    повторный `MSG_OPENDS` заменяет устаревшее соединение;
  - закрытие DS не удаляет `DSM_Entry` (иначе `MSG_ENABLEDS` падает с
    `OPERATIONERROR`);
  - `ICAP_COMPRESSION` всегда поддерживает `SET`/`RESET`, включая native;
  - обновлены unit-тесты: 438/438 проходят.
- `Saraff.Twain.DS.BitmapSource` 2.1.6:
  - зависимость от `Saraff.Twain.DS` 1.3.3;
  - 162/162 теста проходят (net48 и net8).
- Screen DS 2.0.9:
  - feeder capacity/remaining разделены, `FEEDERXFERCOUNT` поддерживает
    `RESET`; ёмкость по умолчанию 2, чтобы `CAP_XFERCOUNT = -1` с feeder
    отдавал несколько изображений;
  - flatbed `CAP_XFERCOUNT <= 0` завершает серию после одного изображения;
  - UI-only режим блокирует кнопку Acquire;
  - 23/23 unit-теста проходят (net48 и net8);
  - payload'ы net48/net8 x86/x64 собраны и проверены;
  - MSI x86/x64 пересобраны;
  - добавлены integration-тесты на переоткрытие DSM, `SUPPORTEDDATS`,
    `XFERCOUNT = -1`, `ENABLEDSUIONLY` и повторный feeder.
- Сертификация: все четыре варианта 2.0.9 (net48-x64, net8-x64, net48-x86,
  net8-x86) прошли 30.11.2026 («The scanner passed TWAIN Certification», все
  обязательные сюиты `010-090`); `100 Badge` остаётся необязательным. Отчёт
  net48-x86 был перезаписан прогоном net8-x86 и требует повторной генерации
  для пакета сертификации.

## 7. Критерий готовности

- `Saraff.Twain.DS` и `Saraff.Twain.DS.Screen` собираются без ошибок.
- Все юнит- и интеграционные тесты зелёные.
- `twaincscert` для net48-x64, net8-x64, net48-x86, net8-x86 выдаёт
  «The scanner passed TWAIN Certification» (UI-сюита `060` проверена вручную).
- В логах DS нет ошибок на штатных сценариях.
- Обновлены версии, хэши загрузчиков, MSI и документация.
