namespace MagicRestorer.Models;

public sealed record WorkspaceStorageInfo(string Drive, string DeviceName, string MediaType, string BusType)
{
    public bool IsSsd => MediaType.Equals("SSD", StringComparison.OrdinalIgnoreCase) ||
                         BusType.Equals("NVMe", StringComparison.OrdinalIgnoreCase);
}
