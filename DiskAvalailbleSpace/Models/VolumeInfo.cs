using System;
using System.Collections.Generic;
using System.Text;
namespace DiskAvalailbleSpace.Models;
internal class VolumeInfo
{
    public string Filesystem { get; set; }
    public string Size { get; set; }
    public string Used { get; set; }
    public string Available { get; set; }
    public string UsePercent { get; set; }
    public string MountPoint { get; set; }
    public string VolumeType { get; set; }
}
