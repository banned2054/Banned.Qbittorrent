using Banned.Qbittorrent.Exceptions;
using Banned.Qbittorrent.Models.Application;
using Banned.Qbittorrent.Models.Enums;
using Banned.Qbittorrent.Services;
using System.Net;
using System.Reflection;
using static NUnit.Framework.Assert;

namespace Banned.Qbittorrent.Test;

/// <summary>
///     覆盖 Web API v2.17.x 变更的契约测试。<br />
///     Contract tests for the changes introduced by Web API v2.17.x.
/// </summary>
[TestFixture]
public class WebApi217EndpointTests
{
    private static readonly ApiVersion Supported  = new(2, 17);
    private static readonly ApiVersion Previous   = new(2, 16, 1);
    private static readonly ApiVersion Introduced = new(2, 16, 2);

    [Test]
    public async Task CancelTorrentMetadata_PostsSourceToCancelEndpoint()
    {
        var (netService, httpClient, handler) =
            CreateNetService(_ => StubHttpMessageHandler.JsonResponse(""));
        using (netService)
        using (httpClient)
        {
            await new TorrentService(netService, Supported, ApplicationVersion.V4_3_3)
               .CancelTorrentMetadata("magnet:?xt=urn:btih:abc");

            var request = handler.Requests.Single();
            Multiple(() =>
            {
                That(request.Method, Is.EqualTo(HttpMethod.Post));
                That(request.Uri!.AbsolutePath, Is.EqualTo("/api/v2/torrents/cancelFetchMetadata"));
                That(DecodeForm(request), Is.EqualTo("source=magnet:?xt=urn:btih:abc"));
            });
        }
    }

    [Test]
    public void CancelTorrentMetadata_RejectsEmptySourceBeforeSendingRequest()
    {
        var (netService, httpClient, handler) =
            CreateNetService(_ => StubHttpMessageHandler.JsonResponse(""));
        using (netService)
        using (httpClient)
        {
            var torrent = new TorrentService(netService, Supported, ApplicationVersion.V4_3_3);
            ThrowsAsync<ArgumentException>(async () => await torrent.CancelTorrentMetadata(" "));
            That(handler.Requests, Is.Empty);
        }
    }

    [Test]
    public void CancelTorrentMetadata_RejectsWebApiBefore2170BeforeSendingRequest()
    {
        var (netService, httpClient, handler) =
            CreateNetService(_ => StubHttpMessageHandler.JsonResponse(""), Previous);
        using (netService)
        using (httpClient)
        {
            ThrowsAsync<QbittorrentNotSupportedException>(async () =>
                                                              await new TorrentService(netService, Previous,
                                                                           ApplicationVersion.V4_3_3)
                                                                 .CancelTorrentMetadata("abc123"));
            That(handler.Requests, Is.Empty);
        }
    }

    [Test]
    public void CancelTorrentMetadata_MapsNotFoundToQbittorrentNotFoundException()
    {
        var (netService, httpClient, handler) =
            CreateNetService(_ => new HttpResponseMessage(HttpStatusCode.NotFound)
                                 { Content = new StringContent("") });
        using (netService)
        using (httpClient)
        {
            var exception = ThrowsAsync<QbittorrentNotFoundException>(async () =>
                                                                          await new TorrentService(netService,
                                                                                       Supported,
                                                                                       ApplicationVersion.V4_3_3)
                                                                             .CancelTorrentMetadata("abc123"));
            That(exception!.Message, Is.EqualTo("No matching fetchMetadata task for the given source."));
        }
    }

    [Test]
    public async Task CreateCategory_SendsShareLimitParameters()
    {
        var (netService, httpClient, handler) = CreateNetService(_ => StubHttpMessageHandler.JsonResponse(""),
                                                                 Introduced);
        using (netService)
        using (httpClient)
        {
            await new TorrentService(netService, Introduced, ApplicationVersion.V4_3_3).CreateCategory("movies",
                     "/downloads/movies",
                     ratioLimit : 1.5f,
                     seedingTimeLimit : 120,
                     inactiveSeedingTimeLimit : 60,
                     shareLimitAction :
                     EnumTorrentShareLimitAction.Stop,
                     shareLimitsMode :
                     EnumTorrentShareLimitsMode.MatchAll);

            var form = DecodeForm(handler.Requests.Single());
            Multiple(() =>
            {
                That(form, Does.Contain("category=movies"));
                That(form, Does.Contain("savePath=/downloads/movies"));
                That(form, Does.Contain("ratioLimit=1.5"));
                That(form, Does.Contain("seedingTimeLimit=120"));
                That(form, Does.Contain("inactiveSeedingTimeLimit=60"));
                That(form, Does.Contain("shareLimitAction=Stop"));
                That(form, Does.Contain("shareLimitsMode=MatchAll"));
            });
        }
    }

    [Test]
    public async Task CreateCategory_KeepsOldBehaviorWithoutShareLimitsOnPreviousWebApi()
    {
        var (netService, httpClient, handler) = CreateNetService(_ => StubHttpMessageHandler.JsonResponse(""),
                                                                 Previous);
        using (netService)
        using (httpClient)
        {
            await new TorrentService(netService, Previous, ApplicationVersion.V4_3_3)
               .CreateCategory("movies", "/downloads/movies");

            Multiple(() =>
            {
                That(handler.Requests, Has.Count.EqualTo(1));
                That(DecodeForm(handler.Requests.Single()),
                     Is.EqualTo("category=movies&savePath=/downloads/movies"));
            });
        }
    }

    [Test]
    public async Task CreateCategory_RejectsShareLimitsBeforeWebApi2162ButAllows2162()
    {
        var (netService, httpClient, handler) = CreateNetService(_ => StubHttpMessageHandler.JsonResponse(""),
                                                                 Previous);
        using (netService)
        using (httpClient)
        {
            ThrowsAsync<QbittorrentNotSupportedException>(async () =>
                                                              await new TorrentService(netService, Previous,
                                                                           ApplicationVersion.V4_3_3)
                                                                 .CreateCategory("movies", "/downloads/movies",
                                                                           ratioLimit : 1.0f));
            That(handler.Requests, Is.Empty);
        }

        var (introducedNetService, introducedHttpClient, introducedHandler) =
            CreateNetService(_ => StubHttpMessageHandler.JsonResponse(""), Introduced);
        using (introducedNetService)
        using (introducedHttpClient)
        {
            await new TorrentService(introducedNetService, Introduced, ApplicationVersion.V4_3_3)
               .CreateCategory("movies", "/downloads/movies",
                               ratioLimit : 1.0f);
            That(DecodeForm(introducedHandler.Requests.Single()), Does.Contain("ratioLimit=1"));
        }
    }

    [TestCase(nameof(TorrentService.CreateCategory))]
    [TestCase(nameof(TorrentService.EditCategory))]
    public void CategoryShareLimits_RejectValuesBelowMinusTwo(string method)
    {
        var (netService, httpClient, handler) = CreateNetService(_ => StubHttpMessageHandler.JsonResponse(""),
                                                                 Supported);
        using (netService)
        using (httpClient)
        {
            var torrent  = new TorrentService(netService, Supported, ApplicationVersion.V4_3_3);
            var isCreate = method == nameof(TorrentService.CreateCategory);
            Func<Task> seeding = isCreate
                ? async () => await torrent.CreateCategory("movies", "/downloads/movies", seedingTimeLimit : -3)
                : async () => await torrent.EditCategory("movies", seedingTimeLimit : -3);
            Func<Task> inactive = isCreate
                ? async () => await torrent.CreateCategory("movies", "/downloads/movies",
                                                           inactiveSeedingTimeLimit : -3)
                : async () => await torrent.EditCategory("movies", inactiveSeedingTimeLimit : -3);

            Multiple(() =>
            {
                ThrowsAsync<ArgumentException>(seeding);
                ThrowsAsync<ArgumentException>(inactive);
            });
            That(handler.Requests, Is.Empty);
        }
    }

    [TestCase(-2)]
    [TestCase(-1)]
    public async Task CategoryShareLimits_SendsSupportedSpecialTimeLimits(int limit)
    {
        var (netService, httpClient, handler) = CreateNetService(_ => StubHttpMessageHandler.JsonResponse(""),
                                                                 Introduced);
        using (netService)
        using (httpClient)
        {
            await new TorrentService(netService, Introduced, ApplicationVersion.V4_3_3).CreateCategory("movies",
                     "/downloads/movies",
                     seedingTimeLimit : limit,
                     inactiveSeedingTimeLimit : limit);

            That(DecodeForm(handler.Requests.Single()), Does.Contain($"seedingTimeLimit={limit}"));
            That(DecodeForm(handler.Requests.Single()), Does.Contain($"inactiveSeedingTimeLimit={limit}"));
        }
    }

    [Test]
    public async Task CategoryShareLimitAction_CanRestoreDefault()
    {
        var (netService, httpClient, handler) = CreateNetService(_ => StubHttpMessageHandler.JsonResponse(""),
                                                                 Introduced);
        using (netService)
        using (httpClient)
        {
            await new TorrentService(netService, Introduced, ApplicationVersion.V4_3_3).EditCategory("movies",
                     shareLimitAction :
                     EnumTorrentShareLimitAction.Default);

            That(DecodeForm(handler.Requests.Single()), Is.EqualTo("category=movies&shareLimitAction=Default"));
        }
    }

    [Test]
    public async Task EditCategory_OmitsSavePathWhenOnlyShareLimitsChange()
    {
        var (netService, httpClient, handler) = CreateNetService(_ => StubHttpMessageHandler.JsonResponse(""),
                                                                 Introduced);
        using (netService)
        using (httpClient)
        {
            await new TorrentService(netService, Introduced, ApplicationVersion.V4_3_3).EditCategory("movies",
                     seedingTimeLimit : 90,
                     shareLimitsMode :
                     EnumTorrentShareLimitsMode.MatchAny);

            var form = DecodeForm(handler.Requests.Single());
            Multiple(() => { That(form, Is.EqualTo("category=movies&seedingTimeLimit=90&shareLimitsMode=MatchAny")); });
        }
    }

    [Test]
    public async Task EditCategory_StillSendsSavePathWhenProvided()
    {
        var (netService, httpClient, handler) = CreateNetService(_ => StubHttpMessageHandler.JsonResponse(""),
                                                                 Previous);
        using (netService)
        using (httpClient)
        {
            await new TorrentService(netService, Previous, ApplicationVersion.V4_3_3)
               .EditCategory("movies", "/downloads/movies");

            Multiple(() =>
            {
                That(handler.Requests, Has.Count.EqualTo(1));
                That(DecodeForm(handler.Requests.Single()),
                     Is.EqualTo("category=movies&savePath=/downloads/movies"));
            });
        }
    }

    [Test]
    public void EditCategory_RejectsOmittedSavePathBeforeWebApi2162BeforeSendingRequest()
    {
        var (netService, httpClient, handler) = CreateNetService(_ => StubHttpMessageHandler.JsonResponse(""),
                                                                 Previous);
        using (netService)
        using (httpClient)
        {
            ThrowsAsync<QbittorrentNotSupportedException>(async () =>
                                                              await new TorrentService(netService, Previous,
                                                                           ApplicationVersion.V4_3_3)
                                                                 .EditCategory("movies"));
            ThrowsAsync<QbittorrentNotSupportedException>(async () =>
                                                              await new TorrentService(netService, Previous,
                                                                           ApplicationVersion.V4_3_3)
                                                                 .EditCategory("movies"));
            That(handler.Requests, Is.Empty);
        }
    }

    [Test]
    public async Task EditCategory_OmittedSavePathWorksAt2162()
    {
        var (netService, httpClient, handler) = CreateNetService(_ => StubHttpMessageHandler.JsonResponse(""),
                                                                 Introduced);
        using (netService)
        using (httpClient)
        {
            await new TorrentService(netService, Introduced, ApplicationVersion.V4_3_3).EditCategory("movies");
            That(DecodeForm(handler.Requests.Single()), Is.EqualTo("category=movies"));
        }
    }

    [Test]
    public async Task EditCategory_CanClearSavePathWithEmptyStringOnOlderServer()
    {
        var (netService, httpClient, handler) = CreateNetService(_ => StubHttpMessageHandler.JsonResponse(""),
                                                                 Previous);
        using (netService)
        using (httpClient)
        {
            await new TorrentService(netService, Previous, ApplicationVersion.V4_3_3).EditCategory("movies", "");
            That(DecodeForm(handler.Requests.Single()), Is.EqualTo("category=movies&savePath="));
        }
    }

    [Test]
    public async Task GetTorrentInfos_DeserializesErrorField()
    {
        const string json = """
            [
              {
                "hash": "abc123",
                "name": "ubuntu",
                "error": "Tracker returned DNS failure",
                "futureField": "preserved"
              }
            ]
            """;
        var (netService, httpClient, handler) =
            CreateNetService(_ => StubHttpMessageHandler.JsonResponse(json));
        using (netService)
        using (httpClient)
        {
            var infos =
                await new TorrentService(netService, Supported, ApplicationVersion.V4_3_3).GetTorrentInfos(["abc123"]);

            Multiple(() =>
            {
                That(infos, Has.Count.EqualTo(1));
                That(infos[0].Error, Is.EqualTo("Tracker returned DNS failure"));
            });
        }
    }

    [Test]
    public async Task GetSearchResults_DeserializesEngineFullName()
    {
        const string json = """
            {
              "results": [
                {
                  "fileName": "ubuntu.iso",
                  "engineName": "tpb",
                  "engineFullName": "The Pirate Bay",
                  "fileSize": 1024,
                  "nbSeeders": 3,
                  "nbLeechers": 1,
                  "fileUrl": "magnet:?xt=urn:btih:abc",
                  "siteUrl": "https://example.org",
                  "futureField": "preserved"
                }
              ],
              "status": "Stopped",
              "total": 1
            }
            """;
        var (netService, httpClient, handler) =
            CreateNetService(_ => StubHttpMessageHandler.JsonResponse(json));
        using (netService)
        using (httpClient)
        {
            var result = await new SearchService(netService).GetSearchResults(1);

            Multiple(() =>
            {
                That(result!.Results, Is.Not.Null);
                That(result.Results![0].EngineName, Is.EqualTo("tpb"));
                That(result.Results[0].EngineFullName, Is.EqualTo("The Pirate Bay"));
                That(result.Status!.Status, Is.EqualTo("Stopped"));
                That(result.Status.Id, Is.EqualTo(0));
            });
        }
    }

    [TestCase("null")]
    [TestCase("{\"id\":7,\"status\":\"Running\",\"total\":3}")]
    public async Task GetSearchResults_ReadsNullAndLegacyObjectStatus(string statusJson)
    {
        var json = $"{{\"results\":[],\"status\":{statusJson},\"total\":0}}";
        var (netService, httpClient, _) = CreateNetService(_ => StubHttpMessageHandler.JsonResponse(json));
        using (netService)
        using (httpClient)
        {
            var result = await new SearchService(netService).GetSearchResults(1);

            if (statusJson == "null")
                That(result!.Status, Is.Null);
            else
                Multiple(() =>
                {
                    That(result!.Status!.Id, Is.EqualTo(7));
                    That(result.Status.Status, Is.EqualTo("Running"));
                    That(result.Status.Count, Is.EqualTo(3));
                });
        }
    }

    [Test]
    public async Task GetApplicationPreferences_DeserializesNewConfirmationFlags()
    {
        const string json = """
            {
              "confirm_remove_all_tags": true,
              "confirm_remove_tracker_from_all_torrents": false,
              "futureField": "preserved"
            }
            """;
        var (netService, httpClient, handler) =
            CreateNetService(_ => StubHttpMessageHandler.JsonResponse(json));
        using (netService)
        using (httpClient)
        {
            var preferences = await new ApplicationService(netService).GetApplicationPreferences();

            Multiple(() =>
            {
                That(preferences!.ConfirmRemoveAllTags, Is.True);
                That(preferences.ConfirmRemoveTrackerFromAllTorrents, Is.False);
            });
        }
    }

    [Test]
    public async Task ApplicationPreferences_ReadAndWriteNewFieldsAndLeaveMissingFieldsNull()
    {
        var get = CreateNetService(_ => StubHttpMessageHandler.JsonResponse("{}"));
        using (get.NetService)
        using (get.HttpClient)
        {
            var preferences = await new ApplicationService(get.NetService).GetApplicationPreferences();
            Multiple(() =>
            {
                That(preferences!.ConfirmRemoveAllTags, Is.Null);
                That(preferences.ConfirmRemoveTrackerFromAllTorrents, Is.Null);
            });
        }

        var post = CreateNetService(_ => StubHttpMessageHandler.JsonResponse(""));
        using (post.NetService)
        using (post.HttpClient)
        {
            await new ApplicationService(post.NetService).SetApplicationPreferences(new ApplicationPreferences
            {
                ConfirmRemoveAllTags                = true,
                ConfirmRemoveTrackerFromAllTorrents = false
            });

            var body = DecodeForm(post.Handler.Requests.Single());
            That(body, Does.Contain("confirm_remove_all_tags"));
            That(body, Does.Contain("confirm_remove_tracker_from_all_torrents"));
            That(body, Does.Contain("true"));
            That(body, Does.Contain("false"));
        }
    }

    [Test]
    public async Task SyncMainData_DeserializesErrorAndKeepsMissingErrorNull()
    {
        const string json =
            """{"rid":1,"torrents":{"abc":{"hash":"abc","error":"tracker failure"},"def":{"hash":"def"}}}""";
        var (netService, httpClient, _) = CreateNetService(_ => StubHttpMessageHandler.JsonResponse(json));
        using (netService)
        using (httpClient)
        {
            var data = await new SyncService(netService).GetMainData();
            Multiple(() =>
            {
                That(data!.Torrents!["abc"].Error, Is.EqualTo("tracker failure"));
                That(data.Torrents["def"].Error, Is.Null);
            });
        }
    }

    [Test]
    public async Task CategoryMethods_PreserveOriginalFiveParameterSignaturesAndCalls()
    {
        var createMethod = typeof(TorrentService).GetMethods(BindingFlags.Instance | BindingFlags.Public)
                                                 .Single(method =>
                                                             method.Name == nameof(TorrentService.CreateCategory) &&
                                                             method.GetParameters().Length == 5);
        var editMethod = typeof(TorrentService).GetMethods(BindingFlags.Instance | BindingFlags.Public)
                                               .Single(method => method.Name == nameof(TorrentService.EditCategory) &&
                                                                 method.GetParameters().Length == 5);
        That(createMethod.GetParameters()[4].ParameterType, Is.EqualTo(typeof(CancellationToken)));
        That(editMethod.GetParameters()[4].ParameterType, Is.EqualTo(typeof(CancellationToken)));
        var expandedCreateMethod = typeof(TorrentService).GetMethods(BindingFlags.Instance | BindingFlags.Public)
                                                         .Single(method => method.Name ==
                                                                           nameof(TorrentService.CreateCategory) &&
                                                                           method.GetParameters().Length == 10);
        var expandedEditMethod = typeof(TorrentService).GetMethods(BindingFlags.Instance | BindingFlags.Public)
                                                       .Single(method => method.Name ==
                                                                         nameof(TorrentService.EditCategory) &&
                                                                         method.GetParameters().Length == 10);
        That(expandedCreateMethod.GetParameters()[4].IsOptional, Is.True);
        That(expandedEditMethod.GetParameters()[4].IsOptional, Is.True);

        var (netService, httpClient, handler) = CreateNetService(_ => StubHttpMessageHandler.JsonResponse(""),
                                                                 Previous);
        using (netService)
        using (httpClient)
        {
            var torrent = new TorrentService(netService, Previous, ApplicationVersion.V4_3_3);
            Func<string, string, string?, bool?, CancellationToken, Task> create = torrent.CreateCategory;
            Func<string, string, string?, bool?, CancellationToken, Task> edit = torrent.EditCategory;
            using var canceledSource = new CancellationTokenSource();
            canceledSource.Cancel();
            ThrowsAsync<OperationCanceledException>(async () =>
                                                        await create("cancelled", "/downloads/cancelled", null, null,
                                                                     canceledSource.Token));
            That(handler.Requests, Is.Empty);

            var cancellationToken = CancellationToken.None;

            await create("movies", "/downloads/movies", null, null, cancellationToken);
            await edit("movies", "/downloads/movies", null, null, cancellationToken);

            Multiple(() =>
            {
                That(DecodeForm(handler.Requests[0]), Is.EqualTo("category=movies&savePath=/downloads/movies"));
                That(DecodeForm(handler.Requests[1]), Is.EqualTo("category=movies&savePath=/downloads/movies"));
            });
        }
    }

    [Test]
    public async Task GetTorrentTrackers_DeserializesDisabledForTorrentAndKeepsMissingNull()
    {
        const string json =
            // DHT/PeX/LSD rows are the only ones that carry disabled_for_torrent; regular trackers never do.
            """[{"url":"** [DHT] **","status":0,"disabled_for_torrent":true,"tier":-1,"msg":"","num_peers":0,"num_seeds":0,"num_leeches":0,"num_downloaded":0},{"url":"** [PeX] **","status":0,"disabled_for_torrent":false,"tier":-1,"msg":"","num_peers":0,"num_seeds":0,"num_leeches":0,"num_downloaded":0},{"url":"https://tracker.example/announce","status":2,"tier":0,"msg":"","num_peers":3,"num_seeds":1,"num_leeches":2,"num_downloaded":10}]""";
        var (netService, httpClient, _) = CreateNetService(_ => StubHttpMessageHandler.JsonResponse(json));
        using (netService)
        using (httpClient)
        {
            var trackers = await new TorrentService(netService, Supported, ApplicationVersion.V4_3_3)
               .GetTorrentTrackers("abc123");
            Multiple(() =>
            {
                That(trackers, Has.Count.EqualTo(3));
                That(trackers![0].DisabledForTorrent, Is.True);
                That(trackers[1].DisabledForTorrent, Is.False);
                That(trackers[2].DisabledForTorrent, Is.Null);
                That(trackers[0].Status, Is.EqualTo(EnumTrackerStatus.Disabled));
            });
        }
    }

    [Test]
    public async Task GetApplicationPreferences_DeserializesDirectoryDepthAndExtensionFieldsAndKeepsMissingNull()
    {
        var present = CreateNetService(_ => StubHttpMessageHandler.JsonResponse(
            """{"exclude_files_without_extension":true,"load_torrent_max_directory_depth":50}"""));
        using (present.NetService)
        using (present.HttpClient)
        {
            var preferences = await new ApplicationService(present.NetService).GetApplicationPreferences();
            Multiple(() =>
            {
                That(preferences!.ExcludeFilesWithoutExtension, Is.True);
                That(preferences.LoadTorrentMaxDirectoryDepth, Is.EqualTo(50));
            });
        }

        var missing = CreateNetService(_ => StubHttpMessageHandler.JsonResponse("""{"locale":"en"}"""));
        using (missing.NetService)
        using (missing.HttpClient)
        {
            var preferences = await new ApplicationService(missing.NetService).GetApplicationPreferences();
            Multiple(() =>
            {
                That(preferences!.ExcludeFilesWithoutExtension, Is.Null);
                That(preferences.LoadTorrentMaxDirectoryDepth, Is.Null);
            });
        }
    }

    [Test]
    public async Task SetApplicationPreferences_SendsDirectoryDepthAndExtensionFields()
    {
        var post = CreateNetService(_ => StubHttpMessageHandler.JsonResponse(""));
        using (post.NetService)
        using (post.HttpClient)
        {
            await new ApplicationService(post.NetService).SetApplicationPreferences(new ApplicationPreferences
            {
                ExcludeFilesWithoutExtension = false,
                LoadTorrentMaxDirectoryDepth = 20
            });

            var body = DecodeForm(post.Handler.Requests.Single());
            Multiple(() =>
            {
                That(body, Does.Contain("\"exclude_files_without_extension\":false"));
                That(body, Does.Contain("\"load_torrent_max_directory_depth\":20"));
            });
        }
    }

    [Test]
    public async Task SetApplicationPreferences_OmitsNullPasswordsSoRoundTripsKeepStoredSecrets()
    {
        // app/preferences on Web API v2.17.0 omits every password field; the round trip must not send them back.
        var get = CreateNetService(_ => StubHttpMessageHandler.JsonResponse("""{"locale":"en","mail_notification_enabled":true}"""));
        using (get.NetService)
        using (get.HttpClient)
        {
            var service     = new ApplicationService(get.NetService);
            var preferences = await service.GetApplicationPreferences();
            Multiple(() =>
            {
                That(preferences!.MailNotificationPassword, Is.Null);
                That(preferences.ProxyPassword, Is.Null);
                That(preferences.DynamicalDnsPassword, Is.Null);
                That(preferences.WebUiPassword, Is.Null);
            });

            preferences!.Locale = "zh";
            await service.SetApplicationPreferences(preferences);

            var body = DecodeForm(get.Handler.Requests[1]);
            Multiple(() =>
            {
                That(body, Does.Contain("\"locale\":\"zh\""));
                That(body, Does.Contain("\"mail_notification_enabled\":true"));
                That(body, Does.Not.Contain("mail_notification_password"));
                That(body, Does.Not.Contain("proxy_password"));
                That(body, Does.Not.Contain("dyndns_password"));
                That(body, Does.Not.Contain("web_ui_password"));
            });
        }
    }

    [Test]
    public void GetDirectoryContent_MapsUnreadableDirectoryForbiddenAndMissingPathNotFound()
    {
        var forbidden = CreateNetService(_ => new HttpResponseMessage(HttpStatusCode.Forbidden)
                                 { Content = new StringContent("Directory is not readable") });
        using (forbidden.NetService)
        using (forbidden.HttpClient)
        {
            var exception = ThrowsAsync<QbittorrentForbiddenException>(async () =>
                                                                        await new ApplicationService(forbidden.NetService)
                                                                           .GetDirectoryContent("/restricted"));
            That(exception!.Message, Is.EqualTo("Forbidden"));
            That(forbidden.Handler.Requests, Has.Count.EqualTo(1));
        }

        var notFound = CreateNetService(_ => new HttpResponseMessage(HttpStatusCode.NotFound)
                                 { Content = new StringContent("Directory does not exist") });
        using (notFound.NetService)
        using (notFound.HttpClient)
        {
            ThrowsAsync<QbittorrentNotFoundException>(async () =>
                                                          await new ApplicationService(notFound.NetService)
                                                             .GetDirectoryContentWithMetadata("/missing"));
        }
    }

    private static (NetService NetService, HttpClient HttpClient, StubHttpMessageHandler Handler)
        CreateNetService(Func<HttpRequestMessage, HttpResponseMessage> responseFactory, ApiVersion? apiVersion = null)
    {
        var handler    = new StubHttpMessageHandler(responseFactory);
        var httpClient = new HttpClient(handler);
        var netService = new NetService("http://localhost:8080", httpClient);
        netService.SetApiVersion(apiVersion ?? Supported);
        return (netService, httpClient, handler);
    }

    private static string DecodeForm(HttpRequestSnapshot request) =>
        Uri.UnescapeDataString(request.Body ?? string.Empty);
}
