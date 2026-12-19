using Banned.Qbittorrent.Models.Enums;
using System.Text.Json.Serialization;

namespace Banned.Qbittorrent.Models.Torrent;

/// <summary>
/// 表示种子的 Tracker（追踪器）信息。<br/>
/// Represents tracker information for a torrent.
/// </summary>
public class TrackerInfo
{
    /// <summary>
    /// Tracker 的 URL 地址。<br/>
    /// Tracker URL.
    /// </summary>
    [JsonPropertyName("url")]
    public string Url { get; set; } = string.Empty;

    /// <summary>
    /// Tracker 的状态。<br/>
    /// Tracker status.
    /// </summary>
    [JsonPropertyName("status")]
    public EnumTrackerStatus Status { get; set; }

    /// <summary>
    /// 对应协议是否已全局启用但对当前种子禁用。<br/>
    /// Whether the protocol is enabled globally but disabled for this torrent.
    /// </summary>
    /// <remarks>
    /// 仅出现在 <c>** [DHT] **</c>、<c>** [PeX] **</c>、<c>** [LSD] **</c> 三行，此时 <see cref="Status"/> 为 Disabled。<br/>
    /// Only present on the <c>** [DHT] **</c>, <c>** [PeX] **</c> and <c>** [LSD] **</c> rows, where <see cref="Status"/> is Disabled.
    /// </remarks>
    /// <remarks>
    /// 普通 Tracker、协议被全局禁用、以及不支持该字段的服务器都不会返回它，读取为 <see langword="null"/>。
    /// 该字段在 Web API v2.17.0 开发期间加入，未列入上游 changelog，因此同为 2.17.0 的构建也可能不含该字段。<br/>
    /// Regular trackers, globally disabled protocols, and servers without the field omit it, so it reads as <see langword="null"/>.
    /// It was added during Web API v2.17.0 development and is not listed in the upstream changelog, so builds that both report
    /// 2.17.0 may differ in whether they include it.
    /// </remarks>
    [JsonPropertyName("disabled_for_torrent")]
    public bool? DisabledForTorrent { get; set; }

    /// <summary>
    /// Tracker 的层级（优先级）。<br/>
    /// Tracker tier.
    /// </summary>
    [JsonPropertyName("tier")]
    public int Tier { get; set; }

    /// <summary>
    /// 该 Tracker 提供的 Peer（用户）数量。<br/>
    /// Number of peers for this tracker.
    /// </summary>
    [JsonPropertyName("num_peers")]
    public int PeersCount { get; set; }

    /// <summary>
    /// 该 Tracker 提供的 Seed（做种者）数量。<br/>
    /// Number of seeds for this tracker.
    /// </summary>
    [JsonPropertyName("num_seeds")]
    public int SeedsCount { get; set; }

    /// <summary>
    /// 该 Tracker 提供的 Leech（下载者）数量。<br/>
    /// Number of leeches for this tracker.
    /// </summary>
    [JsonPropertyName("num_leeches")]
    public int LeechesCount { get; set; }

    /// <summary>
    /// 已通过该 Tracker 完成下载的次数。<br/>
    /// Number of times the torrent has been downloaded via this tracker.
    /// </summary>
    [JsonPropertyName("num_downloaded")]
    public int DownloadedCount { get; set; }

    /// <summary>
    /// Tracker 返回的消息（通常用于显示错误信息）。<br/>
    /// Message returned by the tracker (usually used for error messages).
    /// </summary>
    [JsonPropertyName("msg")]
    public string Message { get; set; } = string.Empty;
}
