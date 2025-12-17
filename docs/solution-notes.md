# Комплект Database Info

## Общее описание
Тестовое решение состоит из двух проектов под .NET Framework 4.7.2:

- `DatabaseInfoService` – самохостящийся ASP.NET Web API‑сервис с методами для открытия соединения, получения версии SQL Server и закрытия соединения.
- `DatabaseInfoClient` – WPF‑клиент, который вызывает сервис и отображает ответы в простом интерфейсе.

Оба проекта подключены к решению `DatabaseInfoSuite.sln`.

## Архитектура сервиса
- Сервис самохостится через `HttpSelfHostServer` и по умолчанию слушает `http://localhost:5005` (адрес задаётся в `App.config`).
- `ConnectionManager` управляет единственным экземпляром `SqlConnection`, контролирует время простоя (по умолчанию 10 минут) и автоматически закрывает «застоявшееся» соединение, заставляя клиента открыть новое.
- В `ConnectionController` реализованы три эндпоинта:
  - `POST /api/connection/open` принимает JSON `{ "connectionString": "..." }` и пытается открыть соединение с SQL Server.
  - `GET /api/connection/version` выдаёт версию сервера из уже открытого соединения.
  - `POST /api/connection/close` безопасно закрывает текущее соединение.
- DTO‑ответы наследуются от общей модели `OperationResult`, при необходимости добавляя сведения об источнике данных, базе и версии сервера.
- `SimpleDependencyResolver` подставляет singleton `ConnectionManager` в Web API без полноценного IoC‑контейнера.

## Архитектура клиента
- WPF‑интерфейс позволяет менять URL сервиса и строку подключения, вызывать три операции и очищать лог.
- `MainViewModel` (упрощённый MVVM) хранит состояние, предоставляет команды `AsyncRelayCommand` и добавляет в лог записи с отметкой времени для каждого запроса.
- `DatabaseInfoServiceClient` инкапсулирует вызовы `HttpClient` к REST‑эндпоинтам и приводит JSON‑ответы к единой модели `ServiceResponse`.
- `AsyncRelayCommand` — лёгкий помощник, отключающий кнопки во время выполнения и корректно обрабатывающий `async/await`.

## Порядок запуска
1. Откройте `DatabaseInfoSuite.sln` в Visual Studio 2019+ (или другой IDE с поддержкой .NET Framework 4.7.2).
2. Восстановите NuGet‑пакеты (Newtonsoft.Json и ASP.NET Web API). VS сделает это автоматически, либо выполните `nuget restore DatabaseInfoSuite.sln`.
3. Установите `DatabaseInfoService` стартовым проектом и запустите. В консоли появится базовый URL и список эндпоинтов.
4. Во втором экземпляре IDE (или без отладки) запустите `DatabaseInfoClient` и взаимодействуйте с сервисом через UI.

## Настройки
- `DatabaseInfoService/App.config` — задаёт `ServiceBaseAddress` и `ConnectionIdleTimeoutMinutes`.
- `DatabaseInfoClient/App.config` — определяет базовый URL сервиса по умолчанию.
- В самом WPF‑приложении можно вносить изменения в URL и строку подключения перед выполнением команд.

## Проверка под macOS/Mono
- Пакеты восстановлены командой `mono nuget.exe restore DatabaseInfoSuite.sln` (зависимости Web API и Newtonsoft.Json подтянулись в `packages/`).
- Сервис собран `xbuild src/DatabaseInfoService/DatabaseInfoService.csproj /p:Configuration=Debug` (предупреждения о TargetFramework 4.7.2 допустимы для xbuild).
- Сервис запущен под Mono: `tail -f /dev/null | mono src/DatabaseInfoService/bin/Debug/DatabaseInfoService.exe > service.log &` (приём stdin не даёт процессу завершиться).
- Проверка эндпоинтов через `curl`:
  - Открытие с заведомо неверной строкой: `HTTP 400` и JSON с сообщением о недоступности SQL Server (ожидаемо, так как сервера нет в окружении).
  - `GET /api/connection/version`: `HTTP 400`, сообщение «Connection is not open...».
  - `POST /api/connection/close` с пустым телом: `HTTP 400`, сообщение «There is no active SQL connection to close.»
- Для диагностики в `RouteConfig` включена выдача деталей ошибок (`IncludeErrorDetailPolicy.Always`). В продакшене можно вернуть стандартное значение.

## Ограничения и что понадобится на Windows
- WPF‑клиент (`DatabaseInfoClient`) не собирается под Mono: в macOS‑сборке отсутствуют `PresentationCore/Framework/WindowsBase`. Для запуска UI нужен Windows с .NET Framework 4.7.2 и Visual Studio/MSBuild.
- Сервис собирается и работает под Mono (self-host, REST‑эндпоинты протестированы выше). На Windows его можно собирать штатным `msbuild` или из Visual Studio вместе с клиентом.

## Допущения и возможные улучшения
- Строку подключения предоставляет тестирующий; по умолчанию задан пример для Windows‑аутентификации, но можно использовать SQL‑учётные данные.
- Сервис поддерживает только одно соединение на процесс (согласно условиям задания). Для мультипользовательского режима пригодился бы пул подключений, привязанный к сессии/клиенту.
- Аутентификация, авторизация и TLS сознательно опущены, но в боевой среде их следует добавить.
- При необходимости легко расширить решение здоровьем эндпоинтов, структурированным логированием и ретраями без крупных переделок.
