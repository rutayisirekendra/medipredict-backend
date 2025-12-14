# Deploy MediPredict with Oracle Cloud (100% Free Forever)

This guide shows you how to deploy your backend and SQL Server database completely free using Oracle Cloud Always Free tier.

## What You'll Get (Forever Free):

✅ 2 AMD VMs (1/8 OCPU, 1GB RAM each)  
✅ 200GB block storage  
✅ SQL Server Express on Linux  
✅ Backend deployed on Render (free)  
✅ **$0/month forever**

---

## Architecture:

```
Frontend (Vercel - Free)
    ↓
Backend (Render - Free)
    ↓
SQL Server Express (Oracle Cloud VM - Free)
```

---

## Step 1: Create Oracle Cloud Account

### 1.1 Sign Up

1. Go to: https://www.oracle.com/cloud/free/
2. Click **"Start for free"**
3. Fill in details:
   - Email address
   - Country
   - Cloud Account Name (unique, e.g., `medipredict-yourname`)
4. **Credit card required** (for verification only - won't charge)
5. Choose **"Free Tier Only"** option
6. Complete verification

### 1.2 Important Notes

⚠️ **Credit Card:** Required but never charged on Always Free tier  
⚠️ **Verification:** May take 10-30 minutes  
⚠️ **Region:** Choose closest to your users (can't change later)

---

## Step 2: Create Ubuntu VM for SQL Server

### 2.1 Create Compute Instance

1. Sign in to Oracle Cloud Console
2. Navigate: **Menu** → **Compute** → **Instances**
3. Click **"Create Instance"**

### 2.2 Configure Instance

**Name:** `medipredict-sql-server`

**Placement:**
- Availability Domain: (any)
- Fault Domain: (leave default)

**Image and Shape:**
- Click **"Change Image"**
- Select: **Ubuntu 22.04** (or latest LTS)
- Click **"Select Image"**

- Click **"Change Shape"**
- Select: **VM.Standard.E2.1.Micro** (Always Free eligible)
  - 1/8 OCPU, 1GB RAM
- Confirm selection

**Networking:**
- VCN: (default or create new)
- Subnet: (default public subnet)
- **Assign a public IPv4 address:** ✅ YES (important!)

**Add SSH Keys:**
- Select: **"Generate a key pair for me"**
- Click **"Save Private Key"** - Download and save securely
- Click **"Save Public Key"** - Download for backup

**Boot Volume:**
- Size: 50GB (default, within free tier)

### 2.3 Create Instance

Click **"Create"** → Wait 1-2 minutes for provisioning

### 2.4 Note Your Public IP

Once running, note the **Public IP Address** (e.g., `xxx.xxx.xxx.xxx`)

---

## Step 3: Configure Firewall Rules

### 3.1 Open SQL Server Port

1. On your instance page, click **Subnet** link
2. Click your **Security List**
3. Click **"Add Ingress Rules"**
4. Add this rule:

```
Source CIDR: 0.0.0.0/0
IP Protocol: TCP
Source Port Range: (leave blank)
Destination Port Range: 1433
Description: SQL Server
```

5. Click **"Add Ingress Rules"**

### 3.2 Open SSH Port (Should already exist)

Verify SSH rule exists:
```
Source CIDR: 0.0.0.0/0
IP Protocol: TCP
Destination Port Range: 22
```

---

## Step 4: Connect to VM and Install SQL Server

### 4.1 Connect via SSH

**On Windows (using PowerShell):**

```powershell
# Navigate to where you saved the private key
cd Downloads

# Set correct permissions
icacls ssh-key-*.key /inheritance:r
icacls ssh-key-*.key /grant:r "%username%":"(R)"

# Connect (replace with your IP)
ssh -i ssh-key-*.key ubuntu@YOUR_VM_PUBLIC_IP
```

**On Mac/Linux:**

```bash
chmod 400 ~/Downloads/ssh-key-*.key
ssh -i ~/Downloads/ssh-key-*.key ubuntu@YOUR_VM_PUBLIC_IP
```

Type `yes` when asked about host authenticity.

### 4.2 Install SQL Server on Linux

Once connected to the VM, run these commands:

```bash
# Update system
sudo apt-get update
sudo apt-get upgrade -y

# Import Microsoft GPG key
curl https://packages.microsoft.com/keys/microsoft.asc | sudo tee /etc/apt/trusted.gpg.d/microsoft.asc

# Add SQL Server repository
sudo add-apt-repository "$(wget -qO- https://packages.microsoft.com/config/ubuntu/22.04/mssql-server-2022.list)"

# Install SQL Server
sudo apt-get update
sudo apt-get install -y mssql-server

# Configure SQL Server
sudo /opt/mssql/bin/mssql-conf setup
```

**During configuration:**
- Choose: **2) Developer Edition** (free, full features)
- Accept license: `Yes`
- Set SA password: **Choose a strong password** (save it!)
- Confirm password

```bash
# Start SQL Server
sudo systemctl start mssql-server

# Enable SQL Server to start on boot
sudo systemctl enable mssql-server

# Verify it's running
systemctl status mssql-server
```

You should see: `Active: active (running)`

### 4.3 Install SQL Server Command-Line Tools

```bash
# Add repository
curl https://packages.microsoft.com/config/ubuntu/22.04/prod.list | sudo tee /etc/apt/sources.list.d/mssql-release.list

# Install tools
sudo apt-get update
sudo ACCEPT_EULA=Y apt-get install -y mssql-tools18 unixodbc-dev

# Add to PATH
echo 'export PATH="$PATH:/opt/mssql-tools18/bin"' >> ~/.bashrc
source ~/.bashrc

# Test connection
sqlcmd -S localhost -U sa -P 'YOUR_SA_PASSWORD' -No
```

Type: `SELECT @@VERSION;` then `GO` - you should see SQL Server version info.

Type `EXIT` to quit sqlcmd.

### 4.4 Configure Ubuntu Firewall

```bash
# Allow SQL Server port
sudo ufw allow 1433/tcp

# Allow SSH (important!)
sudo ufw allow 22/tcp

# Enable firewall
sudo ufw enable

# Verify rules
sudo ufw status
```

### 4.5 Configure SQL Server for Remote Access

```bash
# Edit SQL Server configuration
sudo /opt/mssql/bin/mssql-conf set network.tcpport 1433
sudo /opt/mssql/bin/mssql-conf set network.ipaddress 0.0.0.0

# Restart SQL Server
sudo systemctl restart mssql-server
```

---

## Step 5: Create Your Database

### 5.1 Create Database

```bash
# Connect to SQL Server
sqlcmd -S localhost -U sa -P 'YOUR_SA_PASSWORD' -No

# Run these SQL commands:
CREATE DATABASE MediPredictDB;
GO

USE MediPredictDB;
GO

# Create application user (more secure than using SA)
CREATE LOGIN medipredict_user WITH PASSWORD = 'YourStrongPassword123!';
GO

CREATE USER medipredict_user FOR LOGIN medipredict_user;
GO

ALTER ROLE db_owner ADD MEMBER medipredict_user;
GO

EXIT
```

---

## Step 6: Test Connection from Your Local Machine

### 6.1 Build Connection String

```
Server=YOUR_VM_PUBLIC_IP,1433;Database=MediPredictDB;User Id=medipredict_user;Password=YourStrongPassword123!;TrustServerCertificate=True;Encrypt=False;
```

### 6.2 Test with SQL Server Management Studio (Windows)

1. Open SSMS
2. Connect:
   - Server: `YOUR_VM_PUBLIC_IP,1433`
   - Authentication: SQL Server Authentication
   - Login: `medipredict_user`
   - Password: `YourStrongPassword123!`

### 6.3 Or Test with Command Line

From your local machine:

```bash
# Install sqlcmd on Windows (if not installed)
# Download from: https://learn.microsoft.com/en-us/sql/tools/sqlcmd/

sqlcmd -S YOUR_VM_PUBLIC_IP,1433 -U medipredict_user -P 'YourStrongPassword123!' -No
```

---

## Step 7: Run Database Migrations

From your local project directory:

```bash
cd d:\MediPredict\MediPredict\MediPredict

# Set connection string for migrations
$env:ConnectionStrings__DefaultConnection="Server=YOUR_VM_PUBLIC_IP,1433;Database=MediPredictDB;User Id=medipredict_user;Password=YourStrongPassword123!;TrustServerCertificate=True;Encrypt=False;"

# Run migrations
dotnet ef database update
```

Verify tables were created:

```bash
sqlcmd -S YOUR_VM_PUBLIC_IP,1433 -U medipredict_user -P 'YourStrongPassword123!' -No

SELECT name FROM sys.tables;
GO

EXIT
```

---

## Step 8: Deploy Backend to Render

### 8.1 Update Environment Variables on Render

When deploying to Render (following RENDER_DEPLOYMENT.md), set this connection string:

```
ConnectionStrings__DefaultConnection=Server=YOUR_VM_PUBLIC_IP,1433;Database=MediPredictDB;User Id=medipredict_user;Password=YourStrongPassword123!;TrustServerCertificate=True;Encrypt=False;
```

**Important:** Replace:
- `YOUR_VM_PUBLIC_IP` with actual IP
- `YourStrongPassword123!` with your actual password

### 8.2 Deploy

Follow the steps in [RENDER_DEPLOYMENT.md](./RENDER_DEPLOYMENT.md) but skip the PostgreSQL section.

---

## Step 9: Deploy Frontend to Vercel

1. Push frontend to GitHub
2. Connect to Vercel
3. Set environment variable:
   ```
   NEXT_PUBLIC_API_URL=https://medipredict-api.onrender.com/api
   ```
4. Deploy

---

## Monitoring & Maintenance

### Check SQL Server Status

```bash
ssh -i ~/path/to/key ubuntu@YOUR_VM_PUBLIC_IP
systemctl status mssql-server
```

### View SQL Server Logs

```bash
sudo tail -f /var/opt/mssql/log/errorlog
```

### Backup Database (Important!)

```bash
# On the VM
sqlcmd -S localhost -U sa -P 'YOUR_SA_PASSWORD' -No

BACKUP DATABASE MediPredictDB 
TO DISK = '/var/opt/mssql/backup/MediPredictDB.bak' 
WITH FORMAT, MEDIANAME = 'SQLServerBackups', NAME = 'Full Backup of MediPredictDB';
GO

EXIT
```

### Download Backup to Local Machine

```bash
# From your local machine
scp -i ~/path/to/key ubuntu@YOUR_VM_PUBLIC_IP:/var/opt/mssql/backup/MediPredictDB.bak ./
```

---

## Cost Breakdown

**Total Monthly Cost: $0** 🎉

- Oracle Cloud VM: $0 (Always Free)
- SQL Server Express: $0 (Free edition)
- Backend (Render): $0 (Free tier)
- Frontend (Vercel): $0 (Free tier)
- Database backups: $0 (store in Oracle Object Storage - 20GB free)

---

## Troubleshooting

### Can't Connect to SQL Server

**Check SQL Server is running:**
```bash
systemctl status mssql-server
```

**Check firewall:**
```bash
sudo ufw status
# Should show: 1433/tcp ALLOW Anywhere
```

**Check Oracle Cloud security list:**
- Ensure port 1433 ingress rule exists

**Test locally on VM:**
```bash
sqlcmd -S localhost -U sa -P 'PASSWORD' -No
```

### VM is Slow

- Free tier is 1/8 OCPU, 1GB RAM - limited but works fine for SQL Server Express
- For better performance, you can use both free VMs and set up replication (advanced)

### Lost SSH Key

- Can recreate from Oracle Console using instance console connection
- Or create new instance

---

## Security Best Practices

⚠️ **Important for Production:**

1. **Don't use SA account** - Use application user we created
2. **Strong passwords** - Use password manager
3. **IP Whitelisting** - Restrict port 1433 to Render IP ranges only (advanced)
4. **Regular backups** - Schedule weekly backups
5. **Enable SQL Server encryption** - For production
6. **Monitor access logs** - Check `/var/opt/mssql/log/`

---

## Next Steps

1. ✅ Oracle Cloud VM created
2. ✅ SQL Server installed
3. ✅ Database created and migrated
4. ✅ Backend deployed to Render
5. ✅ Frontend deployed to Vercel
6. 🔄 Deploy ML service (Python) to Hugging Face or Render
7. 🔄 Set up automated backups
8. 🔄 Configure monitoring

Your app is now fully deployed and 100% free! 🚀
