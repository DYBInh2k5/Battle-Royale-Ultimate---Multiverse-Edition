# 🚀 DEPLOYMENT GUIDE

```
╔══════════════════════════════════════════════════════════════════════════════╗
║                                                                              ║
║                    🚀 BATTLE ROYALE ULTIMATE 🚀                            ║
║                         DEPLOYMENT GUIDE                                    ║
║                                                                              ║
║                        Created by Võ Duy Bình                               ║
║                               © 2024                                        ║
║                                                                              ║
╚══════════════════════════════════════════════════════════════════════════════╝
```

## 📋 **QUICK START**

### 🐳 **Docker Deployment (Recommended)**

```bash
# Clone repository
git clone https://github.com/DYBInh2k5/Battle-Royale-Ultimate---Multiverse-Edition.git
cd Battle-Royale-Ultimate---Multiverse-Edition

# Start all services
docker-compose up -d

# Check status
docker-compose ps

# View logs
docker-compose logs -f battle-royale-server
```

### 🖥️ **Manual Server Deployment**

```bash
# Navigate to server directory
cd BattleRoyaleServer

# Restore dependencies
dotnet restore

# Build project
dotnet build --configuration Release

# Run server
dotnet run --configuration Release
```

---

## 🎮 **Unity Client Setup**

### 📦 **Requirements**
- **Unity 2023.x LTS** or newer
- **Mirror Networking** (Asset Store)
- **TextMeshPro** (Package Manager)

### 🔧 **Setup Steps**

1. **Open Unity Hub**
2. **Add Project** → Select `BattleRoyaleClient` folder
3. **Install Mirror Networking** from Asset Store
4. **Import TextMeshPro Essentials** when prompted
5. **Open Main Scene** in `Assets/Scenes/`
6. **Configure Network Manager** with server IP
7. **Build and Run**

---

## 🌐 **Server Configuration**

### ⚙️ **Environment Variables**

```bash
# Database
ConnectionStrings__DefaultConnection="Host=localhost;Database=BattleRoyaleDB;Username=gameuser;Password=gamepass123"

# Redis
Redis__ConnectionString="localhost:6379"

# Server Settings
ASPNETCORE_ENVIRONMENT=Production
ASPNETCORE_URLS=http://+:5000
```

### 🔧 **appsettings.json**

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*",
  "GameSettings": {
    "MaxPlayers": 100,
    "MatchDuration": 1800,
    "SafeZoneSettings": {
      "InitialRadius": 2000,
      "FinalRadius": 50,
      "ShrinkInterval": 120
    }
  }
}
```

---

## 🐳 **Docker Services**

### 📊 **Service Overview**

| Service | Port | Description |
|---------|------|-------------|
| **battle-royale-server** | 5000 | Main game server |
| **postgres** | 5432 | Database |
| **redis** | 6379 | Cache & sessions |
| **nginx** | 80/443 | Load balancer |
| **prometheus** | 9090 | Metrics |
| **grafana** | 3000 | Monitoring |
| **rabbitmq** | 5672/15672 | Message queue |

### 🔍 **Health Checks**

```bash
# Check server health
curl http://localhost:5000/health

# Check database
docker exec -it postgres psql -U gameuser -d BattleRoyaleDB -c "SELECT 1;"

# Check Redis
docker exec -it redis redis-cli ping

# View Grafana dashboards
open http://localhost:3000
```

---

## 🌍 **Production Deployment**

### ☁️ **Cloud Platforms**

#### **AWS Deployment**
```bash
# Using AWS ECS
aws ecs create-cluster --cluster-name battle-royale-cluster

# Deploy with CloudFormation
aws cloudformation deploy --template-file aws-template.yml --stack-name battle-royale-stack
```

#### **Google Cloud Platform**
```bash
# Using Google Kubernetes Engine
gcloud container clusters create battle-royale-cluster --num-nodes=3

# Deploy with Kubernetes
kubectl apply -f k8s-deployment.yml
```

#### **Azure Deployment**
```bash
# Using Azure Container Instances
az container create --resource-group battle-royale-rg --name battle-royale-server --image battle-royale:latest
```

### 🔒 **Security Configuration**

```bash
# SSL Certificate (Let's Encrypt)
certbot --nginx -d yourdomain.com

# Firewall Rules
ufw allow 80/tcp
ufw allow 443/tcp
ufw allow 5000/tcp
ufw allow 7777/udp
```

---

## 📊 **Monitoring & Logging**

### 📈 **Prometheus Metrics**
- Player count
- Match statistics
- Server performance
- Network latency

### 📋 **Grafana Dashboards**
- Real-time player metrics
- Server resource usage
- Game event tracking
- Performance analytics

### 📝 **Logging Configuration**

```json
{
  "Serilog": {
    "MinimumLevel": "Information",
    "WriteTo": [
      {
        "Name": "Console"
      },
      {
        "Name": "File",
        "Args": {
          "path": "logs/battle-royale-.log",
          "rollingInterval": "Day"
        }
      }
    ]
  }
}
```

---

## 🔧 **Troubleshooting**

### ❗ **Common Issues**

#### **Server Won't Start**
```bash
# Check port availability
netstat -tulpn | grep :5000

# Check Docker logs
docker-compose logs battle-royale-server

# Verify database connection
docker exec -it postgres pg_isready
```

#### **Client Connection Issues**
```bash
# Check network connectivity
telnet server-ip 5000

# Verify Mirror Networking settings
# Ensure NetworkManager has correct server IP
```

#### **Performance Issues**
```bash
# Monitor resource usage
docker stats

# Check database performance
docker exec -it postgres psql -U gameuser -c "SELECT * FROM pg_stat_activity;"

# Redis memory usage
docker exec -it redis redis-cli info memory
```

---

## 🚀 **Scaling**

### 📈 **Horizontal Scaling**

```yaml
# docker-compose.scale.yml
version: '3.8'
services:
  battle-royale-server:
    deploy:
      replicas: 3
    ports:
      - "5000-5002:5000"
```

### ⚡ **Load Balancing**

```nginx
# nginx.conf
upstream battle_royale_servers {
    server battle-royale-server-1:5000;
    server battle-royale-server-2:5000;
    server battle-royale-server-3:5000;
}

server {
    listen 80;
    location / {
        proxy_pass http://battle_royale_servers;
    }
}
```

---

## 📞 **Support**

**🆘 Need Help?**
- **Email**: binh.vd01500@sinhvien.hoasen.edu.vn
- **GitHub Issues**: https://github.com/DYBInh2k5/Battle-Royale-Ultimate---Multiverse-Edition/issues
- **Documentation**: Check README.md and wiki

---

```
╔══════════════════════════════════════════════════════════════════════════════╗
║                                                                              ║
║                    🎮 Ready to Deploy the Future of Gaming! 🎮             ║
║                                                                              ║
║                           Created by Võ Duy Bình                            ║
║                                © 2024                                       ║
║                                                                              ║
╚══════════════════════════════════════════════════════════════════════════════╝
```