# Quick Setup Script for SQL Server on Oracle Cloud VM

# Save this file on your Oracle Cloud VM as: setup-sqlserver.sh
# Run: chmod +x setup-sqlserver.sh && ./setup-sqlserver.sh

#!/bin/bash

echo "========================================"
echo "MediPredict SQL Server Setup"
echo "========================================"
echo ""

# Update system
echo "📦 Updating system packages..."
sudo apt-get update -y
sudo apt-get upgrade -y

# Import Microsoft GPG key
echo "🔑 Adding Microsoft repository..."
curl -fsSL https://packages.microsoft.com/keys/microsoft.asc | sudo tee /etc/apt/trusted.gpg.d/microsoft.asc > /dev/null

# Add SQL Server repository (Ubuntu 22.04)
sudo add-apt-repository "$(wget -qO- https://packages.microsoft.com/config/ubuntu/22.04/mssql-server-2022.list)" -y

# Install SQL Server
echo "⬇️  Installing SQL Server 2022..."
sudo apt-get update
sudo apt-get install -y mssql-server

# Prompt for SA password
echo ""
echo "========================================"
echo "Configure SQL Server"
echo "========================================"
read -sp "Enter SA password (minimum 8 characters, uppercase, lowercase, digits, special chars): " SA_PASSWORD
echo ""
read -sp "Confirm SA password: " SA_PASSWORD_CONFIRM
echo ""

if [ "$SA_PASSWORD" != "$SA_PASSWORD_CONFIRM" ]; then
    echo "❌ Passwords don't match. Exiting."
    exit 1
fi

# Configure SQL Server
echo ""
echo "⚙️  Configuring SQL Server..."
sudo MSSQL_SA_PASSWORD="$SA_PASSWORD" \
     MSSQL_PID='Developer' \
     /opt/mssql/bin/mssql-conf -n setup accept-eula

# Start SQL Server
echo "🚀 Starting SQL Server..."
sudo systemctl start mssql-server
sudo systemctl enable mssql-server

# Install SQL tools
echo "🔧 Installing SQL Server command-line tools..."
curl -fsSL https://packages.microsoft.com/config/ubuntu/22.04/prod.list | sudo tee /etc/apt/sources.list.d/mssql-release.list > /dev/null
sudo apt-get update
sudo ACCEPT_EULA=Y apt-get install -y mssql-tools18 unixodbc-dev

# Add to PATH
echo 'export PATH="$PATH:/opt/mssql-tools18/bin"' >> ~/.bashrc
export PATH="$PATH:/opt/mssql-tools18/bin"

# Configure firewall
echo "🔥 Configuring firewall..."
sudo ufw allow 1433/tcp
sudo ufw allow 22/tcp
sudo ufw --force enable

# Configure SQL Server for remote access
echo "🌐 Enabling remote connections..."
sudo /opt/mssql/bin/mssql-conf set network.tcpport 1433
sudo /opt/mssql/bin/mssql-conf set network.ipaddress 0.0.0.0
sudo systemctl restart mssql-server

# Wait for SQL Server to start
sleep 10

# Create database and user
echo "🗄️  Creating MediPredictDB database..."

# Prompt for application password
echo ""
echo "========================================"
echo "Create Application User"
echo "========================================"
read -sp "Enter password for 'medipredict_user': " APP_PASSWORD
echo ""

# Create database
/opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "$SA_PASSWORD" -No -Q "
CREATE DATABASE MediPredictDB;
GO
USE MediPredictDB;
GO
CREATE LOGIN medipredict_user WITH PASSWORD = '$APP_PASSWORD';
GO
CREATE USER medipredict_user FOR LOGIN medipredict_user;
GO
ALTER ROLE db_owner ADD MEMBER medipredict_user;
GO
"

# Check status
echo ""
echo "✅ Checking SQL Server status..."
systemctl status mssql-server --no-pager

# Get public IP
PUBLIC_IP=$(curl -s ifconfig.me)

echo ""
echo "========================================"
echo "✅ Setup Complete!"
echo "========================================"
echo ""
echo "SQL Server Information:"
echo "------------------------"
echo "Public IP: $PUBLIC_IP"
echo "Port: 1433"
echo "SA Username: sa"
echo "App Username: medipredict_user"
echo ""
echo "Connection String:"
echo "Server=$PUBLIC_IP,1433;Database=MediPredictDB;User Id=medipredict_user;Password=YOUR_APP_PASSWORD;TrustServerCertificate=True;Encrypt=False;"
echo ""
echo "Test connection:"
echo "sqlcmd -S localhost -U medipredict_user -P 'YOUR_APP_PASSWORD' -No"
echo ""
echo "Next steps:"
echo "1. Save your passwords securely"
echo "2. Run migrations from your local machine"
echo "3. Deploy backend to Render with connection string"
echo "========================================"
