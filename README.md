# Production Cryptocurrency Miner

A high-performance, multi-threaded CPU miner for RandomX-based cryptocurrencies, primarily targeting **Monero (XMR)**. This is a production-ready mining application with full wallet integration, pool support, and advanced configuration options.

## ⚠️ Important Disclaimer

**This is a REAL cryptocurrency miner!** Unlike educational simulators, this software can mine actual cryptocurrencies and earn real rewards. Please ensure you:

- ✅ Comply with local laws and regulations regarding cryptocurrency mining
- ✅ Understand your electricity costs and mining profitability
- ✅ Have proper cooling and hardware protection in place
- ✅ Use legitimate mining pools and wallet addresses
- ✅ Monitor system performance and temperature

## 🎯 Target Cryptocurrencies

### Primary Target: **Monero (XMR)**
- **Algorithm**: RandomX (ASIC-resistant, CPU-optimized)
- **Network**: Mainnet, Testnet, Stagenet supported
- **Pool Support**: Stratum protocol compatible
- **Profitability**: CPU mining viable due to ASIC resistance

### Potential Future Support:
- Other RandomX-based coins
- CPU-mineable altcoins
- Testnet mining for various cryptocurrencies

## 🚀 Features

### ✅ Production-Ready Mining
- **Multi-threaded CPU mining** with automatic thread detection
- **RandomX algorithm implementation** optimized for modern CPUs
- **Real-time hashrate monitoring** and performance statistics
- **Dynamic difficulty adjustment** support
- **Share submission** to mining pools

### ✅ Wallet Management
- **Multiple wallet support** with validation
- **Monero address validation** (Mainnet/Testnet/Stagenet)
- **Bitcoin and Ethereum address support** (future expansion)
- **Secure wallet storage** and management

### ✅ Pool Integration
- **Stratum protocol client** for pool mining
- **Automatic job switching** and share submission
- **Pool failover support** with backup pools
- **Real-time pool statistics** and connection monitoring

### ✅ Advanced Configuration
- **JSON-based configuration** with validation
- **Performance tuning** options (threads, intensity, limits)
- **Network settings** (timeouts, retry logic)
- **Logging and monitoring** with different log levels

### ✅ User Interface
- **Interactive command-line interface** for easy management
- **Real-time status display** with hashrate and statistics
- **Built-in benchmark** tool for performance testing
- **Command-line arguments** for automation

## 🛠️ Installation & Setup

### Prerequisites
- **.NET 8.0 SDK** or later
- **Modern multi-core CPU** (recommended: 4+ cores)
- **8GB+ RAM** (recommended for optimal performance)
- **Stable internet connection** for pool mining
- **Adequate cooling** for sustained CPU load

### Quick Start

1. **Clone and Build**:
```bash
git clone <repository-url>
cd bitcoinminer
dotnet restore
dotnet build -c Release
```

2. **Configure Your Wallet**:
```bash
# Run the miner - it will prompt for wallet setup
dotnet run

# Or use command line
dotnet run -- wallet add main YOUR_MONERO_ADDRESS
dotnet run -- wallet set main
```

3. **Start Mining**:
```bash
# Interactive mode
dotnet run
miner> start

# Direct command line
dotnet run -- start
```

## ⚙️ Configuration

### appsettings.json Structure
```json
{
  "Mining": {
    "TargetCurrency": "Monero",
    "Algorithm": "RandomX",
    "MaxThreads": 0,
    "PoolUrl": "pool.supportxmr.com:3333",
    "WalletAddress": "YOUR_MONERO_ADDRESS",
    "WorkerName": "CSharpMiner"
  },
  "Performance": {
    "CheckHashrateInterval": 30,
    "StatisticsInterval": 60,
    "PowerLimit": 95,
    "ThermalLimit": 85
  }
}
```

### Recommended Pool Settings

**SupportXMR** (Primary):
- URL: `pool.supportxmr.com:3333`
- Fee: 0.6%
- Payout: 0.3 XMR minimum

**Nanopool** (Backup):
- URL: `xmr-eu1.nanopool.org:14444`
- Fee: 1%
- Payout: 0.1 XMR minimum

**MineXMR**:
- URL: `pool.minexmr.com:4444`
- Fee: 1%
- Payout: 0.4 XMR minimum

## 🎮 Usage Examples

### Interactive Commands
```bash
# Start the miner
miner> start

# Check current status
miner> status

# Run benchmark
miner> benchmark

# Manage wallets
miner> wallet add backup ANOTHER_ADDRESS
miner> wallet set backup

# Pool management
miner> pool set pool.minexmr.com:4444
miner> pool connect

# Stop and exit
miner> stop
miner> exit
```

### Command Line Usage
```bash
# Start mining immediately
dotnet run -- start

# Run benchmark only
dotnet run -- benchmark

# Show configuration
dotnet run -- config

# Wallet management
dotnet run -- wallet add main 4AdkPJoxn7JCvAby9szgnt93MSEwdnxdhaASxbTBm6x5dCwmsDep2UYN4FhStDn5i11QMyoRHtNTGJBxHf8BJsYVJi2J
```

## 📊 Performance Optimization

### CPU Settings
- **Thread Count**: Use `MaxThreads: 0` for auto-detection
- **High Performance**: Set Windows power plan to "High Performance"
- **CPU Affinity**: Consider manual CPU core assignment for dedicated mining

### Memory Optimization
- **RAM**: RandomX requires ~2GB per mining thread
- **Virtual Memory**: Ensure adequate page file size
- **Memory Frequency**: Higher RAM speeds improve RandomX performance

### Thermal Management
- **Temperature Monitoring**: Keep CPU below 85°C
- **Cooling**: Ensure adequate airflow and CPU cooling
- **Thermal Throttling**: Miner will reduce performance if limits exceeded

## 💰 Profitability Calculator

### Factors Affecting Profitability:
1. **CPU Performance**: Higher hashrate = more shares = more rewards
2. **Electricity Cost**: Cost per kWh in your area
3. **Pool Fees**: Typically 0.6% - 2%
4. **Monero Price**: XMR/USD exchange rate
5. **Network Difficulty**: Global mining competition

### Estimation Example:
- **CPU**: AMD Ryzen 7 3700X (~8,000 H/s)
- **Power Draw**: ~150W during mining
- **Electricity**: $0.10/kWh
- **Pool Fee**: 1%
- **Est. Daily Earnings**: ~$1.50 (varies with XMR price)
- **Daily Electricity Cost**: ~$0.36
- **Net Daily Profit**: ~$1.14

⚠️ **Note**: Profitability varies significantly with market conditions. Always calculate current profitability before mining.

## 🔒 Security Best Practices

### Wallet Security
- ✅ **Never share your private keys** or mnemonic phrases
- ✅ **Use hardware wallets** for large amounts
- ✅ **Verify wallet addresses** before mining
- ✅ **Regular backups** of wallet files

### Mining Security
- ✅ **Use reputable pools** only
- ✅ **Monitor pool statistics** regularly
- ✅ **Check payout addresses** frequently
- ✅ **Keep software updated** for security patches

### System Security
- ✅ **Firewall configuration** for mining traffic only
- ✅ **Antivirus exclusions** for miner executable
- ✅ **Regular system updates** and security patches
- ✅ **Monitor system logs** for unusual activity

## 🐛 Troubleshooting

### Common Issues

**Low Hashrate**:
- Check CPU temperature and throttling
- Verify thread count configuration
- Ensure adequate RAM (2GB+ per thread)
- Close other CPU-intensive applications

**Pool Connection Failed**:
- Verify pool URL and port
- Check firewall settings
- Try alternative pool servers
- Validate wallet address format

**High CPU Temperature**:
- Improve case airflow
- Check CPU cooler mounting
- Reduce thread count temporarily
- Lower CPU clock speeds if necessary

**Memory Errors**:
- Increase virtual memory/page file
- Close unnecessary applications
- Reduce mining thread count
- Check RAM for errors

## 📈 Monitoring & Statistics

### Real-time Metrics
- **Current Hashrate**: Instantaneous mining speed
- **Average Hashrate**: Long-term performance average
- **Shares Found**: Successfully mined work units
- **Pool Statistics**: Connection status and pool hashrate
- **System Stats**: CPU usage, temperature, memory

### Performance Logging
- **Hashrate History**: Track performance over time
- **Error Logs**: Connection issues and failures
- **Share Submission**: Success/failure rates
- **System Health**: Temperature and resource usage

## 🤝 Contributing

We welcome contributions to improve the miner:

### Development Areas
- **Algorithm Optimization**: Improve RandomX implementation
- **Pool Support**: Add new pool protocols
- **Cryptocurrency Support**: Expand to other mineable coins
- **Performance Tuning**: CPU-specific optimizations
- **User Interface**: GUI development

### How to Contribute
1. Fork the repository
2. Create a feature branch
3. Implement improvements
4. Add comprehensive tests
5. Submit a pull request

## 📄 License & Legal

### Software License
This software is provided under the MIT License. See LICENSE file for details.

### Legal Compliance
- **Mining Regulations**: Ensure compliance with local cryptocurrency laws
- **Tax Obligations**: Report mining income per local tax requirements
- **Electricity Usage**: Respect utility terms of service
- **Hardware Warranty**: Mining may void hardware warranties

### Disclaimer
This software is provided "AS IS" without warranty. Users are responsible for:
- Legal compliance in their jurisdiction
- Hardware damage from mining operations
- Profitability and financial risks
- Security of wallets and private keys

## 🆘 Support & Community

### Getting Help
- **GitHub Issues**: Report bugs and request features
- **Documentation**: Comprehensive guides and tutorials
- **Community Forums**: Share experiences and tips
- **Discord/Telegram**: Real-time support and discussion

### Reporting Issues
When reporting problems, please include:
- Operating system and .NET version
- CPU model and specifications
- Complete error messages and logs
- Configuration file (wallet addresses redacted)
- Steps to reproduce the issue

---

**Happy Mining! ⛏️💰**

Remember: Cryptocurrency mining involves financial risk. Only mine with hardware and electricity costs you can afford, and always comply with local laws and regulations.