using System;
using System.Collections.Generic;
using System.Text;

namespace DiskAvalailbleSpace.Models;
internal class HostResult
{
    public string Host { get; set; }
    public bool Success { get; set; }
    public List<VolumeInfo> Volumes { get; set; }
    public long TotalSizeBytes { get; set; }
    public long TotalUsedBytes { get; set; }
    public long TotalAvailableBytes { get; set; }
    public int TotalUsagePercent { get; set; }
    public string Error { get; set; }
}