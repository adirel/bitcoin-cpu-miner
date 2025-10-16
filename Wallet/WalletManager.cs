using System.Text.RegularExpressions;

namespace BitcoinMiner.Wallet;

public static partial class WalletValidator
{
    // Monero address patterns
    private static readonly Regex MoneroMainnetRegex = MoneroMainnetPattern();
    private static readonly Regex MoneroTestnetRegex = MoneroTestnetPattern();
    private static readonly Regex MoneroStagenetRegex = MoneroStagenetPattern();
    
    public static ValidationResult ValidateWalletAddress(string address, string currency = "Monero")
    {
        if (string.IsNullOrWhiteSpace(address))
        {
            return new ValidationResult(false, "Wallet address cannot be empty");
        }

        return currency.ToUpperInvariant() switch
        {
            "MONERO" or "XMR" => ValidateMoneroAddress(address),
            "BITCOIN" or "BTC" => ValidateBitcoinAddress(address),
            "ETHEREUM" or "ETH" => ValidateEthereumAddress(address),
            _ => new ValidationResult(false, $"Unsupported currency: {currency}")
        };
    }

    private static ValidationResult ValidateMoneroAddress(string address)
    {
        if (address.Length < 95 || address.Length > 106)
        {
            return new ValidationResult(false, "Monero address must be between 95-106 characters");
        }

        if (MoneroMainnetRegex.IsMatch(address))
        {
            return new ValidationResult(true, "Valid Monero mainnet address", "Mainnet");
        }
        
        if (MoneroTestnetRegex.IsMatch(address))
        {
            return new ValidationResult(true, "Valid Monero testnet address", "Testnet");
        }
        
        if (MoneroStagenetRegex.IsMatch(address))
        {
            return new ValidationResult(true, "Valid Monero stagenet address", "Stagenet");
        }

        return new ValidationResult(false, "Invalid Monero address format");
    }

    private static ValidationResult ValidateBitcoinAddress(string address)
    {
        // Basic Bitcoin address validation
        if (address.Length < 26 || address.Length > 62)
        {
            return new ValidationResult(false, "Bitcoin address length invalid");
        }

        if (address.StartsWith('1') || address.StartsWith('3') || address.StartsWith("bc1"))
        {
            return new ValidationResult(true, "Valid Bitcoin address format", "Mainnet");
        }

        return new ValidationResult(false, "Invalid Bitcoin address format");
    }

    private static ValidationResult ValidateEthereumAddress(string address)
    {
        if (address.Length != 42 || !address.StartsWith("0x"))
        {
            return new ValidationResult(false, "Ethereum address must be 42 characters starting with 0x");
        }

        if (Regex.IsMatch(address[2..], "^[0-9a-fA-F]+$"))
        {
            return new ValidationResult(true, "Valid Ethereum address", "Mainnet");
        }

        return new ValidationResult(false, "Invalid Ethereum address format");
    }

    [GeneratedRegex(@"^4[0-9AB][0-9A-Za-z]{93,104}$")]
    private static partial Regex MoneroMainnetPattern();
    
    [GeneratedRegex(@"^9[0-9A-Za-z]{94,105}$")]
    private static partial Regex MoneroTestnetPattern();
    
    [GeneratedRegex(@"^5[0-9A-Za-z]{94,105}$")]
    private static partial Regex MoneroStagenetPattern();
}

public record ValidationResult(bool IsValid, string Message, string Network = "");

public class WalletManager
{
    private readonly Dictionary<string, string> _wallets = new();
    private string? _activeWallet;

    public void AddWallet(string name, string address, string currency = "Monero")
    {
        var validation = WalletValidator.ValidateWalletAddress(address, currency);
        if (!validation.IsValid)
        {
            throw new ArgumentException($"Invalid wallet address: {validation.Message}");
        }

        _wallets[name] = address;
        Console.WriteLine($"✅ Added {currency} wallet '{name}': {address[..8]}...{address[^8..]}");
        
        if (validation.Network != "")
        {
            Console.WriteLine($"   Network: {validation.Network}");
        }
    }

    public void SetActiveWallet(string name)
    {
        if (!_wallets.ContainsKey(name))
        {
            throw new ArgumentException($"Wallet '{name}' not found");
        }

        _activeWallet = name;
        Console.WriteLine($"🎯 Active wallet set to: {name}");
    }

    public string? GetActiveWalletAddress()
    {
        if (_activeWallet == null || !_wallets.ContainsKey(_activeWallet))
        {
            return null;
        }

        return _wallets[_activeWallet];
    }

    public void ListWallets()
    {
        if (!_wallets.Any())
        {
            Console.WriteLine("No wallets configured");
            return;
        }

        Console.WriteLine("\n💰 Configured Wallets:");
        Console.WriteLine(new string('-', 50));
        
        foreach (var (name, address) in _wallets)
        {
            var isActive = name == _activeWallet ? "🎯 " : "   ";
            Console.WriteLine($"{isActive}{name}: {address[..8]}...{address[^8..]}");
        }
    }

    public void RemoveWallet(string name)
    {
        if (_wallets.Remove(name))
        {
            if (_activeWallet == name)
            {
                _activeWallet = null;
            }
            Console.WriteLine($"🗑️ Removed wallet: {name}");
        }
        else
        {
            Console.WriteLine($"❌ Wallet '{name}' not found");
        }
    }
}