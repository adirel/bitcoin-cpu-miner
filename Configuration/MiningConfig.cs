using System.ComponentModel.DataAnnotations;

namespace BitcoinMiner.Configuration;

public class MiningConfig
{
    [Required]
    public string TargetCurrency { get; set; } = "Monero";
    
    [Required]
    public string Algorithm { get; set; } = "RandomX";
    
    [Range(0, 128)]
    public int MaxThreads { get; set; } = 0; // 0 = auto-detect
    
    public string Intensity { get; set; } = "Auto";
    
    [Required]
    [Url]
    public string PoolUrl { get; set; } = string.Empty;
    
    [Url]
    public string BackupPoolUrl { get; set; } = string.Empty;
    
    [Required]
    [MinLength(95)]
    [MaxLength(106)]
    public string WalletAddress { get; set; } = string.Empty;
    
    [Required]
    [MaxLength(50)]
    public string WorkerName { get; set; } = "CSharpMiner";
    
    [Range(0.0, 10.0)]
    public double DonationLevel { get; set; } = 1.0;
    
    public bool AutoStart { get; set; } = false;
}

public class PerformanceConfig
{
    [Range(10, 300)]
    public int CheckHashrateInterval { get; set; } = 30;
    
    [Range(30, 600)]
    public int StatisticsInterval { get; set; } = 60;
    
    [Range(0, 1000000)]
    public long TargetHashrate { get; set; } = 0; // 0 = no limit
    
    [Range(50, 100)]
    public int PowerLimit { get; set; } = 95;
    
    [Range(60, 95)]
    public int ThermalLimit { get; set; } = 85;
}

public class NetworkConfig
{
    [Range(5, 120)]
    public int ConnectionTimeout { get; set; } = 30;
    
    [Range(30, 300)]
    public int KeepAliveInterval { get; set; } = 60;
    
    [Range(1, 10)]
    public int RetryAttempts { get; set; } = 3;
    
    [Range(1000, 30000)]
    public int RetryDelay { get; set; } = 5000;
}