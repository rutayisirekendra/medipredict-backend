# Deploying MediPredict Backend to Render

This guide will help you deploy your ASP.NET Core backend to Render.

## Prerequisites

1. GitHub account
2. Render account (free): https://render.com/
3. Database setup (see Database Options below)

## Step 1: Prepare Your Repository

### Push to GitHub

```bash
cd d:\MediPredict
git init
git add .
git commit -m "Initial commit - Backend ready for deployment"
git branch -M main
git remote add origin https://github.com/YOUR_USERNAME/medipredict-backend.git
git push -u origin main
```

## Step 2: Set Up Database

### Option A: Use Render PostgreSQL (Recommended - Free)

**You'll need to migrate from SQL Server to PostgreSQL:**

1. Install PostgreSQL package:
```bash
dotnet add package Npgsql.EntityFrameworkCore.PostgreSQL
```

2. Update `Program.cs` line 20:
```csharp
// Change from:
options.UseSqlServer(connectionString)
// To:
options.UseNpgsql(connectionString)
```

3. Update connection string format in appsettings.json

### Option B: Use External SQL Server

- **Neon** (PostgreSQL): Free 512MB
- **Supabase** (PostgreSQL): Free 500MB
- **Azure SQL**: Paid (~$5/month minimum)

For now, we'll continue with PostgreSQL migration steps if you choose Option A.

## Step 3: Deploy to Render

### 3.1 Create Web Service

1. Go to https://dashboard.render.com/
2. Click **"New +"** → **"Web Service"**
3. Connect your GitHub repository
4. Select your `medipredict-backend` repository

### 3.2 Configure Service

**Basic Settings:**
- **Name**: `medipredict-api`
- **Region**: Choose closest to your users
- **Branch**: `main`
- **Root Directory**: `MediPredict` (if your Dockerfile is in a subdirectory)
- **Runtime**: `Docker`
- **Instance Type**: `Free`

### 3.3 Set Environment Variables

Click **"Environment"** and add these variables:

```
ASPNETCORE_ENVIRONMENT=Production
FRONTEND_URL=https://your-app.vercel.app
ConnectionStrings__DefaultConnection=<your-database-connection-string>
EmailSettings__SmtpServer=smtp.gmail.com
EmailSettings__SmtpPort=587
EmailSettings__FromEmail=noreply@medipredict.com
EmailSettings__FromName=MediPredict
EmailSettings__SmtpUsername=<your-email>
EmailSettings__SmtpPassword=<your-app-password>
MLService__BaseUrl=<your-ml-service-url>
```

**Note:** Replace `<your-database-connection-string>` with actual database URL

### 3.4 Deploy

1. Click **"Create Web Service"**
2. Render will:
   - Clone your repository
   - Build Docker image
   - Deploy your app
   - Assign a URL like `https://medipredict-api.onrender.com`

**First deployment takes ~5-10 minutes**

## Step 4: Set Up Database on Render

### If Using Render PostgreSQL:

1. Go to Render Dashboard → **"New +"** → **"PostgreSQL"**
2. Configure:
   - **Name**: `medipredict-db`
   - **Database**: `medipredict`
   - **User**: `medipredict_user`
   - **Region**: Same as web service
   - **Instance Type**: `Free`
3. Click **"Create Database"**
4. Copy **Internal Database URL** (starts with `postgresql://`)
5. Add to your web service environment variables:
   ```
   ConnectionStrings__DefaultConnection=<internal-database-url>
   ```

### Run Migrations:

After database is set up, you need to run migrations. Two options:

**Option 1: Run from Render Shell**
1. Go to your web service → **"Shell"** tab
2. Run:
```bash
dotnet ef database update
```

**Option 2: Run locally with production database**
1. Copy the database connection string
2. Run locally:
```bash
dotnet ef database update --connection "<production-connection-string>"
```

## Step 5: Verify Deployment

### Test Health Endpoint

Visit: `https://medipredict-api.onrender.com/health`

You should see:
```json
{
  "status": "healthy",
  "timestamp": "2025-12-13T...",
  "version": "1.0.0"
}
```

### Test Swagger API Docs

Visit: `https://medipredict-api.onrender.com/swagger`

## Step 6: Configure Frontend

Update your frontend to use the new backend URL:

In `medi-predict-frontend-app/.env.production`:
```
NEXT_PUBLIC_API_URL=https://medipredict-api.onrender.com/api
```

Or set in Vercel environment variables.

## Important Notes

### Free Tier Limitations

⚠️ **Render Free Tier:**
- 750 hours/month
- **Sleeps after 15 minutes** of inactivity
- ~30 second cold start on first request
- Database limited storage

### Keep Service Awake (Optional)

Use a free cron service to ping your API every 10 minutes:

1. Go to https://cron-job.org/
2. Create free account
3. Add new cron job:
   - **URL**: `https://medipredict-api.onrender.com/health`
   - **Schedule**: Every 10 minutes
   - This prevents sleeping

### Troubleshooting

**Build Fails:**
- Check Dockerfile is in correct location
- Verify .csproj file references are correct
- Check Render build logs

**Database Connection Fails:**
- Verify connection string format
- Ensure database is in same region as web service
- Check environment variables are set correctly

**CORS Errors:**
- Verify `FRONTEND_URL` environment variable is set
- Check frontend URL matches exactly (no trailing slash)

**App Crashes:**
- Check Render logs: Dashboard → Your Service → Logs
- Look for startup errors
- Verify all required environment variables are set

## Next Steps

1. ✅ Backend deployed
2. Deploy frontend to Vercel (see frontend deployment guide)
3. Deploy ML service (Python) to Hugging Face or Render
4. Test end-to-end integration

## Cost Breakdown

**Free Tier:**
- Backend: $0 (with limitations)
- Database: $0 (512MB PostgreSQL)
- Total: **$0/month**

**Paid Tier (No Sleep, Better Performance):**
- Backend: $7/month (Starter)
- Database: $7/month (Basic PostgreSQL 256MB)
- Total: **$14/month**

## Alternative: Skip PostgreSQL Migration

If you want to keep SQL Server, you have these options:

1. **Azure SQL Database**: ~$5/month (cheapest option)
2. **AWS RDS SQL Server**: ~$13/month minimum
3. Host SQL Server on your own VPS

Then just deploy backend to Render and connect to external database.
