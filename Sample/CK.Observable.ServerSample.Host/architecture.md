<!-- Generated from CK.Observable.ServerSample.Builder/ckonf.json: do not edit. -->
# The App 'CK.Observable.$ServerSample'

Its run time configuration is `appsettings.json`; this document describes it from its content and its compile time choices.

## The projects

- The App: `../CK.Observable.ServerSample.App`
- The Builder: `../CK.Observable.ServerSample.Builder`

## The type set

The types of the Model packages that the App project references (its heads and what they bring).

## The configurable types by package

| Package | Configurable types |
|---|---|
| CK.AppIdentity | DevRunningStatus |
| CK.AppIdentity.Abstractions | AppIdentity |
| CK.AppIdentity.HttpEndpoint | ForwardedHeaders, HttpEndpoint |
| CK.AppIdentity.PartyClient | PartyClient |
| CK.Cris | Cris |
| CK.Cris.AspNet | Cris |
| CK.Cris.Executor | CrisExecutionHost |
| CK.TS.Angular | NgApp |
| CK.TS.AspNet.Clients | Hosting, StaticFiles |
| CK.TypeScript | TypeScript |

## The singletons

### Singleton `AppIdentity`

Package: `CK.AppIdentity.Abstractions`, type: `CK.AppIdentity.AppIdentityConfiguration`

| Key | Value |
|---|---|
| FullName | `CK-Observable/$ServerSample` |
| DomainName | *(none)* *(default)* |
| PartyName | *(none)* *(default)* |
| EnvironmentName | *(none)* *(default)* |
| Local | `{"PublicUrl":null,"Features":["HttpEndpoint","Client","PartyClient"]}` |
| Remotes | `{}` *(default)* |
| Tenants | `{}` *(default)* |
| StoreRootPath | *(none)* *(default)* |
| TrashBinRetention | `7.00:00:00` *(default)* |
| StrictConfigurationMode | *(none)* *(default)* |

### Singleton `Cris`

Package: `CK.Cris`, type: `CK.Cris.CrisConfiguration`

| Key | Value |
|---|---|
| Frontiers | `{}` *(default)* |

### Singleton `CrisExecutionHost`

Package: `CK.Cris.Executor`, type: `CK.Cris.CrisExecutionHostConfiguration`

| Key | Value |
|---|---|
| ParallelRunnerCount | `1` *(default)* |

## The party '$ServerSample'

- Full name: `CK-Observable/$ServerSample/#Dev`

### Feature `HttpEndpoint`

Package: `CK.AppIdentity.HttpEndpoint`

### Feature `PartyClient`

Package: `CK.AppIdentity.PartyClient`

## The client 'ObservableDomainNgSample' of '$ServerSample'

### Client feature `TypeScript`

Package: `CK.TypeScript`

Build time:

| Key | Value |
|---|---|
| TargetProjectPath | *(none)* *(default)* |
| DefaultTypeScriptVersion | *(none)* *(default)* |
| IntegrationMode | *(none)* *(default)* |
| InstallYarn | *(none)* *(default)* |
| GitIgnoreCKGenFolder | *(none)* *(default)* |
| AutoInstallJest | *(none)* *(default)* |
| EnableTSProjectReferences | *(none)* *(default)* |
| DefaultCulture | *(none)* *(default)* |
| ActiveCultures | *(none)* *(default)* |
| Barrels | *(none)* *(default)* |
| LibraryVersions | *(none)* *(default)* |
| IgnoreVersionsBound | *(none)* *(default)* |
| GenerateDocumentation | *(none)* *(default)* |
| Types | *(none)* *(default)* |
| ProjectPath | *(none)* *(default)* |
| Facts | `{}` *(default)* |

### Client feature `NgApp`

Package: `CK.TS.Angular`

Build time:

| Key | Value |
|---|---|
| RequestPath | `/` |
| DevServerPort | `4600` |

### Client feature `Hosting`

Package: `CK.TS.AspNet.Clients`

### Client feature `Cris`

Package: `CK.Cris.AspNet`

Build time:

| Key | Value |
|---|---|
| Frontier | `{"Types":["CK.Observable.ServerSample.App.ISliderCommand, CK.Observable.ServerSample.App","CK.Observable.ServerSample.App.IMultiEventCommand, CK.Observable.ServerSample.App","CK.Observable.WebSocketWatcher.IObservableDomainWatcherStartOrRestartCommand, CK.Observable.WebSocketWatcher"],"ExcludedTypes":[]}` |

## The Cris commands

### The commands

| Command | Exposure | Handler | Route |
|---|---|---|---|
| `CK.Cris.AmbientValues.IAmbientValuesCollectCommand` | Public | `CK.Cris.AmbientValues.AmbientValuesService.GetValues` | `/.cris` |
| `CK.Observable.ServerSample.App.IMultiEventCommand` | Public | `CK.Observable.ServerSample.App.SampleDriver.HandleMultiEventCommandAsync` | `/.cris` |
| `CK.Observable.ServerSample.App.ISliderCommand` | Public | `CK.Observable.ServerSample.App.SampleDriver.HandleSliderCommandAsync` | `/.cris` |
| `CK.Observable.WebSocketWatcher.IObservableDomainWatcherStartOrRestartCommand` | Public | `CK.Observable.WebSocketWatcher.ObservableDomainWatcherManager.HandleStartOrRestartWatchAsync` | `/.cris` |

### The events

*(none)*

## The Cris clients

| Client | Frontier | Filter | Commands |
|---|---|---|---|
| `ObservableDomainNgSample` | `{ "Types": [ "CK.Observable.ServerSample.App.ISliderCommand, CK.Observable.ServerSample.App", "CK.Observable.ServerSample.App.IMultiEventCommand, CK.Observable.ServerSample.App", "CK.Observable.WebSocketWatcher.IObservableDomainWatcherStartOrRestartCommand, CK.Observable.WebSocketWatcher" ] }` | `Client:ObservableDomainNgSample` | `CK.Cris.AmbientValues.IAmbientValuesCollectCommand`, `CK.Observable.ServerSample.App.IMultiEventCommand`, `CK.Observable.ServerSample.App.ISliderCommand`, `CK.Observable.WebSocketWatcher.IObservableDomainWatcherStartOrRestartCommand` |

## The other root keys

The App owns none of them (no configurable type, no structural key): they are the sections that its host reads.

`CK-Monitoring`, `CK-ObservableLeague`, `MQTTDemiServerConfig`
